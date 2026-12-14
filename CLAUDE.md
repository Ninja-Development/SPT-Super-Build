# CLAUDE.md: SPT client mod (BepInEx 5, C#)

Guidelines and known pitfalls for building a mod for SPT (single-player Escape From Tarkov). Copy this file into
a new mod's folder as `CLAUDE.md`. Fill in the Project section first, then follow the rest.

## Project

- **Mod name:** _(fill in)_
- **Plugin GUID:** _(fill in, format `com.username.modname`, lowercase, final from day one)_
- **What it does:** _(one or two sentences)_
- **Target:** SPT 4.1.x (tested on 4.1.6), Unity 2022.3 Mono, BepInEx 5, `netstandard2.1`
- **Repository:** _(public GitHub URL)_

## Working with the owner

- Write player-facing text (README, descriptions, in-game messages) in plain, short sentences.
- Be honest about what was tested. Code that has not run in the game is "compiled" or "untested", never "works".
- Ask before anything outward-facing: pushing to `main`, publishing a release, uploading files, posting text.
- Never put personal details (name, email, local paths) into files that will be published.

## The one big constraint: the game cannot be downloaded

The plugin compiles against the game's own DLLs (`Assembly-CSharp.dll` and others). They are not on NuGet and must
never be committed or shipped. Consequences:

- The plugin project only builds on a machine that has an SPT install, or a folder with copies of the needed DLLs
  (same layout as SPT: `EscapeFromTarkov_Data\Managed\...`, `BepInEx\core\...`, `BepInEx\plugins\spt\spt-reflection.dll`).
- **Check early whether this computer has SPT.** If not, you can write and unit-test pure logic, but you cannot
  produce a releasable build or try anything in game. Say so plainly instead of guessing.
- Keep the SPT path a build property (`-p:SptPath=...`), not a hard-coded path.
- The server part does **not** need the game, so build and check it here. It still cannot be run without an SPT
  server, so say "compiled" rather than "works" for it too.
- Without the game you can still type-check plugin code against small stand-in stubs. That catches typos only,
  not differences from the real game.

## Structure that works

```
src/<Mod>.Core/      Pure C#, no game or BepInEx references. All logic lives here.
src/<Mod>.Plugin/    Thin layer: BepInEx entry point, Harmony patches, UI, game access.
src/<Mod>.Server/    Only if the mod adds items, traders or flea offers: the SPT server part (net10.0).
tests/<Mod>.Core.Tests/   xUnit tests for Core. Runs anywhere, no game needed.
tools/<Mod>.Cli/     Optional: runs Core against exported game data, to try logic without launching the game.
package.ps1          Builds, then zips the release.
web/                 Optional download page.
assets/              Optional: scripts that draw icons or art, and their output.
```

- Put as much as possible in Core and test it. The Plugin layer cannot be unit tested, so keep it small.
- Core targets `netstandard2.1` too, so the same DLL loads in the game. Newtonsoft.Json ships with the game; don't
  bring a second copy.
- Run `dotnet test` on Core before every commit.

## Naming and versioning

- Pick the final name, GUID and folder name **before the first release**. Renaming later leaves old installs
  behind that load next to the new one (this happened once; `package.ps1` had to delete the old folder).
- Forge rules: GUID `com.username.modname`; plugin name `Username-ModName`; version is SemVer.
- The version lives in several places and must match everywhere. Bump all of them together:
  - `[BepInPlugin(guid, name, version)]` in `Plugin.cs`
  - `<Version>` in the Plugin `.csproj` (the zip is named from it)
  - the download link and label on the web page
  - install/build lines in the README
- SemVer: new feature = minor (1.1.0), fix = patch (1.0.1). Don't bump for unreleased work without being asked.

## Releasing (read this before any release)

Players got "download blocked by Google/Windows Defender" on an unsigned zip of DLLs hosted as a plain file on
GitHub Pages. Nothing was wrong with the mod: the files were new, unsigned and unknown. Do it this way:

1. Build with `package.ps1` on the machine that has SPT. Test in game.
2. Scan the zip with Defender, and upload it to https://www.virustotal.com/. Keep the report link.
3. Create a **GitHub Release** with tag `v<version>` and attach `dist\<Mod>-<version>.zip` **without renaming it**.
   Put the VirusTotal link in the release notes.
