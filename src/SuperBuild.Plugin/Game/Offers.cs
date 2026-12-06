using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI.Ragfair;
using SuperCraft.Core;
using CorePartWeapon = SuperCraft.Core.Weapon;
using FleaOffer = EFT.UI.Ragfair.Offer;
using Item = EFT.InventoryLogic.Item;
using Offer = SuperCraft.Core.Offer;

namespace SuperCraft.Plugin.Game
{
    /// <summary>An offer the planners may pick to buy from, priced per unit, and how to pay for it.</summary>
    internal abstract class Purchase
    {
        protected Purchase(string templateId, long price)
        {
            TemplateId = templateId;
            Price = price;
        }

        public string TemplateId { get; }
        public long Price { get; }

        /// <summary>Sends the purchase of <paramref name="count"/> units, paying with the given rouble stacks.</summary>
        public abstract Task<IResult> Confirm(TradingItemReference[] payment, int count = 1);
    }

    internal sealed class TraderPurchase : Purchase
    {
        private readonly Trader _trader;
        private readonly string _traderId;
        private readonly Item _assortItem;

        public TraderPurchase(Trader trader, string traderId, Item assortItem, long price)
            : base(assortItem.StringTemplateId, price)
        {
            _trader = trader;
            _traderId = traderId;
            _assortItem = assortItem;
        }

        public override Task<IResult> Confirm(TradingItemReference[] payment, int count = 1) =>
            _trader._trading.ConfirmPurchase(_traderId, _assortItem.Id, count, 0, payment);
    }

    internal sealed class FleaPurchase : Purchase
    {
        private readonly RagFair _ragfair;
        private readonly FleaOffer _offer;

        public FleaPurchase(RagFair ragfair, FleaOffer offer, long price)
            : base(offer.Item.StringTemplateId, price)
        {
            _ragfair = ragfair;
            _offer = offer;
        }

        public override Task<IResult> Confirm(TradingItemReference[] payment, int count = 1)
        {
            var money = payment.Select(p => new ItemReference
            {
                Id = p.Item.Id,
                TemplateId = Money.RoublesId,
                ExistingCount = p.Count,
                RequiredCount = p.Count
            }).ToList();
            return _ragfair.Purchase(new CommoditiesToPurchase { new CommodityToPurchase(_offer, count, money) });
        }
    }

    /// <summary>
    /// Gathers every way of getting an item: on the weapon, spare in the stash, or bought for roubles from a
    /// trader or the flea market.
    /// </summary>
    internal sealed class OfferSet
    {
        // Flea search codes, as the server reads them.
        private const int FleaCurrencyRoubles = 1;
        private const int FleaAnyOwner = 0;

        public List<Offer> Offers { get; } = new List<Offer>();

        /// <summary>Keyed by the Offer object itself (Offer does not override Equals).</summary>
        public Dictionary<Offer, Purchase> Purchases { get; } = new Dictionary<Offer, Purchase>();

        public void AddOnWeapon(Item weapon, IReadOnlyDictionary<string, Part> catalog)
        {
            // Offered as free stash parts rather than "Installed": the optimizer reserves Installed for
            // pinned parts and does not count how many of them there are.
            foreach (var group in weapon.GetAllItems().Skip(1)
                         .Where(i => catalog.ContainsKey(i.StringTemplateId))
                         .GroupBy(i => i.StringTemplateId))
            {
                Offers.Add(new Offer(group.Key, SourceKind.Stash, "On weapon", 0, group.Count()));
            }
        }

        public void AddSpares(IEnumerable<Item> spares)
        {
            foreach (var group in spares.GroupBy(i => i.StringTemplateId))
            {
                Offers.Add(Offer.FromStash(group.Key, group.Count()));
            }
        }

        /// <summary>
        /// Only offers for the wanted templates, paid in roubles alone, for a single loose item (nothing attached),
        /// at the player's loyalty level.
        /// </summary>
        public async Task AddTraders(IEnumerable<Trader> traders, ICollection<string> wanted)
        {
            foreach (var trader in traders)
            {
                if (!trader.Info.Available)
                {
                    continue;
                }
                try
                {
                    await trader.RefreshAssortment(createIfNotExists: true, ignoreTimeout: true);
                }
                catch (Exception e)
                {
                    SuperCraftPlugin.Log.LogWarning($"Could not load {trader.LocalizedName}'s offers: {e.Message}");
                    continue;
                }

                var assortment = trader.CurrentAssortment;
                if (assortment?._stashGrid == null)
                {
                    continue;
                }

                int added = 0;
                foreach (var item in assortment._stashGrid.ContainedItems.Keys.ToList())
                {
                    if (!wanted.Contains(item.StringTemplateId))
                    {
                        continue;
                    }
                    // Sold with other parts attached: buying it would bring parts the build did not choose.
                    if (item.GetAllItems().Skip(1).Any())
                    {
                        continue;
                    }
                    if (assortment.LoyalLevelItems != null &&
                        assortment.LoyalLevelItems.TryGetValue(item.Id, out int level) &&
                        level > trader.Info.LoyaltyLevel)
                    {
                        continue;
                    }

                    var scheme = assortment.GetSchemeForItem(item);
                    // The game's own purchase always uses the first scheme, so only that one counts.
                    if (scheme == null || scheme.Count == 0 || scheme[0].Count != 1 || scheme[0][0]._tpl != Money.RoublesId)
                    {
                        continue;
                    }
                    long price = (long)Math.Ceiling(scheme[0][0].count);

                    int quantity = item.UnlimitedCount ? Offer.Unlimited : item.StackObjectsCount;
                    if (item.BuyRestrictionMax > 0)
                    {
                        int left = (int)(item.BuyRestrictionMax * assortment._buyRestrictionMul) - item.BuyRestrictionCurrent;
                        quantity = Math.Min(quantity, left);
                    }

                    if (Add(item.StringTemplateId, SourceKind.Trader, trader.LocalizedName, price, quantity,
                            new TraderPurchase(trader, assortment._traderId, item, price)))
                    {
                        added++;
                    }
                }
                SuperCraftPlugin.Log.LogInfo($"{trader.LocalizedName}: {added} usable rouble offers.");
            }
        }

