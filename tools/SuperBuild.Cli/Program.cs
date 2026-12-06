using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SuperBuild.Core;

if (args.Length < 3)
{
    Console.WriteLine("Usage: SuperBuild.Cli <items.json> <handbook.json> <weapon name or id> [--range close|mid|long] [--save <build name>]");
    Console.WriteLine("Saved builds are kept in saved-builds.json in the current folder.");
    return 1;
}

using var items = JsonDocument.Parse(File.ReadAllBytes(args[0]));
using var handbook = JsonDocument.Parse(File.ReadAllBytes(args[1]));

var catalog = new Dictionary<string, Part>();
foreach (var entry in items.RootElement.EnumerateObject())
{
    var item = entry.Value;
    if (item.GetProperty("_type").GetString() != "Item") continue;
    var props = item.GetProperty("_props");
    var name = item.GetProperty("_name").GetString()!;

    Part part = props.TryGetProperty("RecoilForceUp", out var up) && up.GetDouble() > 0
        ? new Weapon(entry.Name, name)
        {
            BaseRecoilVertical = up.GetDouble(),
            BaseRecoilHorizontal = Number(props, "RecoilForceBack")
        }
        : new Part(entry.Name, name);
    part.Ergonomics = Number(props, "Ergonomics");
    part.RecoilPercent = Number(props, "Recoil");

    if (props.TryGetProperty("Slots", out var slots))
        foreach (var slot in slots.EnumerateArray())
        {
            var allowed = slot.GetProperty("_props").GetProperty("filters").EnumerateArray()
                .SelectMany(f => f.GetProperty("Filter").EnumerateArray())
                .Select(id => id.GetString()!);
            part.Slots.Add(new Slot(
                slot.GetProperty("_name").GetString()!,
                slot.TryGetProperty("_required", out var required) && required.GetBoolean(),
                allowed));
        }

    if (props.TryGetProperty("ConflictingItems", out var conflicts))
        foreach (var id in conflicts.EnumerateArray())
            part.ConflictingIds.Add(id.GetString()!);

    if (name.StartsWith("mag_") && props.TryGetProperty("Cartridges", out var cartridges) && cartridges.GetArrayLength() > 0)
        part.MagazineCapacity = (int)Number(cartridges[0], "_max_count");

    part.VelocityPercent = Number(props, "Velocity");
    part.AccuracyPercent = Number(props, "Accuracy");

    var kinds = Ancestors(items.RootElement, item).ToList();
    part.IsSuppressor = kinds.Contains("Silencer");
    if (kinds.Contains("Barrel")) part.BarrelSpread = Number(props, "CenterOfImpact");
    if (kinds.Contains("Sights") && !kinds.Contains("IronSight"))
    {
        part.Sight = kinds.Contains("SpecialScope") ? SightKind.Special : SightKind.Optic;
        var zooms = new List<double>();
        if (props.TryGetProperty("Zooms", out var modes))
            zooms.AddRange(modes.EnumerateArray().SelectMany(m => m.EnumerateArray()).Select(z => z.GetDouble()));
        // Some magnified scopes are listed as 1x in the data; their names carry the real figure.
        if ((kinds.Contains("OpticScope") || kinds.Contains("AssaultScope")) && zooms.All(z => z <= 1))
        {
            var named = Regex.Match(name, @"(?:(\d+(?:,\d+)?)-)?(\d+(?:,\d+)?)x(?=\d|_|$)");
            if (named.Success)
                zooms = named.Groups.Cast<Group>().Skip(1).Where(g => g.Success)
                    .Select(g => double.Parse(g.Value.Replace(',', '.'), CultureInfo.InvariantCulture)).ToList();
        }
        if (zooms.Count > 0)
        {
            part.MinZoom = zooms.Min();
            part.MaxZoom = zooms.Max();
        }
    }

    TacticalDevices.Classify(part);
    catalog[entry.Name] = part;
}

// Stand-in prices. The real mod must use live trader and flea offers.
var offers = handbook.RootElement.GetProperty("Items").EnumerateArray()
    .Select(i => new Offer(i.GetProperty("Id").GetString()!, SourceKind.Trader, "Handbook price",
        (long)Number(i, "Price")))
    .ToList();

var weapon = catalog.Values.OfType<Weapon>()
    .FirstOrDefault(w => w.Id == args[2] || w.Name.Equals(args[2], StringComparison.OrdinalIgnoreCase));
if (weapon == null)
{
    Console.WriteLine($"No weapon '{args[2]}'. Names containing it:");
    foreach (var w in catalog.Values.OfType<Weapon>().Where(w => w.Name.Contains(args[2], StringComparison.OrdinalIgnoreCase)))
        Console.WriteLine("  " + w.Name);
    return 1;
}

var range = BuildRange.Mid;
var rangeAt = Array.IndexOf(args, "--range");
if (rangeAt >= 0 && (rangeAt + 1 >= args.Length || !Enum.TryParse(args[rangeAt + 1], true, out range)))
{
    Console.WriteLine("--range must be close, mid or long.");
    return 1;
}

var muzzle = MuzzleChoice.Any;
var muzzleAt = Array.IndexOf(args, "--muzzle");
if (muzzleAt >= 0 && (muzzleAt + 1 >= args.Length || !Enum.TryParse(args[muzzleAt + 1], true, out muzzle)))
{
    Console.WriteLine("--muzzle must be any, loud or silenced.");
    return 1;
}

