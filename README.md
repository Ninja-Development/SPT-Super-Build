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

**Buy Ammo** buys either the round with the best armour penetration (**Best**) or the cheapest round with at least
half that penetration (**Budget**). It uses roubles, from traders and the flea market, and you choose how many
rounds.

**Save Build** remembers the parts on a weapon for Close, Mid or Long range. From then on, **Build Best** for that
range uses your parts on every copy of that weapon. If you can't get one of them, it picks a replacement and tells
you. Saving again replaces the old build.

## How to use it

| To | Do this |
|---|---|
| Build the best weapon | Right-click a weapon in your stash, choose **Modding**, click **Build Best**. Hover **Close**, **Mid** or **Long Range**, then pick **Loud** or **Silenced** |
| Save your own build | Fit the parts you want, click **Save Build**, then pick **Close**, **Mid** or **Long Range** |
| Go back to automatic builds | Click **Save Build**, hover a range marked **(saved)** and click **Forget Saved Build** |
| Buy ammo | Right-click a weapon and pick **Buy Ammo: Best** or **Buy Ammo: Budget** (just below Inspect). Choose how many rounds on the slider |

Clicking a range without picking Loud or Silenced fits a suppressor only if it gives better stats. A message at the
end says what was bought. It also says if no optic, laser, flashlight or suppressor could be fitted.

## How to install

You need SPT 4.1.x installed and started at least once. The mod has been tested on SPT 4.1.6.

1. Close the game.
2. Download `SuperBuild-1.1.0.zip` from the [latest release](https://github.com/Ninja-Development/SPT-Super-Build/releases/latest) and extract it into your SPT folder (the one containing `BepInEx`). You should end up with:
   ```
   <SPT folder>\BepInEx\plugins\SuperBuild\SuperBuild.dll
   <SPT folder>\BepInEx\plugins\SuperBuild\SuperBuild.Core.dll
   ```
3. Start the game. `<SPT folder>\BepInEx\LogOutput.log` should contain `SuperBuild loaded`.

To uninstall, delete the `BepInEx\plugins\SuperBuild` folder.

If something goes wrong, look for lines mentioning SuperBuild in `BepInEx\LogOutput.log`.

## Building from source

Needs the .NET SDK and an SPT install. From PowerShell, with the game closed:

```
.\package.ps1 -SptPath "C:\path\to\SPT"
```

This builds the mod, creates `dist\SuperBuild-1.1.0.zip` and installs it into that SPT folder.
