using System;
using System.Collections.Generic;
using System.Linq;

namespace SuperBuild.Core
{
    /// <summary>
    /// Finds the highest scoring set of parts for a weapon (branch and bound over the slot tree).
    /// Cost only breaks ties between equal stats, and limits the build to the player's money.
    /// With a saved build, as many saved parts as possible are used, ahead of any stat gain.
    /// </summary>
    public static class BuildOptimizer
    {
        public static BuildResult Optimize(
            Weapon weapon,
            IReadOnlyDictionary<string, Part> catalog,
            IEnumerable<Offer> offers,
            BuildOptions? options = null,
            SavedBuild? saved = null)
        {
            if (saved != null && saved.WeaponTemplateId != weapon.Id)
                throw new ArgumentException("The saved build is for a different weapon.", nameof(saved));
            options ??= saved != null ? RangeProfile.Options(saved.Range) : new BuildOptions();
            if (saved != null && options.Range != null && options.Range != saved.Range)
                throw new ArgumentException("The saved build is for a different range.", nameof(saved));
            var offerList = offers.ToList();

            // Fast pass: ignore the money limit and the 100 ergonomics cap so that weak candidates can be
            // skipped early. If its answer respects both anyway, it is also the answer with them applied.
            var fast = new Search(weapon, catalog, offerList, options, saved, constrained: false).Run();
            double rawErgonomics = weapon.Ergonomics + fast.Steps.Sum(s => s.Part.Ergonomics);
            if (!fast.Success || (fast.TotalCost <= options.Money && rawErgonomics <= 100)) return fast;

            // Otherwise search again with the limits applied, starting from the fast answer if it is affordable.
            var exact = new Search(weapon, catalog, offerList, options, saved, constrained: true);
            if (fast.TotalCost <= options.Money) exact.StartFrom(fast.Steps);
            return exact.Run();
        }

        private sealed class OpenSlot
        {
            public OpenSlot(Slot slot, string path, int depth, OpenSlot? next)
            {
                Slot = slot;
                Path = path;
                Depth = depth;
                Next = next;
            }

            public readonly Slot Slot;
            public readonly string Path;
            public readonly int Depth;
            public readonly OpenSlot? Next;
            public Estimate Own;      // this slot alone
            public double Bound;      // best score this slot and all slots after it could add, no optic bonus left
            public double OpticBound; // the same while the one optic bonus is still to be had
            public long MinCost;      // least money this slot and all slots after it must cost
            public bool CanLaser;     // this slot or a later one can hold a wanted laser
            public bool CanLight;     // this slot or a later one can hold a wanted flashlight
        }

        /// <summary>What a part (with its children) or a slot can add at most.</summary>
        private readonly struct Estimate
        {
            public Estimate(double score, double opticScore, double freeScore, long minCost,
                bool canLaser = false, bool canLight = false)
            {
                OpticScore = opticScore;
                Score = score;
                FreeScore = freeScore;
                MinCost = minCost;
                CanLaser = canLaser;
                CanLight = canLight;
            }

            /// <summary>Upper limit once the build already has an optic, ignoring conflicts, stock and money.</summary>
            public readonly double Score;

            /// <summary>Upper limit while the build still has no optic.</summary>
            public readonly double OpticScore;

            public double Limit(bool hasOptic) => hasOptic ? Score : OpticScore;

            /// <summary>Best reachable using only parts that cannot clash with or run short for anything else.</summary>
            public readonly double FreeScore;

            public readonly long MinCost;

            /// <summary>
            /// A wanted laser or flashlight can be fitted here or below. The scores above leave those bonuses
            /// out; the search adds each at most once, only where one of these says it can still be had.
            /// </summary>
            public readonly bool CanLaser;
            public readonly bool CanLight;
        }

