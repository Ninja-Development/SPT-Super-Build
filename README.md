# SPT Super Craft

A weapon-building mod for SPT (single-player Escape From Tarkov): pick a range and get the best parts, save your
own builds, and buy ammo from a right-click menu.

> **Status: not playable yet.** The mod can be packaged and installed, but this version **adds no buttons to the
> game**. The logic that chooses parts and ammo works and is tested outside the game. Connecting it to the game
> is still to be done, and nothing here has been run inside SPT.

## Contents

- [What works today](#what-works-today)
- [Features](#features)
- [Install](#install)
- [Using it in game (planned)](#using-it-in-game-planned)
- [Trying it today](#trying-it-today)
- [Known limits](#known-limits)
- [For developers](#for-developers)

## What works today

| Piece | State |
|---|---|
| Choosing weapon parts for close, mid and long range | Working, with unit tests |
| Saved builds | Working, with unit tests |
| Choosing ammo and working out its cost | Working, with unit tests |
| Packaging and install | Builds a zip. Loading in the game is untested |
| "Build Best", "Save Build" and "Buy Ammo" in game | Not started |
| Reading your stash, the traders and the flea market | Not started |
| Buying, attaching parts and delivering ammo | Not started |

## Features

The rules below are what the logic does now. In game they will apply once the buttons exist.

### Build Best

Choose **Close Range**, **Mid Range** or **Long Range**, and the best parts for the weapon are chosen.

| | Close | Mid | Long |
|---|---|---|---|
| Aim | Fast handling, then recoil | Recoil, then handling | Recoil, bullet speed and accuracy |
| Optic | 1x red dot or holographic | Reaches 1.5x to 8x, starting at 4.5x or lower; variable from 1x preferred | Reaches 6x or more; higher preferred, up to 25x |
| Recoil weight (per 1% removed) | 0.7 | 1.0 | 1.0 |
| Ergonomics weight (per point, counted up to 100) | 1.0 | 0.5 | 0.2 |
| Bullet speed and accuracy weight (per 1%) | 0 | 0.25 | 1.0 |
| Barrel spread weight (per 0.001 less) | 0 | 0.25 | 1.0 |

How it decides:

- Parts can come from spare parts in your stash (used first), the traders or the flea market. Only offers you can
  actually use count.
- Parts fitted onto other parts, and parts that clash with each other, are taken into account.
- Required slots are always filled, and so is the magazine (30 rounds or more where possible).
- One optic that suits the range is fitted, with any mount it needs. If none can be fitted, you are told.
- Thermal and night vision sights are only used if you saved one.
- Other slots are filled only when a part improves the result.
- Price only decides between parts with equal stats. A build never costs more than the money you have.
- Buying is instant, with no confirmation step.

### Save Build

For when you want a particular scope, flashlight or other part.

- A saved build has an ID, a name, a weapon type, a range and the part in each slot. It applies to every weapon of
  that type.
- Each weapon and range can have several saved builds. One is active: the most recently saved, unless you choose
  another.
- Build Best follows the active saved build for that weapon and range, even where other parts have better stats.
  A saved optic is kept even if its zoom does not suit the range.
- A slot that was empty when you saved stays empty, unless the game requires a part there.
- If a saved part cannot be obtained or afforded, the best alternative for the range is used and you are told.
- With no active saved build, you get the default best build.
- Saving under an existing name, for the same weapon and range, replaces that build.

### Buy Ammo

| Choice | What you get |
|---|---|
| **Best** | The highest armour penetration you can get. Ties go to the round that damages armour faster |
| **Balanced** | The cheapest round with at least half the penetration of Best |

- Buys enough for the loaded magazine plus two spares (90 rounds with a 30-round magazine).
- Only rounds that fit both the weapon and its magazine are considered, never airsoft or training rounds.
- Matching rounds already in your stash are used first.
- A round that can supply the full amount, within your money, beats one that cannot. Round types are not mixed.
  If nothing can supply it all, you get as many as possible and are told how many are missing.
- Subsonic rounds (below 343 m/s) are skipped unless nothing else is available. Calibres that are entirely
  subsonic, such as .45 ACP and 9x39, work as normal. If no faster round can supply the full amount but a
  subsonic one can, the subsonic one is bought.

## Install

Installing is copying files: there is no installer and no program to run. This version only confirms that the game
loads the mod. It does not change anything you can see.

You need a bought copy of Escape From Tarkov, and SPT 4.1.x installed and started at least once.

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
SuperCraft loaded with 0 saved build(s). In-game buttons are not available in this version.
```

If there is an error mentioning SuperCraft instead, keep the log file: it is needed to fix the problem.

### Uninstall

Delete `<SPT folder>\BepInEx\plugins\SuperCraft`. Saved builds live separately in
`<SPT folder>\BepInEx\config\SuperCraft`; delete that too if you no longer want them.

## Using it in game (planned)

**None of this exists yet.** It describes the intended design.

| To do this | You will |
|---|---|
| Get the best build | Open the weapon modding screen, click **Build Best**, then pick a range. Parts are bought and attached |
| Keep your own build | Fit the parts you want, click **Save Build**, give it a name and pick a range |
| Use your saved build | Click **Build Best** and pick the range you saved it for |
| Buy ammo | Right-click a weapon in your inventory, choose **Buy Ammo**, then **Best** or **Balanced** |

A way to switch between, turn off and delete saved builds will also be needed.

## Trying it today

A command-line tool runs the same logic on SPT's item data.

1. Get `items.json` and `handbook.json` from
   [SPT's server repository](https://github.com/SP-Tushonka/server-csharp), under
   `Libraries/SPTushonka.Server.Assets/SPT_Data/database/templates/`. `items.json` is stored with Git LFS on SPT's
   own server, so clone with Git LFS to get it. Do not add either file to this project's repository.
2. Run:

```powershell
dotnet run -c Release --project tools/SuperCraft.Cli -- <items.json> <handbook.json> weapon_colt_m4a1_556x45 --range long
```

| Option | Meaning |
|---|---|
| `--range close`, `mid` or `long` | The range to build for. Default: `mid` |
| `--save "name"` | Save the result. Later runs for that weapon and range follow it |

It prints the optic, each part and its slot, the resulting stats and cost, and both ammo choices. Weapons are
named as in the item data; type part of a name, such as `glock`, to list matches. Saved builds go to
`saved-builds.json` in the current folder, where you can edit a part ID to try something different.

The tool uses handbook prices and treats every item as for sale. It ignores trader levels, the flea unlock level
and flea bans, so real results will differ.

## Known limits

- Some weapons with very many parts, such as the M4A1, hit the search limit after a few seconds. The result is a
  strong build that is not proven to be the best.
- Stats are the weapon's base value plus each part's modifier. They have not been compared with the in-game numbers.
- The range weightings are a first estimate.
- The picker may add mounts only for a small ergonomics gain.
- Ammo is bought separately. It does not influence which parts are chosen, and range does not influence the ammo.
- Tracer rounds are not treated differently.

## For developers

### Layout

| Path | Contents |
|---|---|
| `src/SuperCraft.Core` | All the logic, with no game references |
| `src/SuperCraft.Plugin` | The BepInEx plugin the game loads |
| `tools/SuperCraft.Cli` | Command-line tool for trying the logic on item data |
| `tests/SuperCraft.Core.Tests` | Unit tests |
| `knowledge` | SPT modding notes (written for an earlier compass idea; the general facts apply) |
| `package.ps1` | Builds the install zip |
| `dist` | Where the zip is created |

Main entry points: `BuildOptimizer.Optimize` with `RangeProfile.Options` (weapon builds), `SavedBuildStore`
(saved builds) and `AmmoPlanner.Plan` (ammo). Range weightings are in `RangeProfile.cs`.

### Make the install zip

Only needed to produce a new version; players just extract the zip. Requires the
[.NET SDK](https://dotnet.microsoft.com/en-us/download) (8 or newer) and an internet connection for the first build.

```powershell
.\package.ps1
```

This creates `dist\SuperCraft-0.1.0.zip`. Add `-SptPath "C:\Games\SPT"` to also copy the files straight into an SPT
folder while developing. If PowerShell refuses to run the script, use
`powershell -ExecutionPolicy Bypass -File .\package.ps1`.

### Test

```powershell
dotnet test tests/SuperCraft.Core.Tests
```

### Still to do (needs SPT)

1. Add **Build Best** (with the range dropdown) and **Save Build** to the weapon modding screen, plus a way to
   manage saved builds. Save Build records the parts on the weapon with `SavedBuildStore.Save`.
2. Turn the game's items, stash and offers into `Part`, `Ammo` and `Offer` objects. Parts already on the weapon
   must be offered as free, so they are not bought again.
3. Add **Buy Ammo** to the weapon's right-click menu, showing each choice's round, amount and price, and deliver to
   the stash.
4. Check money and stash space, buy the parts, attach them in `BuildResult.Steps` order and move replaced parts to
   the stash.
5. Run the optimizer off the main thread so the game does not freeze.
6. Confirm that the game provides `Newtonsoft.Json`, which the mod relies on and does not ship.

### Before publishing

Choose an author name (the plugin ID `com.supercraft.weaponbuilder` is a placeholder), add a licence file, and
follow [knowledge/08-publishing.md](knowledge/08-publishing.md).
