# SPT Super Build

A mod for SPT (single-player Escape From Tarkov). It builds the best weapon for the range you choose, buying and
fitting the parts for you. It also buys the right ammo from a weapon's right-click menu.

> **Early test version.** Purchases happen at once, with no confirmation. Try it on a cheap weapon first.

## What it does

**Build Best** picks the best parts for Close, Mid or Long range. It buys the ones you don't own, with roubles
from traders and the flea market, then fits them.

- **Close:** fast handling, a 1x red dot or holographic sight, and a big magazine.
- **Mid:** low recoil and a 1.5x to 8x scope.
- **Long:** low recoil, accuracy and bullet speed, and a 6x or stronger scope.
- Every build gets a red laser and a flashlight wherever one fits.
- Magazines hold at least 20 rounds where the weapon has one that big.
- Choose **Loud** (no suppressor) or **Silenced** (a suppressor wherever one fits).
- Parts you already own, on the weapon or loose in your stash, are used first.
- A build never costs more than the roubles in your stash.
- Everything is bought before the weapon is touched, so a failed purchase leaves it as it was.

**Buy Ammo** buys one of three rounds for your weapon:

- **BOSS:** the BOSS round (see below), if the weapon can fire one.
- **Best:** the normal round with the most armour penetration. It never picks BOSS.
- **Budget:** the cheapest normal round with at least half the penetration of the best one. It never picks BOSS.

It uses roubles, from traders and the flea market, and you choose how many rounds on a slider.

**BOSS ammo** is a new round that beats every other round of its caliber. For each caliber it copies the best
round in the game (the one with the most penetration), then gives it **double the damage**, **50% more
penetration** and **double the price**. It is sold on the flea market in large amounts, so you can buy a lot at once.
The numbers are worked out when the server starts, so they stay right if the game's ammo changes.
BOSS rounds are the same size and shape as the round they copy, in a violet slot. Their own purple icons are drawn
(see `assets\boss`) but are not shown in the game yet.
There is a BOSS round for every caliber of rifle, pistol and shotgun ammo in the game (BOSS 5.45x39, BOSS 7.62x39,
BOSS 9x19, BOSS 12/70 and so on). Grenades and flares do not get one.

**Save Build** remembers the parts on a weapon for Close, Mid or Long range. From then on, **Build Best** for that
range uses your parts on every copy of that weapon. If you can't get one of them, it picks a replacement and tells
you. Saving again replaces the old build.

## How to use it

| To | Do this |
|---|---|
| Build the best weapon | Right-click a weapon in your stash, choose **Modding**, click **Build Best**. Hover **Close**, **Mid** or **Long Range**, then pick **Loud** or **Silenced** |
| Save your own build | Fit the parts you want, click **Save Build**, then pick **Close**, **Mid** or **Long Range** |
| Go back to automatic builds | Click **Save Build**, hover a range marked **(saved)** and click **Forget Saved Build** |
| Buy ammo | Right-click a weapon and pick **Buy Ammo: BOSS**, **Buy Ammo: Best** or **Buy Ammo: Budget** (just below Inspect). Choose how many rounds on the slider |

Clicking a range without picking Loud or Silenced fits a suppressor only if it gives better stats. A message at the
end says what was bought. It also says if no optic, laser, flashlight or suppressor could be fitted.

## How to install

You need SPT 4.1.x installed and started at least once. The mod has been tested on SPT 4.1.6.

1. Close the game.
2. Download `SuperBuild-1.1.0.zip` from the [latest release](https://github.com/Ninja-Development/SPT-Super-Build/releases/latest) and extract it into your SPT folder (the one containing `BepInEx`). You should end up with:
   ```
   <SPT folder>\BepInEx\plugins\SuperBuild\SuperBuild.dll
   <SPT folder>\BepInEx\plugins\SuperBuild\SuperBuild.Core.dll
   <SPT folder>\SPT_Runtime\user\mods\NinjaDevelopment-SuperBuild\SuperBuild.Server.dll
   ```
3. Start the server, then the game. `<SPT folder>\BepInEx\LogOutput.log` should contain `SuperBuild loaded`, and
   the server window should say how many BOSS rounds were created.

To uninstall, delete the `BepInEx\plugins\SuperBuild` folder and the `SPT_Runtime\user\mods\NinjaDevelopment-SuperBuild` folder.

If something goes wrong, look for lines mentioning SuperBuild in `BepInEx\LogOutput.log`.

## Building from source

Needs the .NET 10 SDK and an SPT install (the server part, which holds the BOSS ammo, only needs the SDK). From PowerShell, with the game closed:

```
.\package.ps1 -SptPath "C:\path\to\SPT"
```

This builds the mod, creates `dist\SuperBuild-1.1.0.zip` and installs it into that SPT folder.

The project has four parts:

| Folder | What it is |
|---|---|
| `src\SuperBuild.Core` | The logic (build optimizer, ammo planner, BOSS rules). No game code, so it can be tested anywhere |
| `src\SuperBuild.Plugin` | The game plugin: the buttons, menus and purchases |
| `src\SuperBuild.Server` | The SPT server part: creates the BOSS rounds and stocks the flea market |
| `tests` | Tests for Core. Run them with `dotnet test tests\SuperBuild.Core.Tests` |

`assets\render-boss-icons.py` draws the BOSS icons (needs Python with Pillow and numpy).