        /// <summary>The parts for one slot, ordered best first for each of the two situations.</summary>
        private sealed class CandidateList
        {
            public CandidateList(List<(Part Part, Estimate Estimate)> items)
            {
                WithoutOptic = items.OrderByDescending(c => c.Estimate.OpticScore)
                    .ThenByDescending(c => c.Estimate.FreeScore).ToArray();
                WithOptic = items.OrderByDescending(c => c.Estimate.Score)
                    .ThenByDescending(c => c.Estimate.FreeScore).ToArray();
                AnyCanLaser = items.Any(c => c.Estimate.CanLaser);
                AnyCanLight = items.Any(c => c.Estimate.CanLight);
            }

            public readonly bool AnyCanLaser;
            public readonly bool AnyCanLight;

            public readonly (Part Part, Estimate Estimate)[] WithoutOptic;
            public readonly (Part Part, Estimate Estimate)[] WithOptic;
            public int Count => WithoutOptic.Length;
        }

        private sealed class Search
        {
            // Small enough that price never outweighs a real stat difference.
            private const double CostTieBreak = 1e-9;
            private const double Epsilon = 1e-12;
            private const int MaxDepth = 10;
            private const double Impossible = double.NegativeInfinity;
            // Far above any stat total: a saved part beats any stats, and any number of substitutes.
            private const double SavedPartBonus = 100_000;
            // For fitting an optic that suits the chosen range. Counted once per build.
            private const double OpticBonus = 10_000;
            // For a red laser and for a flashlight, when wanted. Each counted once per build.
            private const double LaserBonus = 5_000;
            private const double LightBonus = 5_000;
            private const double SuppressorBonus = 5_000;
            // For putting something else where the saved part is unavailable.
            private const double SubstituteBonus = 1_000;

            private readonly Weapon _weapon;
            private readonly IReadOnlyDictionary<string, Part> _catalog;
            private readonly BuildOptions _options;
            private readonly SavedBuild? _saved;
            private readonly bool _constrained;
            private readonly long _money;
            private readonly HashSet<string> _clashing;
            private readonly Dictionary<string, List<Offer>> _offers;
            private readonly Dictionary<(string, int, string), Estimate> _partMemo =
                new Dictionary<(string, int, string), Estimate>();
            private readonly Dictionary<(Slot, int, string), CandidateList> _candidates =
                new Dictionary<(Slot, int, string), CandidateList>();

            private readonly Dictionary<string, int> _used = new Dictionary<string, int>();
            private readonly Dictionary<string, int> _blocked = new Dictionary<string, int>();
            private readonly List<BuildStep> _chosen = new List<BuildStep>();

            private double _ergo;
            private double _recoil;
            private long _cost;
            private double _bonus;
            private int _optics;
            private int _lasers;
            private int _lights;
            private int _steps;
            private bool _limitHit;

            private double _bestScore = Impossible;
            private List<BuildStep>? _best;

            public Search(Weapon weapon, IReadOnlyDictionary<string, Part> catalog, IEnumerable<Offer> offers,
                BuildOptions options, SavedBuild? saved, bool constrained)
            {
                _saved = saved;
                _weapon = weapon;
                _catalog = catalog;
                _options = options;
                _constrained = constrained;
                _money = constrained ? options.Money : long.MaxValue;
                _offers = offers
                    .Where(o => o.Quantity > 0)
                    .GroupBy(o => o.PartId)
                    .ToDictionary(g => g.Key, g => g.OrderBy(o => o.PriceRoubles).ThenBy(o => o.Source).ToList());
                _clashing = FindClashingParts();
            }

            /// <summary>Parts on this weapon that exclude, or are excluded by, another part that could be on it.</summary>
            private HashSet<string> FindClashingParts()
            {
                var reachable = new Dictionary<string, Part> { [_weapon.Id] = _weapon };
                var queue = new Queue<Part>();
                queue.Enqueue(_weapon);
                while (queue.Count > 0)
                    foreach (var id in queue.Dequeue().Slots.SelectMany(s => s.AllowedIds))
                        if (!reachable.ContainsKey(id) && _catalog.TryGetValue(id, out var part))
                        {
                            reachable[id] = part;
                            queue.Enqueue(part);
                        }

                var clashing = new HashSet<string>();
                foreach (var part in reachable.Values)
                    foreach (var other in part.ConflictingIds.Where(reachable.ContainsKey))
                    {
                        clashing.Add(part.Id);
                        clashing.Add(other);
                    }
                return clashing;
            }

