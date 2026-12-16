# Super Build

**One click to the best weapon build for the way you fight.** Super Build picks the best parts for your weapon
for close, mid or long range. It buys any you don't own with roubles from traders and the flea market, then fits
them. It also adds one-click ammo buying to every weapon's right-click menu, and BOSS ammo: a new top round for
every caliber.

---

## Build Best

Open a weapon in the **Modding** screen and click **Build Best**. A menu opens with **Close Range**,
**Mid Range** and **Long Range**. Hover a range to choose **Loud** or **Silenced**, and Super Build does the rest:

1. It works out the best combination of parts for that range from everything you can buy.
2. It buys the parts you don't already have.
3. It takes off the parts that aren't part of the new build and puts them in your stash.
4. It fits the new parts.
5. A message tells you what was bought and what it cost.

### What each range aims for

| | Close | Mid | Long |
|---|---|---|---|
| **Priorities** | Fast handling, then recoil | Recoil, then handling | Recoil, bullet speed and accuracy |
| **Optic** | 1x red dot or holographic | 1.5x to 8x, ideally a variable scope that starts near 1x | 6x or stronger |
| **Magazine** | Big: 30 rounds or more, drums preferred | 30 rounds or more | 20 rounds or more, best handling |

### Loud or Silenced

- **Loud:** no suppressor. The only exception is a weapon that has to have one in a slot where nothing else fits.
- **Silenced:** a suppressor is fitted wherever one fits and can be bought, even though suppressors usually cost
  handling.
- **Clicking the range itself:** a suppressor is fitted only if it gives better stats.

### Always included where possible

- **A red laser and a flashlight.** One combo device, such as the SureFire X400 Ultra, covers both. Super Build
  will accept a small loss in stats to fit them. For example, it will pick a railed handguard over a slightly
  better one without rails.
- **A magazine.** It is never under 20 rounds if the weapon has one that big. Weapons without one (most pistols)
  get the best available.
- **An optic that suits the range,** along with any mount it needs.

### Smart about parts and money

- **Parts you own are used first.** That means parts already on the weapon and spare parts loose in your stash.
  You only pay for what's missing.
- **It never overspends.** A build never costs more than the roubles in your stash.
- **Cheapest seller wins.** When the same part is sold in several places, the cheapest offer you can buy is used.
- **Nothing is touched until everything is bought.** If a purchase fails, the weapon stays exactly as it was and
  any parts already bought are in your stash.
- **Removed parts are kept.** Everything taken off the weapon goes into your stash, with any attachments still on
  it.

### Where parts come from

- **Traders:** only items your current loyalty level unlocks, priced in roubles. Barters and items priced in
  dollars or euros (such as most of Peacekeeper's) are skipped.
- **Flea market:** rouble offers only. Barter and dollar or euro offers are skipped.

---

## BOSS ammo

A new round that beats everything else in its caliber. For each caliber, Super Build copies the best round in the
game (the one with the most penetration) and gives the copy:

| Stat | BOSS |
|---|---|
| Damage | 2 times the best round |
| Penetration | 1.5 times the best round |
| Price | 2 times the best round |

There is a BOSS round for every rifle, pistol, shotgun and launcher caliber (BOSS 5.45x39, BOSS 7.62x39,
BOSS 9x19, BOSS 12/70, BOSS .50 BMG and so on). Grenade fragments, flares and the toy gun's round don't get one.

- **It fits wherever the normal rounds fit:** every magazine, chamber and drum that takes the caliber.
- **It has its own purple icon** in a violet slot, so it's easy to spot in your stash.
- **It's always on the flea market,** in roubles, about 7,000 rounds per caliber, topped up every minute.
- **The numbers are worked out when the server starts,** so they stay right if the game's ammo changes.

## Buy Ammo

Right-click any weapon in your stash or equipment. Just below **Inspect** you'll find:

| Option | What you get |
|---|---|
| **Buy Ammo: BOSS** | The BOSS round for your weapon, if it can fire one. Says so if it can't |
| **Buy Ammo: Best** | The round with the highest armour penetration you can buy, not counting BOSS. Ties go to the round that damages armour faster |
| **Buy Ammo: Budget** | The cheapest round (not BOSS) with at least half the penetration of the best one |

Pick one and a slider opens for how many rounds to buy. The slider:

- shows the round, its penetration and the price per round
- starts at a full magazine plus two spares (90 rounds with a 30-round magazine)
- goes up to the most you can buy and afford, at most 1,000

Good to know:

- **Only rounds that fit** both the chamber and the magazine fitted on the weapon are offered. Airsoft and training
  rounds are never picked.
- **It's quick.** Offers start loading the moment you right-click, so the slider usually opens straight away.
- **Rouble purchases only,** from traders (at your loyalty level) and the flea market.

---

## Requirements

- SPT 4.1.6
- No other mods required
- The mod has a game part and a server part. Both are in the zip and both are needed.

## Installation

1. Close the game.
2. Extract the zip into your SPT folder (the one containing `BepInEx`). You should end up with:
   ```
   BepInEx\plugins\SuperBuild\SuperBuild.dll
   BepInEx\plugins\SuperBuild\SuperBuild.Core.dll
   BepInEx\plugins\SuperBuild\icons\   (the BOSS ammo icons)
   SPT_Runtime\user\mods\NinjaDevelopment-SuperBuild\SuperBuild.Server.dll
   ```
3. Start the server, then the game. The server window says how many BOSS rounds were created. Build Best is on
   the weapon Modding screen, and Buy Ammo is on a weapon's right-click menu.

To uninstall, delete the `BepInEx\plugins\SuperBuild` and `SPT_Runtime\user\mods\NinjaDevelopment-SuperBuild`
folders. Sell or drop your BOSS rounds first: an item that no longer exists can damage your profile.

**Updating from SuperCraft** (this mod's old name): delete `BepInEx\plugins\SuperCraft` first, or both versions
will load.

---

## Please note

- **Purchases are instant,** with no confirmation step. Try it on a cheap weapon first to get a feel for it.
- **You need stash space.** Parts taken off the weapon go into your stash. If there's no room, the build stops and
  the bought parts stay in your stash.
- **Build Best only works on weapons you own,** opened with right-click → **Modding**. It does not work on the
  weapon presets screen.
- **Big weapons with lots of parts** (M4A1, AKM and similar) have more combinations than can all be checked, so
  the build is the best found in the time allowed. It is very good, but not guaranteed to be the very best.
- **Laser colours:** the game's data doesn't record a laser's colour, so the list of red lasers is hand-made.
  Steiner DBAL-PL, SureFire X400 Ultra, Zenit Klesch-2P, Glock GTL 21, L3Harris LA-5B/PEQ and AN/PEQ-15,
  Zenit Perst-3, Wilcox RAPTAR ES and the DLP Tactical TT count as red.
- **Save Build** remembers the parts on a weapon for Close, Mid or Long range, and **Build Best** then uses them.
  To go back to automatic builds, click **Save Build**, hover the saved range and click **Forget Saved Build**.

## Troubleshooting

If something doesn't work, open `BepInEx\LogOutput.log` in your SPT folder and look for lines mentioning
**SuperBuild**. Please include them when reporting a problem.
