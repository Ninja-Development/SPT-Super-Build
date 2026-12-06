# SPT Super Craft

A weapon-building mod for SPT (single-player Escape From Tarkov): pick a range and get the best parts, bought and
fitted for you, and buy the right ammo from a weapon's right-click menu.

> **Status: early test version.** **Build Best** chooses parts, buys the missing ones for roubles from traders and
> the flea market, and fits them; it has worked in a real game session. **Buy Ammo** buys a Best or Budget round
> in the amount you choose; its menu entries work in game, the purchase itself has had little testing. The red
> laser and flashlight rule is new and not yet tried in game. **Save Build** is still a placeholder that only
> shows a message. Test on a cheap weapon first: buying is instant, with no confirmation.

## Contents

- [What works today](#what-works-today)
- [Features](#features)
- [Install](#install)
- [Using it in game](#using-it-in-game)
- [Trying it without the game](#trying-it-without-the-game)
- [Known limits](#known-limits)
- [For developers](#for-developers)

## What works today

| Piece | State |
|---|---|
| Install and loading | Works with SPT 4.1.6 |
| Build Best in game | Works: bought and fitted an SR-25 Mid build from traders and the flea market |
| Red laser and flashlight on every Build Best | New. Checked on the server's item data, not yet in game |
| Buy Ammo in game | Menu entries work; buying has had little testing |
| Save Build in game | Button only; clicking shows a message |
| Choosing parts, saved builds, choosing ammo | Working, with unit tests |

## Features

### Build Best

On the weapon modding screen, click **Build Best** and choose **Close Range**, **Mid Range** or **Long Range**.
The best parts for that range are chosen, missing ones are bought, and everything is fitted.

| | Close | Mid | Long |
|---|---|---|---|
| Aim | Fast handling, then recoil | Recoil, then handling | Recoil, bullet speed and accuracy |
| Optic | 1x red dot or holographic | Reaches 1.5x to 8x, starting at 4.5x or lower; variable from 1x preferred | Reaches 6x or more; higher preferred, up to 25x |
| Recoil weight (per 1% removed) | 0.7 | 1.0 | 1.0 |
| Ergonomics weight (per point, counted up to 100) | 1.0 | 0.5 | 0.2 |
| Bullet speed and accuracy weight (per 1%) | 0 | 0.25 | 1.0 |
| Barrel spread weight (per 0.001 less) | 0 | 0.25 | 1.0 |

How it chooses:

- Parts fitted onto other parts, and parts that clash with each other, are taken into account.
- Required slots are always filled, and so is the magazine (30 rounds or more where possible).
- One optic that suits the range is fitted, with any mount it needs.
- A **red laser** and a **flashlight** are fitted wherever they can be, even if that costs some stats (for example
  a handguard with rails instead of a slightly better one without). One combo device, such as the SureFire X400
  Ultra, covers both.
- Thermal and night vision sights are only used if you saved one.
- Other slots are filled only when a part improves the result.
- Price only decides between parts with equal stats. A build never costs more than the roubles in your stash.
- If no suitable optic, red laser or flashlight can be fitted, the summary at the end says so.

Where parts come from:

- Parts already on the weapon and loose spare parts in your stash are used first, for free. Parts on your other
  weapons are never taken.
- Missing parts are bought from traders you have unlocked, at your loyalty level, or from the flea market once
  you have unlocked it, whichever is cheapest.
- Only offers priced in roubles are used. Dollar, euro and barter offers are skipped, as are offers that come with
  other parts attached and flea offers that must be bought as a whole lot.
- For each part, only the cheapest flea offer is considered.

What happens to your weapon:

- Everything is bought before the weapon is touched. If a purchase fails, the weapon stays as it was and anything
  already bought is in your stash.
- Parts that are not in the new build go to your stash.
- A notification at the end says how many parts were bought and for how much.

Which devices count as a red laser or a flashlight is a fixed list in `src/SuperCraft.Core/TacticalDevices.cs`.
The game's data does not record whether a device has a visible laser, or its colour, so the list follows the
in-game descriptions where they name the colour:

| Red laser | Flashlight |
|---|---|
| Steiner DBAL-PL (red and green) | SureFire X400 Ultra, Zenit Klesch-2P, Glock GTL 21, Steiner DBAL-PL |
| SureFire X400 Ultra, Zenit Klesch-2P, Glock GTL 21 | Olight Baldr Pro (black and tan), SureFire XC1, Steiner LAS/TAC 2 |
| L3Harris LA-5B/PEQ and AN/PEQ-15, Zenit Perst-3 | Zenit Klesch-2U, Insight WMX200, Zenit 2D |
| Wilcox RAPTAR ES, DLP Tactical TT laser sight | Ultrafire WF-501B, Armytek Predator Pro |

The descriptions confirm the colour only for the DBAL-PL; the other red lasers are listed as red from how they
appear in game. Not counted as red: Holosun LS321 (green), Olight Baldr Pro and B.E. Meyers MAWL-C1+ (green),
NcSTAR TBL (blue), Insight AN/PEQ-2 and Zenit Klesch-2IKS (infrared only).

### Buy Ammo

A weapon's right-click menu has **Buy Ammo: Best** and **Buy Ammo: Budget**, right under Inspect.

| Choice | What you get |
|---|---|
| **Best** | The highest armour penetration you can get. Ties go to the round that damages armour faster |
| **Budget** | The cheapest round with at least half the penetration of Best (called Balanced in the code) |

- Picking one opens a slider for how many rounds to **buy**. Its title shows the round, its penetration and the
  cheapest price per round. It starts at the loaded magazine plus two spares (90 rounds with a 30-round magazine)
  and goes up to the most you can get and afford, at most 1,000.
- Offers start loading as soon as you right-click a weapon, so the slider usually opens at once. If they are still
  loading, a "Loading ammo offers..." notification appears. Loaded offers are reused for a minute for the same
  weapon.
- Only rounds that fit both the chamber and the fitted magazine are considered, never airsoft or training rounds.
  With no magazine fitted, the chamber alone decides.
- Rounds are bought for roubles only, from traders and the flea market, cheapest first, and go to your stash.
  Ammo already in your stash is not counted.
- The round is chosen for the starting amount. A round that can supply all of it, within your money, beats one
  that cannot. Round types are not mixed.
- Subsonic rounds (below 343 m/s) are skipped unless nothing else is available. Calibres that are entirely
  subsonic, such as .45 ACP and 9x39, work as normal.
- A notification at the end says how many rounds were bought, for how much, and how many could not be bought.

### Save Build (planned)

The button is on the modding screen but only shows a message. The logic behind it works and is tested:

- A saved build has an ID, a name, a weapon type, a range and the part in each slot. It applies to every weapon of
  that type.
- Each weapon and range can have several saved builds. One is active: the most recently saved, unless you choose
  another.
- Build Best follows the active saved build for that weapon and range, even where other parts have better stats.
  A saved optic is kept even if its zoom does not suit the range.
- A slot that was empty when you saved stays empty, unless the game requires a part there. This also applies to the
  red laser and flashlight.
- If a saved part cannot be obtained or afforded, the best alternative for the range is used and you are told.
- Saving under an existing name, for the same weapon and range, replaces that build.

## Install

Installing is copying files: there is no installer and no program to run.

You need a bought copy of Escape From Tarkov, and SPT 4.1.x installed and started at least once. The mod has been
used with SPT 4.1.6.

1. Get `SuperCraft-0.1.0.zip`.
2. Close the game.
3. Extract the zip into your SPT folder, the one that contains `BepInEx`. You should end up with:

```
<SPT folder>\BepInEx\plugins\SuperCraft\SuperCraft.dll
<SPT folder>\BepInEx\plugins\SuperCraft\SuperCraft.Core.dll
```

### Check that it loaded

Start SPT and the game, then look in `<SPT folder>\BepInEx\LogOutput.log` for:

```
SuperCraft loaded with 0 saved build(s).
```

If there is an error mentioning SuperCraft instead, keep the log file: it is needed to fix the problem.

### Uninstall

Delete `<SPT folder>\BepInEx\plugins\SuperCraft`. Saved builds live separately in
`<SPT folder>\BepInEx\config\SuperCraft`; delete that too if you no longer want them.

## Using it in game

| To do this | You will |
|---|---|
| Get the best build | Right-click a weapon in your stash or equipment, choose **Modding**, click **Build Best** (left of Back), then pick **Close**, **Mid** or **Long Range** |
| Buy ammo | Right-click a weapon in your stash or inventory, choose **Buy Ammo: Best** or **Buy Ammo: Budget**, set the amount and accept |
| Keep your own build (planned) | Fit the parts you want, click **Save Build**, give it a name and pick a range |
| Use your saved build (planned) | Click **Build Best** and pick the range you saved it for |

Build Best does not work on the weapon presets screen, which edits a copy rather than a weapon you own. It shows
a message saying so.

### When something goes wrong

Everything the mod does is written to `<SPT folder>\BepInEx\LogOutput.log`, on lines marked `SuperCraft`:

- How many usable rouble offers each trader and the flea market gave.
- The full chosen build, with the seller and price of each part.
- Each purchase, and why any purchase or fitting step failed.

## Trying it without the game

A command-line tool runs the same part and ammo logic on SPT's item data.

1. Find `items.json` and `handbook.json` in your SPT install, under
   `<SPT folder>\SPT_Runtime\SPT_Data\database\templates\`. Do not add either file to this project's repository.
2. Run (requires the .NET 9 SDK):

```powershell
dotnet run -c Release --project tools/SuperCraft.Cli -- <items.json> <handbook.json> weapon_colt_m4a1_556x45 --range long
```

| Option | Meaning |
|---|---|
| `--range close`, `mid` or `long` | The range to build for. Default: `mid` |
| `--save "name"` | Save the result. Later runs for that weapon and range follow it |

It prints the optic, the red laser and flashlight, each part and its slot, the resulting stats and cost, and both
ammo choices. Weapons are named as in the item data; type part of a name, such as `glock`, to list matches. Saved
builds go to `saved-builds.json` in the current folder, where you can edit a part ID to try something different.

The tool uses handbook prices and treats every item as for sale. It ignores trader levels, the flea unlock level
and flea bans, so in-game results differ.

## Known limits

- Weapons with very many parts, such as the M4A1 and AKM, hit the search limit after a few seconds. The result is
  a strong build that is not proven to be the best. On the M4A1 this can mean a laser and a separate flashlight
  instead of one combo device, when ergonomics is already at 100 and the extra part costs nothing.
- Fitting a red laser and flashlight costs some stats on weapons whose best parts have no rail for them. For
  example, the AKM Long build gives up about 5 ergonomics for a railed handguard.
- The laser colours of most devices are not confirmed by the game's data (see the table above).
- If fitting fails partway (for example a full stash), the weapon is left part-built, with the removed and bought
  parts in your stash. There is no undo.
- Stats are the weapon's base value plus each part's modifier. They have not been compared with the in-game numbers.
- The range weightings are a first estimate. The picker may add mounts only for a small ergonomics gain.
- Ammo is bought separately. It does not influence which parts are chosen, and range does not influence the ammo.
- Tracer rounds are not treated differently.

## For developers

### Layout

| Path | Contents |
|---|---|
| `src/SuperCraft.Core` | All the choosing logic, with no game references |
| `src/SuperCraft.Plugin` | The BepInEx plugin the game loads (see below) |
| `tools/SuperCraft.Cli` | Command-line tool for trying the logic on item data |
| `tests/SuperCraft.Core.Tests` | Unit tests for `SuperCraft.Core` |
| `knowledge` | SPT modding notes (written for an earlier compass idea; the general facts apply) |
| `package.ps1` | Builds the install zip and optionally installs it |
| `dist` | Where the zip is created |

Core entry points: `BuildOptimizer.Optimize` with `RangeProfile.Options` (weapon builds; range weightings and the
laser and flashlight rule are set there), `TacticalDevices` (which devices count), `SavedBuildStore` (saved builds)
and `AmmoPlanner.Plan` (ammo).

### The plugin

| File | Role |
|---|---|
| `Plugin.cs` | Loads saved builds and enables each patch on its own, so one that breaks does not stop the others |
| `Patches/ScreenPatches.cs` | Hooks `WeaponModdingScreen.Show` and `EditBuildScreen.Show` to add the buttons |
| `Patches/ItemContextMenuPatch.cs` | Adds the Buy Ammo entries to the right-click menu, moves them under Inspect, and starts loading ammo offers on right-click |
| `UI/ModdingButtons.cs` | Copies the screen's Back button to make Build Best and Save Build |
| `UI/PopupMenu.cs`, `UI/Actions.cs` | The range choice menu and what each button does |
| `Game/Catalog.cs` | Turns the game's item templates into the optimizer's parts |
| `Game/Offers.cs` | Rouble offers from traders (`Trader.CurrentAssortment`) and the flea market (one "build" search), and how to buy each |
| `Game/Money.cs` | Roubles in the stash, and picking stacks to pay with |
| `Game/BuildRunner.cs` | Build Best: gather offers, optimize off the main thread, buy, strip, fit |
| `Game/AmmoBuyer.cs` | Buy Ammo: compatible rounds, offers, slider, purchase |

Notes from building it against SPT 4.1.6:

- The right-click menu patch hooks `ItemUiContext.GetItemContextInteractions`, not the menu's constructor. The
  constructor only calls its base, so the game's runtime inlines it and a patch on it never runs.
- Extra right-click entries go in the menu's "dynamic" entries, because the normal ones come from a fixed enum.
- Menus opened from a click are shown a frame later: the game closes its menus on any mouse release.
- The flea "build" search returns the cheapest offer per item after filtering out barter, foreign-currency, locked
  and whole-lot offers, as checked in the SPT server code.

### Make the install zip

Requires the [.NET SDK](https://dotnet.microsoft.com/en-us/download) (8 or newer) and an SPT 4.1.x install: the
plugin compiles against the game's own DLLs, which cannot be downloaded. The build looks in `E:\SPT` unless you pass
`-SptPath`.

```powershell
.\package.ps1                       # builds dist\SuperCraft-0.1.0.zip
.\package.ps1 -SptPath "E:\SPT"     # also copies the mod into that SPT folder
```

Close the game first when installing: it locks the DLLs while running. If PowerShell refuses to run the script,
use `powershell -ExecutionPolicy Bypass -File .\package.ps1`.

### Test

The test project and the command-line tool target .NET 9, so they need the .NET 9 SDK:

```powershell
dotnet test tests/SuperCraft.Core.Tests
```

### Still to do

1. Connect **Save Build** to `SavedBuildStore.Save`, plus a way to switch between, turn off and delete saved builds.
2. Consider offers sold as assemblies or for dollars, euros or barter, which are skipped for now
   (`Game/Offers.cs`).
3. Confirm the laser colours in game and correct `TacticalDevices.cs` where needed.
4. An undo for Build Best when fitting fails partway.

### Before publishing

Choose an author name (the plugin ID `com.supercraft.weaponbuilder` is a placeholder), add a licence file, and
follow [knowledge/08-publishing.md](knowledge/08-publishing.md).