var store = new SavedBuildStore("saved-builds.json");
var timer = Stopwatch.StartNew();
var buildOptions = RangeProfile.Options(range);
buildOptions.Muzzle = muzzle;
var result = BuildOptimizer.Optimize(weapon, catalog, offers, buildOptions, store.ActiveFor(weapon.Id, range));
timer.Stop();

if (!result.Success)
{
    Console.WriteLine($"{weapon.Name}: {result.FailureReason}");
    return 2;
}

Console.WriteLine($"{weapon.Name}, {range} range" + (muzzle == MuzzleChoice.Any ? "" : $", {muzzle.ToString().ToLowerInvariant()}"));
Console.WriteLine(result.Optic is { } optic
    ? $"Optic      {optic.Part.Name} ({optic.Part.MinZoom:0.##}x to {optic.Part.MaxZoom:0.##}x)"
    : "Optic      none that suits this range could be fitted");
Console.WriteLine("Laser      " + (result.Steps.FirstOrDefault(s => s.Part.HasRedLaser)?.Part.Name ?? "no red laser could be fitted"));
Console.WriteLine("Light      " + (result.Steps.FirstOrDefault(s => s.Part.HasLight)?.Part.Name ?? "no flashlight could be fitted"));
Console.WriteLine("Suppressor " + (result.Steps.FirstOrDefault(s => s.Part.IsSuppressor)?.Part.Name ??
                                   (result.SuppressorMissing ? "none could be fitted" : "none")));
if (result.SavedBuild != null)
    Console.WriteLine($"Following saved build '{result.SavedBuild.Name}' ({result.SavedBuild.Id})");
foreach (var missing in result.Substitutions)
    Console.WriteLine($"  Unavailable at {missing.SlotPath}: {missing.SavedPartId}, using {missing.Replacement?.Name ?? "nothing"}");
foreach (var step in result.Steps)
    Console.WriteLine($"  {step.SlotPath,-70} {step.Part.Name}  (ergo {step.Part.Ergonomics:+0.#;-0.#;0}, recoil {step.Part.RecoilPercent:+0.#;-0.#;0}%)");
Console.WriteLine($"Ergonomics {weapon.Ergonomics} -> {result.Ergonomics:0.#}");
Console.WriteLine($"Recoil     {weapon.BaseRecoilVertical}/{weapon.BaseRecoilHorizontal} -> {result.RecoilVertical:0}/{result.RecoilHorizontal:0}");
Console.WriteLine($"Cost       {result.TotalCost:N0} RUB (handbook prices)");
Console.WriteLine($"Proven best: {result.ProvenBest}, {timer.ElapsedMilliseconds} ms");

// The two choices of the right-click "Buy Ammo" menu, for the magazine in this build.
var magazine = result.Steps.Select(s => s.Part.MagazineCapacity).FirstOrDefault(c => c > 0);
var compatible = CompatibleAmmo(items.RootElement, weapon.Id, result.Steps.FirstOrDefault(s => s.Part.MagazineCapacity > 0)?.Part.Id);
foreach (var choice in new[] { AmmoChoice.Best, AmmoChoice.Balanced })
{
    var plan = AmmoPlanner.Plan(choice, magazine, compatible, offers);
    Console.WriteLine(plan.Success
        ? $"Ammo {choice,-9} {plan.Ammo!.Name} (penetration {plan.Ammo.Penetration}), {plan.Rounds} rds, {plan.TotalCost:N0} RUB"
        : $"Ammo {choice,-9} {plan.FailureReason}");
}

var saveAt = Array.IndexOf(args, "--save");
if (saveAt >= 0 && saveAt + 1 < args.Length)
{
    var build = store.Save(args[saveAt + 1], weapon.Id, range, result.Steps.ToDictionary(s => s.SlotPath, s => s.Part.Id));
    Console.WriteLine($"Saved as '{build.Name}' ({build.Id})");
}
return 0;

// Rounds that fit both the chamber and the magazine.
static List<Ammo> CompatibleAmmo(JsonElement all, string weaponId, string? magazineId)
{
    static HashSet<string> Accepted(JsonElement all, string id, string list)
    {
        var ids = new HashSet<string>();
        if (all.GetProperty(id).GetProperty("_props").TryGetProperty(list, out var holders))
            foreach (var holder in holders.EnumerateArray())
                foreach (var filter in holder.GetProperty("_props").GetProperty("filters").EnumerateArray())
                    foreach (var allowed in filter.GetProperty("Filter").EnumerateArray())
                        ids.Add(allowed.GetString()!);
        return ids;
    }

    if (magazineId == null) return new List<Ammo>();
    var fits = Accepted(all, magazineId, "Cartridges");
    var chamber = Accepted(all, weaponId, "Chambers");
    if (chamber.Count > 0) fits.IntersectWith(chamber);

    var result = new List<Ammo>();
    foreach (var id in fits)
    {
        if (!all.TryGetProperty(id, out var item)) continue;
        var props = item.GetProperty("_props");
        result.Add(new Ammo(id, item.GetProperty("_name").GetString()!)
        {
            Penetration = (int)Number(props, "PenetrationPower"),
            ArmorDamage = (int)Number(props, "ArmorDamage"),
            Damage = (int)Number(props, "Damage"),
            Speed = Number(props, "InitialSpeed")
        });
    }
    return result;
}

static IEnumerable<string> Ancestors(JsonElement all, JsonElement item)
{
    while (item.TryGetProperty("_parent", out var id) && all.TryGetProperty(id.GetString()!, out item))
        yield return item.GetProperty("_name").GetString()!;
}

static double Number(JsonElement e, string name) =>
    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
