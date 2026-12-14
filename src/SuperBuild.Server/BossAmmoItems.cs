using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SuperBuild.Core;

namespace SuperBuild.Server;

/// <summary>
/// Creates a BOSS round for every caliber of ammo in the game. Each is a copy of the best round of its caliber
/// (most penetration), with double the damage, 50% more penetration and double the price. Calibers are found in the
/// game's own ammo data at start-up, so new calibers are picked up and the numbers stay correct if the ammo changes.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.Preload + 1)] // custom items must be added at Preload
public class BossAmmoItems(
    ISptLogger<BossAmmoItems> logger,
    TemplateTable templates,
    CustomItemService customItems) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        // Real rounds only: never one of our own, and only types that are fired from a gun.
        var rounds = templates.Items.Values
            .Where(i => i.Properties?.AmmoCaliber != null &&
                        i.Properties.Damage != null && i.Properties.PenetrationPower != null &&
                        BossAmmo.IsBossType(i.Properties.AmmoType) &&
                        !BossAmmo.IsBoss(i.Id.ToString()))
            .ToList();

        int created = 0;
        foreach (var byCaliber in rounds.GroupBy(i => i.Properties!.AmmoCaliber!).OrderBy(g => g.Key))
        {
            try
            {
                if (Create(byCaliber.Key, byCaliber.ToList()))
                {
                    created++;
                }
            }
            catch (Exception e)
            {
                // One bad caliber must not stop the others, or the server starting.
                logger.Error($"Super Build: could not create BOSS {BossAmmo.LabelFor(byCaliber.Key)}: {e}");
            }
        }
        logger.Info($"Super Build: {created} BOSS round(s) created.");
        return Task.CompletedTask;
    }

    private bool Create(string caliber, List<TemplateItem> rounds)
    {
        string label = BossAmmo.LabelFor(caliber);
        string bossId = BossAmmo.IdFor(caliber);

        var best = BossAmmo.Best(rounds.Select(r => new RoundStats(
            r.Id.ToString(), r.Properties!.Damage!.Value, r.Properties.PenetrationPower!.Value, FleaPrice(r))));
        if (best == null || best.Price <= 0)
        {
            logger.Warning($"Super Build: no priced {label} round found; BOSS {label} not created.");
            return false;
        }

        var boss = BossAmmo.Above(best, bossId);
        var source = rounds.First(r => r.Id.ToString() == best.Id);
        var handbook = templates.Handbook.Items.FirstOrDefault(h => h.Id.ToString() == best.Id);

        var result = customItems.CreateItemFromClone(new NewItemFromCloneDetails
        {
            NewItemName = "boss_" + BossAmmo.SlugFor(caliber),
            ItemTplToClone = source.Id,
            ParentId = source.Parent,
            NewId = bossId,
            FleaPriceRoubles = boss.Price,
            HandbookPriceRoubles = Math.Round((handbook?.Price ?? best.Price) * BossAmmo.PriceFactor),
            HandbookParentId = (handbook?.ParentId ?? source.Parent).ToString(),
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new()
                {
                    Name = $"BOSS {label}",
                    ShortName = "BOSS",
                    Description = $"A top-tier {label} round, made to beat every other round of its caliber: " +
                                  "double the damage and half as much penetration again."
                }
            },
            OverrideProperties = new TemplateItemProperties
            {
                Damage = boss.Damage,
                PenetrationPower = boss.Penetration,
                BackgroundColor = "violet"
            }
        });

        if (!result.Success)
        {
            logger.Error($"Super Build: BOSS {label} was not created: {string.Join("; ", result.Errors ?? new())}");
            return false;
        }

        BossRegistry.Created[bossId] = new BossRegistry.Entry(label, boss.Price);
        logger.Success($"Super Build: BOSS {label} added (damage {boss.Damage}, penetration {boss.Penetration}, " +
                       $"{boss.Price:N0} roubles; based on {source.Name}).");
        return true;
    }

    private double FleaPrice(TemplateItem item)
    {
        if (templates.Prices.TryGetValue(item.Id, out var price))
        {
            return price;
        }
        return templates.Handbook.Items.FirstOrDefault(h => h.Id == item.Id)?.Price ?? 0;
    }
}