            public void StartFrom(IReadOnlyList<BuildStep> build)
            {
                _best = build.ToList();
                _bestScore = Score(
                    build.Sum(s => s.Part.Ergonomics),
                    build.Sum(s => s.Part.RecoilPercent),
                    build.Sum(s => s.Offer.PriceRoubles),
                    build.Sum(s => Value(s.SlotPath, s.Part)) +
                    (build.Any(s => CountsAsOptic(s.SlotPath, s.Part)) ? OpticBonus : 0) +
                    (build.Any(s => IsWantedLaser(s.Part)) ? LaserBonus : 0) +
                    (build.Any(s => IsWantedLight(s.Part)) ? LightBonus : 0));
            }

            private double Score(double ergo, double recoil, long cost, double bonus)
            {
                if (_constrained) ergo = Clamp(_weapon.Ergonomics + ergo) - _weapon.Ergonomics;
                return bonus + _options.RecoilWeight * -recoil + _options.ErgonomicsWeight * ergo - CostTieBreak * cost;
            }

            public BuildResult Run()
            {
                _used[_weapon.Id] = 1;
                Block(_weapon, +1);
                Explore(Push(_weapon, "", 0, null));

                if (_best == null)
                {
                    return new BuildResult
                    {
                        FailureReason = _limitHit
                            ? "No complete build found within the search limit."
                            : "No complete build is possible with the available parts and money.",
                        SavedBuild = _saved,
                        ProvenBest = !_limitHit
                    };
                }

                double recoil = _best.Sum(s => s.Part.RecoilPercent);
                double factor = Math.Max(0, 1 + recoil / 100);
                return new BuildResult
                {
                    Success = true,
                    Steps = _best,
                    TotalCost = _best.Sum(s => s.Offer.PriceRoubles),
                    Ergonomics = Clamp(_weapon.Ergonomics + _best.Sum(s => s.Part.Ergonomics)),
                    RecoilVertical = _weapon.BaseRecoilVertical * factor,
                    RecoilHorizontal = _weapon.BaseRecoilHorizontal * factor,
                    SavedBuild = _saved,
                    Substitutions = FindSubstitutions(_best),
                    Optic = _best.FirstOrDefault(s => CountsAsOptic(s.SlotPath, s.Part)),
                    OpticMissing = _options.Range != null && !_best.Any(s => CountsAsOptic(s.SlotPath, s.Part)),
                    LaserMissing = _options.WantRedLaser && !_best.Any(s => IsWantedLaser(s.Part)),
                    LightMissing = _options.WantLight && !_best.Any(s => IsWantedLight(s.Part)),
                    SuppressorMissing = _options.Muzzle == MuzzleChoice.Silenced && !_best.Any(s => s.Part.IsSuppressor),
                    ProvenBest = !_limitHit
                };
            }

            private List<Substitution> FindSubstitutions(List<BuildStep> build)
            {
                var result = new List<Substitution>();
                if (_saved == null) return result;

                foreach (var wanted in _saved.Parts.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    var used = build.FirstOrDefault(s => s.SlotPath == wanted.Key)?.Part;
                    if (used?.Id != wanted.Value) result.Add(new Substitution(wanted.Key, wanted.Value, used));
                }
                return result;
            }

            private bool IsSaved(string path, string partId) =>
                _saved != null && _saved.Parts.TryGetValue(path, out var id) && id == partId;

            private bool IsPinned(string path, string partId) =>
                _options.Pinned.TryGetValue(path, out var id) && id == partId;

            /// <summary>The player chose this part for this slot, by saving or pinning it.</summary>
            private bool IsKept(string path, string partId) => IsSaved(path, partId) || IsPinned(path, partId);

            private double? Preference(Part part) =>
                _options.Range is BuildRange range && part.Sight == SightKind.Optic
                    ? RangeProfile.OpticPreference(range, part.MinZoom, part.MaxZoom)
                    : null;

