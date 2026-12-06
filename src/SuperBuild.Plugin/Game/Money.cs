using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using EFT.Trading;

namespace SuperCraft.Plugin.Game
{
    /// <summary>Roubles in the stash, and picking stacks to pay with.</summary>
    internal static class Money
    {
        public const string RoublesId = "5449016a4bdc2d6f028b456f";

        public static IEnumerable<Item> Roubles(Stash stash) =>
            stash.GetAllItems().Where(i => i.StringTemplateId == RoublesId && i.PinLockState != EItemPinLockState.Locked);

        public static long Total(Stash stash) => Roubles(stash).Sum(i => (long)i.StackObjectsCount);

        /// <summary>Stacks covering the price, largest first, or null if there is not enough.</summary>
        public static TradingItemReference[]? PickPayment(Stash stash, long price)
        {
            var payment = new List<TradingItemReference>();
            long left = price;
            foreach (var stack in Roubles(stash).OrderByDescending(i => i.StackObjectsCount))
            {
                int take = (int)Math.Min(left, stack.StackObjectsCount);
                payment.Add(new TradingItemReference { Item = stack, Count = take });
                left -= take;
                if (left <= 0)
                {
                    return payment.ToArray();
                }
            }
            return null;
        }
    }
}