4. Only then point the download page at
   `https://github.com/<owner>/<repo>/releases/download/v<version>/<Mod>-<version>.zip`.
5. Do not host zips on GitHub Pages or commit them under `web/`.

Pitfalls:

- **Order matters.** If the page is pushed before the release exists, the download button is a 404.
- The tag must match the link exactly (`v1.1.0`, not `1.1.0`) and the release must have the file attached. An empty
  or wrongly tagged release gives a 404 too.
- The zip must have forward-slash paths and extract straight into the SPT root:
  `BepInEx/plugins/<Mod>/<Mod>.dll`. `Compress-Archive` on Windows PowerShell writes backslashes; `package.ps1`
  writes entries one by one with `System.IO.Compression` instead.
- Ship only your own DLLs. Reference game assemblies with `Private="false"` so they are not copied next to the plugin.
- No obfuscation, no network calls, no changes outside the SPT folder. The Forge rejects them and antivirus
  dislikes them.
- The compiled DLL embeds its build path in the debug info (for example `E:\_code\...`). Strip it or map it
  (`<PathMap>`, or `<DebugType>none</DebugType>`) if the path contains a real name.
- If the mod has a server part, the same zip carries it too, under `SPT_Runtime/user/mods/<Author>-<Mod>/`, and
  `package.ps1` builds it first (needs the .NET 10 SDK).
- Never commit game DLLs, decompiled game code, `dist/`, `bin/` or `obj/`.
- Forge needs: public source, `LICENSE` (OSI licence, MIT is fine), README with build steps, a VirusTotal link for
  **every** version, a direct download link, and a SPT version constraint of only what you tested (`~4.1.6`).
  Details: `knowledge/08-publishing.md` and `knowledge/09-rules-and-licensing.md` if those files are present.

## Game code and Harmony pitfalls

- The game's code is read with dnSpyEx (open `Assembly-CSharp.dll`). Search the real names; old tutorials use
  obfuscated names (`GClass680`) that no longer exist in 4.1.
- **Patch releases can rename fields** (4.1.4 did). Reflection by string name compiles fine and fails at runtime.
  Wrap each patch's `Enable()` in its own try/catch, so one broken patch does not stop the rest, and log which failed.
- Prefer postfix patches. A prefix that returns `false` skips the original and breaks other mods.
- Private or protected members: use `AccessTools.Field/Method`, or Harmony's `___fieldName` parameter in a patch.
  Read them at the moment of use, not once at startup, because the value can change.
- UI screens are reused between visits. If you add a component or button to one, check whether it is already there,
  or you will create duplicates every visit.
- A pop-up/context menu closes on the mouse release that opened it. Open it one frame later
  (`yield return null` in a coroutine).
- The game's context menus take an `enum` type for entries. Sub-menus only work for entries in the enum, so a
  custom menu type per menu is sometimes needed.
- Game callbacks can throw into the game's own code. Wrap every click handler and patch body in try/catch and
  log the exception once; don't spam the log.
- Don't use `Camera.main` in raids without a null check; it can be null. Detect a raid with
  `Singleton<GameWorld>.Instantiated`.

## Changing the player's items or money

If a feature buys, moves or removes items, protect the player's profile:

- Do all the buying first and the changing after, so a failed purchase leaves the item untouched.
- Simulate moves before running them, and check `Failed` on every result. Never assume a transaction worked.
- After a purchase, wait for the item to appear in the stash before using it (poll briefly, with a limit).
- Stop and tell the player clearly what already happened if a step fails ("bought parts are in your stash").
- Check for stash space before moving things.
- Try it on a cheap item and a throwaway profile first. Say in the README that purchases are instant.

## Server part: new items, traders, flea offers

A BepInEx plugin runs in the game client and **cannot add items**. New items, trader stock and flea offers need an
SPT server mod, which is a separate project (`net10.0`, needs the .NET 10 SDK). It ships in the same zip, under
`SPT_Runtime/user/mods/<Author>-<Mod>/`, and uses the same GUID as the plugin.