            private bool CountsAsOptic(string path, Part part) =>
                _options.Range != null && part.Sight != SightKind.None &&
                (IsKept(path, part.Id) || Preference(part) != null);

            private bool Allowed(string path, Part part) =>
                _options.Range == null || part.Sight == SightKind.None || CountsAsOptic(path, part);

            private bool IsWantedLaser(Part part) => _options.WantRedLaser && part.HasRedLaser;
            private bool IsWantedLight(Part part) => _options.WantLight && part.HasLight;

            /// <summary>
            /// Candidates in the order to try them. While the build still lacks a wanted laser or flashlight, parts
            /// that can bring one go first, those that bring both ahead of the rest. A good build is found sooner,
            /// so more is pruned and a search that hits its limit stops on a better answer.
            /// </summary>
            private IEnumerable<(Part Part, Estimate Estimate)> Ordered((Part Part, Estimate Estimate)[] sorted, CandidateList list)
            {
                if (MissingBonus(list.AnyCanLaser, list.AnyCanLight) == 0) return sorted;
                return sorted
                    .Select((c, i) => (c, i, extra: MissingBonus(c.Estimate.CanLaser, c.Estimate.CanLight)))
                    .OrderByDescending(x => x.extra)
                    .ThenBy(x => x.i)
                    .Select(x => x.c)
                    .ToList();
            }

            /// <summary>The laser and light bonuses still missing from the build that could yet be had.</summary>
            private double MissingBonus(bool canLaser, bool canLight) =>
                (canLaser && _options.WantRedLaser && _lasers == 0 ? LaserBonus : 0) +
                (canLight && _options.WantLight && _lights == 0 ? LightBonus : 0);

            /// <summary>The laser and light bonuses this part would earn, given what the build already has.</summary>
            private double FeatureBonus(Part part, bool hasLaser, bool hasLight) =>
                (IsWantedLaser(part) && !hasLaser ? LaserBonus : 0) +
                (IsWantedLight(part) && !hasLight ? LightBonus : 0);

            /// <summary>What a part adds besides recoil, ergonomics, price and the optic, laser and light bonuses.</summary>
            private double Value(string path, Part part)
            {
                double value = _options.VelocityWeight * part.VelocityPercent +
                               _options.AccuracyWeight * part.AccuracyPercent -
                               _options.BarrelPrecisionWeight * part.BarrelSpread * 1000 +
                               (Preference(part) ?? 0) +
                               _options.MagazineRoundWeight * Math.Min(part.MagazineCapacity, _options.MagazineRoundsCap) +
                               // Only one suppressor fits on a muzzle, so a per-part bonus is earned at most once.
                               (_options.Muzzle == MuzzleChoice.Silenced && part.IsSuppressor ? SuppressorBonus : 0);

                if (_saved != null && _saved.Parts.TryGetValue(path, out var id))
                    value += id == part.Id ? SavedPartBonus : SubstituteBonus;
                return value;
            }

            /// <summary>
            /// A slot the player left empty on a saved part (or on the weapon) stays empty.
            /// Slots on a substitute part are filled as in a default build.
            /// </summary>
            private bool KeptEmpty(Part parent, string parentPath, Slot slot, string path) =>
                _saved != null && !slot.Required && !_saved.Parts.ContainsKey(path) &&
                !_options.Pinned.ContainsKey(path) && !HasPinBelow(path) &&
                (parentPath.Length == 0 || IsSaved(parentPath, parent.Id));

