using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Ragfair;
using SPTarkov.Server.Core.Services.Ragfair;
using SPTarkov.Server.Core.Utils;
using SuperBuild.Core;

namespace SuperBuild.Server;

/// <summary>
/// Keeps the flea market stocked with BOSS rounds. The game's own offer generator only picks items at random,
/// so it would list them rarely. This checks every minute and adds offers until there are plenty, so a lot of
/// rounds can be bought at any time.
/// </summary>
[Injectable(TypePriority = OnUpdateOrder.DialogueCallbacks)]
public class BossFleaStock(
    ISptLogger<BossFleaStock> logger,
    RagfairOfferService offers,
    RagfairOfferGenerator offerGenerator,
    TimeUtil timeUtil,
    RandomUtil random) : IOnUpdate
{
    /// <summary>How many separate offers of each BOSS round the flea market should hold.</summary>
    private const int TargetOffers = 15;

    /// <summary>Rounds in each offer, so about 7,000 of each caliber on sale at once.</summary>
    private const int MinRounds = 200, MaxRounds = 700;

    private const int CheckEverySeconds = 60;

    // The offers are posted as made-up players, like the game's own random offers. A trader offer is no good:
    // the server fills it from that trader's shop stock, which has no BOSS rounds, so the sale would fail.
    // A player offer is filled from the items in the offer itself.

    /// <summary>The offers this mod posted. Only these count, so the game's own random offers can't crowd ours out.</summary>
    private readonly HashSet<MongoId> _ours = new();

    private DateTime _lastCheck = DateTime.MinValue;
    private bool _loggedFailure;

    public Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        if ((DateTime.UtcNow - _lastCheck).TotalSeconds < CheckEverySeconds)
        {
            return Task.FromResult(true);
        }
        _lastCheck = DateTime.UtcNow;

        try
        {
            // Forget offers the server has dropped, so the list doesn't grow forever.
            _ours.RemoveWhere(id => !offers.DoesOfferExist(id));
            foreach (var boss in BossRegistry.Created)
            {
                TopUp(boss.Key, boss.Value);
            }
        }
        catch (Exception e)
        {
            // Never let stocking the shelf break the server's update loop. Say so once, not every minute.
            if (!_loggedFailure)
            {
                logger.Error($"Super Build: could not stock BOSS rounds on the flea market: {e}");
                _loggedFailure = true;
            }
        }
        return Task.FromResult(true);
    }

    private void TopUp(string itemId, BossRegistry.Entry boss)
    {
        // Offers that were sold out, expired or removed no longer count.
        long now = timeUtil.GetTimeStamp();
        int live = (offers.GetOffersOfType(new MongoId(itemId)) ?? Enumerable.Empty<RagfairOffer>())
            .Count(o => _ours.Contains(o.Id) && o.Quantity > 0 && (o.EndTime ?? long.MaxValue) > now);
        int missing = TargetOffers - live;
        for (int i = 0; i < missing; i++)
        {
            int rounds = random.GetInt(MinRounds, MaxRounds);
            var offer = offerGenerator.CreateAndAddFleaOffer(new CreateFleaOfferDetails
            {
                UserId = new MongoId(), // a made-up seller, as the game does for its own random offers
                Time = timeUtil.GetTimeStamp(),
                Items =
                [
                    new Item
                    {
                        Id = new MongoId(),
                        Template = new MongoId(itemId),
                        ParentId = "hideout",
                        SlotId = "hideout",
                        Upd = new Upd { StackObjectsCount = rounds }
                    }
                ],
                BarterScheme = [new BarterScheme { Template = Money.ROUBLES, Count = boss.Price }],
                LoyalLevel = 1,
                Quantity = rounds,
                Creator = OfferCreator.FakePlayer,
                SellInOnePiece = false
            });
            if (offer != null)
            {
                _ours.Add(offer.Id);
            }
        }

        if (missing > 0)
        {
            logger.Info($"Super Build: added {missing} BOSS {boss.Label} offer(s) to the flea market.");
        }
    }
}