        /// <summary>
        /// The cheapest rouble offer on the flea market for each wanted template, in one "build" search (the
        /// same search the presets screen uses to find parts). The server drops barter, dollar and euro offers,
        /// locked offers and offers that must be bought whole.
        /// </summary>
        public async Task AddFlea(IEftSession? session, ICollection<string> wanted)
        {
            var ragfair = session?.RagFair;
            if (session == null || ragfair == null || !ragfair.Available)
            {
                SuperCraftPlugin.Log.LogInfo("Flea market not available (not unlocked yet?); using traders only.");
                return;
            }

            var build = wanted.ToDictionary(id => id, _ => 1);
            if (build.Count == 0)
            {
                return;
            }

            var result = await session.GetOffers(page: 0, limit: build.Count, sortType: (int)ESortType.Price,
                direction: false, currency: FleaCurrencyRoubles, priceFrom: 0, priceTo: 0, quantityFrom: 0,
                quantityTo: 0, conditionFrom: 0, conditionTo: 100, oneHourExpiration: false, removeBartering: true,
                offerOwnerType: FleaAnyOwner, onlyFunctional: true, handbookId: string.Empty,
                linkedSearchId: string.Empty, neededSearchId: string.Empty, buildItems: build, buildCount: 1,
                updateOfferCount: false);
            if (result.Failed || result.Value?.offers == null)
            {
                SuperCraftPlugin.Log.LogWarning($"Flea market search failed: {result.Error}");
                return;
            }

            int added = 0;
            foreach (var offer in result.Value.offers)
            {
                if (offer?.Item == null || offer.NotAvailable || offer.Locked || offer.SellInOnePiece)
                {
                    continue;
                }
                string templateId = offer.Item.StringTemplateId;
                if (!wanted.Contains(templateId) || offer.Item.GetAllItems().Skip(1).Any())
                {
                    continue;
                }
                // Checked again here rather than trusting the search: only a plain rouble price will do.
                if (offer.Requirements == null || offer.Requirements.Length != 1 ||
                    offer.Requirements[0].TemplateId != Money.RoublesId)
                {
                    continue;
                }
                long price = (long)Math.Ceiling(offer.Requirements[0].PreciseCount);

                int quantity = offer.UnlimitedCount ? Offer.Unlimited : offer.Quantity;
                if (offer.BuyRestrictionMax > 0)
                {
                    quantity = Math.Min(quantity, offer.BuyRestrictionMax - offer.BuyRestrictionCurrent);
                }

                string seller = "Flea: " + (offer.User?.Nickname ?? "unknown");
                if (Add(templateId, SourceKind.Flea, seller, price, quantity, new FleaPurchase(ragfair, offer, price)))
                {
                    added++;
                }
            }
            SuperCraftPlugin.Log.LogInfo($"Flea market: {added} usable rouble offers for {build.Count} wanted items.");
        }

        private bool Add(string templateId, SourceKind source, string seller, long price, int quantity, Purchase purchase)
        {
            if (quantity <= 0 || price <= 0)
            {
                return false;
            }
            var offer = new Offer(templateId, source, seller, price, quantity);
            Offers.Add(offer);
            Purchases[offer] = purchase;
            return true;
        }

        /// <summary>Every part that could end up on the weapon, following slots down from it.</summary>
        public static HashSet<string> Reachable(CorePartWeapon weapon, IReadOnlyDictionary<string, Part> catalog)
        {
            var seen = new HashSet<string>();
            var queue = new Queue<Part>();
            queue.Enqueue(weapon);
            while (queue.Count > 0)
            {
                foreach (var slot in queue.Dequeue().Slots)
                {
                    foreach (var id in slot.AllowedIds)
                    {
                        if (catalog.TryGetValue(id, out var part) && seen.Add(id))
                        {
                            queue.Enqueue(part);
                        }
                    }
                }
            }
            return seen;
        }
    }
}