            private void Explore(OpenSlot? open)
            {
                if (_limitHit) return;
                if (++_steps > _options.MaxSearchSteps)
                {
                    _limitHit = true;
                    return;
                }

                double current = _bonus + _options.RecoilWeight * -_recoil + _options.ErgonomicsWeight * _ergo -
                                 CostTieBreak * _cost;
                double limit = ((_optics > 0 ? open?.Bound : open?.OpticBound) ?? 0) +
                               MissingBonus(open?.CanLaser == true, open?.CanLight == true);
                if (current + limit <= _bestScore + Epsilon) return;
                if (_cost > _money - (open?.MinCost ?? 0)) return;

                if (open == null)
                {
                    RecordIfBest();
                    return;
                }

                open = MostContestedFirst(open);
                bool mustFill = MustFill(open.Slot, open.Path);

                bool hasOptic = _optics > 0;
                var list = Candidates(open.Slot, open.Path, open.Depth);

                foreach (var candidate in Ordered(hasOptic ? list.WithOptic : list.WithoutOptic, list))
                {
                    var part = candidate.Part;
                    double best = candidate.Estimate.Limit(hasOptic);
                    if (double.IsNegativeInfinity(best)) continue;
                    double extra = MissingBonus(candidate.Estimate.CanLaser, candidate.Estimate.CanLight);
                    // A part that cannot add anything is never better than leaving the slot empty.
                    if (!mustFill && best + extra <= 0 && !HasPinBelow(open.Path)) continue;
                    if (Count(_blocked, part.Id) > 0 || part.ConflictingIds.Any(id => Count(_used, id) > 0)) continue;

                    var offer = NextOffer(part.Id, open.Path);
                    if (offer == null || offer.PriceRoubles > _money - _cost) continue;

                    bool optic = CountsAsOptic(open.Path, part);
                    bool laser = IsWantedLaser(part), light = IsWantedLight(part);
                    double value = Value(open.Path, part) + (optic && !hasOptic ? OpticBonus : 0) +
                                   FeatureBonus(part, _lasers > 0, _lights > 0);
                    Apply(part, offer, +1);
                    _bonus += value;
                    if (optic) _optics++;
                    if (laser) _lasers++;
                    if (light) _lights++;
                    _chosen.Add(new BuildStep(open.Path, part, offer));
                    Explore(Push(part, open.Path, open.Depth + 1, open.Next));
                    _chosen.RemoveAt(_chosen.Count - 1);
                    if (light) _lights--;
                    if (laser) _lasers--;
                    if (optic) _optics--;
                    _bonus -= value;
                    Apply(part, offer, -1);

                    // Nothing after this candidate can score higher, and this one limits no other slot. Not so
                    // while a later candidate could still bring a missing laser or flashlight.
                    if (!_constrained && candidate.Estimate.FreeScore >= best - Epsilon && !HasPinBelow(open.Path) &&
                        MissingBonus(list.AnyCanLaser, list.AnyCanLight) == 0) return;
                }

                if (!mustFill) Explore(open.Next);
            }

            private void RecordIfBest()
            {
                if (_options.Pinned.Keys.Any(path => _chosen.All(s => s.SlotPath != path))) return;

                double score = Score(_ergo, _recoil, _cost, _bonus);
                if (score <= _bestScore + Epsilon) return;

                _bestScore = score;
                _best = new List<BuildStep>(_chosen);
            }

            private static double Clamp(double ergonomics) => Math.Max(0, Math.Min(100, ergonomics));

            private OpenSlot? Push(Part part, string parentPath, int depth, OpenSlot? next)
            {
                var head = next;
                if (depth >= MaxDepth) return head;

                for (int i = part.Slots.Count - 1; i >= 0; i--)
                {
                    var slot = part.Slots[i];
                    string path = parentPath.Length == 0 ? slot.Name : parentPath + "/" + slot.Name;
                    if (KeptEmpty(part, parentPath, slot, path)) continue;
                    var bound = SlotBound(slot, path, depth);
                    head = Link(new OpenSlot(slot, path, depth, head) { Own = bound });
                }
                return head;
            }

            private static OpenSlot Link(OpenSlot node)
            {
                double rest = node.Next?.Bound ?? 0, opticRest = node.Next?.OpticBound ?? 0;
                node.Bound = node.Own.Score + rest;
                node.OpticBound = Math.Max(node.Own.OpticScore + rest, node.Own.Score + opticRest);
                node.MinCost = node.Own.MinCost + (node.Next?.MinCost ?? 0);
                node.CanLaser = node.Own.CanLaser || node.Next?.CanLaser == true;
                node.CanLight = node.Own.CanLight || node.Next?.CanLight == true;
                return node;
            }