Unlike the game's DLLs, the server mod compiles against **public NuGet packages** (`SPTushonka.Common`,
`SPTushonka.DI`, `SPTushonka.Server.Core`, same version as `SptVersion` in the metadata). So it builds and can be
checked on a computer without SPT.

- **Look up the real API instead of guessing.** The official examples are in the SP-Tushonka `server-mod-examples`
  repo (read raw files from raw.githubusercontent.com). Docs sites such as the wiki and the item database are rendered
  in the browser and return nothing useful. For anything the examples don't show, make a small probe project that
  references the package and list its types and members with reflection (`GetTypes()`, `GetProperties()`), then let
  the compiler confirm each call.
- **The machine may have a private NuGet feed** in its global config, which fails with `NU1301` / `401`. Put the repo's
  `NuGet.Config` (with `<clear />` and nuget.org) next to any new project, including throwaway probes.
- **Create items at `OnLoadOrder.Preload + 1`.** Clone an existing item (`CustomItemService.CreateItemFromClone`) and
  override only the properties that differ.
- **Item ids are saved in player profiles and must never change.** Derive each id from a stable key (a hash of the
  caliber name, say) and give all of your ids a fixed marker prefix. Then the client can tell your items apart with
  no shared list, and a new caliber or item needs no code change.
- **Discover data from the game's database at start-up** rather than hard-coding names you can't check. Log a
  warning, not an error, for anything skipped, so a wrong guess is visible and harmless.
- **Custom items do not appear on the flea market in quantity by themselves.** Stock them yourself with the ragfair
  offer generator and top them up from an `IOnUpdate` handler on a timer. Catch every exception there and log it once.
- **The server cannot set an item's inventory icon.** A custom icon needs a client-side patch, which can only be
  written and tried with the game.
- Keep the server mod small. Link only the single Core source file you need (`<Compile Include=... Link=...>`)
  instead of referencing the whole Core project, so no extra DLLs (such as Newtonsoft.Json) end up in the server's
  mod folder.
- Put the maths in Core and test it. The server layer just reads data, calls Core and writes results.

## Art and icons

- Draw icons with a script that is kept in the repo (Python with Pillow and numpy works well), so they can be
  regenerated and tweaked. Write a contact sheet that also shows the icons at the real inventory size (63 px per
  cell); an icon that looks good large can turn to mush small.
- Name icon files after a stable key the code can compute, so a later patch can find each one by name.
- Look at every generated image before saying it is done.

## Settings and saved data

- Settings use BepInEx `Config.Bind`, shown in the F12 menu.
- Player data (saved builds and similar) goes in `BepInEx/config/<Mod>/`, **not** in the plugin folder, so
  reinstalling or deleting the mod's folder does not wipe it.
- Write files atomically: write to `file.tmp`, then replace the real file. A crash can't leave half a file.
- If a data file is damaged, don't silently overwrite it: log the error and keep running without it.

## Testing

- Close the game before building; a loaded DLL cannot be replaced.
- Logs: `BepInEx\LogOutput.log`. Log one line when the plugin loads, e.g. `<Mod> loaded`.
- Never run SPT and the live game at the same time, and never install SPT into the live game folder.
- Before a release, run through `knowledge/07-testing-and-debugging.md`'s checklist if present: fresh install,
  second raid without restart, death/extract, menus and hideout not affected, F12 settings persist, no FPS drop.

## Windows tooling pitfalls

- Binary files (zip, dll): extract or copy with Git Bash or `git show <rev>:<path> > file`, not PowerShell
  redirection, which can corrupt them.
- Git may warn about LF/CRLF on Windows. It is harmless; don't "fix" line endings across the whole repo.
- PowerShell 5.1: no `&&`; don't use `2>&1` on native commands; write files with explicit `-Encoding utf8`.
- Don't let a build or script run from inside a downloaded or extracted folder.

## Keep the docs honest

- README: what it does, how to install, how to use, how to build. Plain language, for players.
- A short `Detail.md` (or Forge description) for the mod page; keep it in step with the README.
- When a feature is added or removed, update README and description in the same change.