            /// <summary>
            /// Moves the slot where clashing parts matter most to the front. Deciding those first
            /// makes the upper limit accurate sooner, so far fewer combinations need to be tried.
            /// </summary>
            private static OpenSlot MostContestedFirst(OpenSlot head)
            {
                var chosen = head;
                for (var node = head.Next; node != null; node = node.Next)
                    if (node.Own.OpticScore - node.Own.FreeScore > chosen.Own.OpticScore - chosen.Own.FreeScore + Epsilon)
                        chosen = node;
                if (chosen == head) return head;

                var before = new Stack<OpenSlot>();
                for (var node = head; node != chosen; node = node.Next!)
                    before.Push(node);

                var rest = chosen.Next;
                while (before.Count > 0)
                {
                    var n = before.Pop();
                    rest = Link(new OpenSlot(n.Slot, n.Path, n.Depth, rest) { Own = n.Own });
                }
                return Link(new OpenSlot(chosen.Slot, chosen.Path, chosen.Depth, rest) { Own = chosen.Own });
            }

            private bool MustFill(Slot slot, string path) =>
                slot.Required || _options.Pinned.ContainsKey(path) ||
                (_options.AlwaysFill.Contains(slot.Name) && Candidates(slot, path, 0).Count > 0);

            private bool HasPinBelow(string path) =>
                _options.Pinned.Keys.Any(k => k.StartsWith(path + "/", StringComparison.Ordinal));

            private Estimate SlotBound(Slot slot, string path, int depth)
            {
                var candidates = Candidates(slot, path, depth);
                bool mustFill = slot.Required || _options.Pinned.ContainsKey(path) ||
                                (_options.AlwaysFill.Contains(slot.Name) && candidates.Count > 0);

                double best = Impossible, optic = Impossible, free = Impossible;
                long minCost = long.MaxValue;
                foreach (var c in candidates.WithoutOptic)
                {
                    best = Math.Max(best, c.Estimate.Score);
                    optic = Math.Max(optic, c.Estimate.OpticScore);
                    free = Math.Max(free, c.Estimate.FreeScore);
                    minCost = Math.Min(minCost, c.Estimate.MinCost);
                }

                bool laser = candidates.AnyCanLaser, light = candidates.AnyCanLight;
                if (!mustFill) return new Estimate(Math.Max(0, best), Math.Max(0, optic), Math.Max(0, free), 0, laser, light);
                return new Estimate(best, optic, free, candidates.Count > 0 ? minCost : 0, laser, light);
            }

            /// <summary>Parts that could go in a slot, best possible score first.</summary>
            private CandidateList Candidates(Slot slot, string path, int depth)
            {
                var key = (slot, depth, PathKey(path));
                if (_candidates.TryGetValue(key, out var cached)) return cached;
                IEnumerable<string> ids = slot.AllowedIds;
                if (_options.Pinned.TryGetValue(path, out var pinned))
                    ids = slot.AllowedIds.Where(id => id == pinned);

                var result = new List<(Part Part, Estimate Estimate)>();
                foreach (var id in ids)
                {
                    if (!_catalog.TryGetValue(id, out var part)) continue;
                    if (pinned == null && !_offers.ContainsKey(id)) continue;
                    if (!Allowed(path, part)) continue;
                    var e = PartBound(part, path, depth);
                    if (e.OpticScore > Impossible) result.Add((part, e));
                }

                // Loud: no suppressor, unless the slot must be filled and nothing else goes in it.
                if (pinned == null && _options.Muzzle == MuzzleChoice.Loud &&
                    (!slot.Required || result.Any(c => !c.Part.IsSuppressor)))
                    result.RemoveAll(c => c.Part.IsSuppressor);

                // The wanted magazine size if any is on offer, otherwise the floor, otherwise whatever there is.
                if (pinned == null)
                {
                    int smallest = new[] { _options.MinMagazineCapacity, _options.MagazineFloor }
                        .FirstOrDefault(min => result.Any(c => c.Part.MagazineCapacity >= min));
                    if (smallest > 0)
                        result.RemoveAll(c => c.Part.MagazineCapacity > 0 && c.Part.MagazineCapacity < smallest &&
                                              !IsSaved(path, c.Part.Id));
                }

                var list = new CandidateList(result);
                _candidates[key] = list;
                return list;
            }

            /// <summary>Pins and saved parts depend on the slot path; without them it makes no difference.</summary>
            private string PathKey(string path) => _saved == null && _options.Pinned.Count == 0 ? "" : path;

            private Estimate PartBound(Part part, string path, int depth)
            {
                bool isPinned = _options.Pinned.TryGetValue(path, out var pinnedId) && pinnedId == part.Id;
                long price = isPinned ? 0 : _offers[part.Id][0].PriceRoubles;

                var key = (part.Id, depth, PathKey(path));
                if (_partMemo.TryGetValue(key, out var cached)) return cached;

                double own = Value(path, part) + _options.RecoilWeight * -part.RecoilPercent +
                             _options.ErgonomicsWeight * part.Ergonomics - CostTieBreak * price;
                bool isOptic = CountsAsOptic(path, part);
                bool unlimited = isPinned || _offers[part.Id][0].Quantity == Offer.Unlimited;
                // A part whose bonus may already be taken is never "free": its real value depends on the rest.
                bool featured = IsWantedLaser(part) || IsWantedLight(part);
                double free = unlimited && !isOptic && !featured && !_clashing.Contains(part.Id) ? own : Impossible;
                long minCost = price;
                // What the children add, without and with the optic bonus still to be had.
                double below = 0, belowOptic = 0;
                bool canLaser = IsWantedLaser(part), canLight = IsWantedLight(part);

                foreach (var slot in part.Slots)
                {
                    if (depth + 1 >= MaxDepth)
                    {
                        if (slot.Required) below = belowOptic = free = Impossible;
                        continue;
                    }
                    string childPath = path + "/" + slot.Name;
                    if (KeptEmpty(part, path, slot, childPath)) continue;
                    var child = SlotBound(slot, childPath, depth + 1);
                    belowOptic = Math.Max(belowOptic + child.Score, below + child.OpticScore);
                    below += child.Score;
                    canLaser |= child.CanLaser;
                    canLight |= child.CanLight;
                    free += child.FreeScore;
                    minCost += child.MinCost;
                }

                double score = own + below, opticScore = own + belowOptic;
                if (isOptic)
                {
                    opticScore = own + OpticBonus + below;
                    // Only an optic the player chose may be added when there already is one.
                    if (!IsKept(path, part.Id)) score = Impossible;
                }

                var estimate = new Estimate(score, opticScore, free, minCost, canLaser, canLight);
                _partMemo[key] = estimate;
                return estimate;
            }

            /// <summary>The cheapest unit of this part not already used elsewhere in the build.</summary>
            private Offer? NextOffer(string partId, string path)
            {
                if (_options.Pinned.TryGetValue(path, out var pinned) && pinned == partId)
                    return new Offer(partId, SourceKind.Installed, "Installed", 0, 1);

                if (!_offers.TryGetValue(partId, out var list)) return null;

                long skip = _chosen.Count(s => s.Part.Id == partId && s.Offer.Source != SourceKind.Installed);
                foreach (var offer in list)
                {
                    if (skip < offer.Quantity) return offer;
                    skip -= offer.Quantity;
                }
                return null;
            }

            private void Apply(Part part, Offer offer, int sign)
            {
                _ergo += sign * part.Ergonomics;
                _recoil += sign * part.RecoilPercent;
                _cost += sign * offer.PriceRoubles;
                _used[part.Id] = Count(_used, part.Id) + sign;
                Block(part, sign);
            }

            private void Block(Part part, int sign)
            {
                foreach (var id in part.ConflictingIds)
                    _blocked[id] = Count(_blocked, id) + sign;
            }

            private static int Count(Dictionary<string, int> map, string key) =>
                map.TryGetValue(key, out var n) ? n : 0;
        }
    }
}
