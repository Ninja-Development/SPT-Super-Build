# Testing and Debugging

## Fast loop

1. Close the game (a loaded DLL cannot be replaced).
2. Build; the post-build step copies the DLL into `BepInEx\plugins`.
3. Start the server (it can stay running), launcher and game.
4. Watch the BepInEx console. The log file is `BepInEx\LogOutput.log`.

## Tools

| Tool | Use |
|---|---|
| BepInEx console / `LogOutput.log` | Load errors and our log lines |
| `Logger.LogInfo/LogWarning/LogError` | Our own diagnostics |
| UnityExplorer | Inspect objects, cameras, positions live |
| F12 menu | Check and change our settings |
| dnSpy debugger | Breakpoints (needs a development build of the player) |

Step-through debugging: [wiki dnSpy tutorial](https://wiki.sp-tushonka.com/en/modding/tutorials/debug_dnSpy). It was written for SPT 4.0, requires swapping `UnityPlayer.dll`, and offers a pre-made archive on a file host. Prefer building those files yourself from the official Unity archive (chapter 4 of that page). Back up files first.

## Release test checklist

- [ ] Fresh SPT install with only T-Compass: loads with no errors
- [ ] Tested on **every SPT version we list** as compatible (Forge rule)
- [ ] Heading checked against the in-game compass on every map
- [ ] Not drawn in menus, loading screens, inventory or hideout (unless intended)
- [ ] PMC raid and Scav raid
- [ ] Second raid without restarting the game (stale caches)
- [ ] Death, extract and transit between maps
- [ ] Several resolutions, including ultrawide, and FOV changes
- [ ] F12 settings apply live and persist
- [ ] No measurable FPS drop or memory growth over a long raid
- [ ] Works alongside popular HUD mods
- [ ] Fika: tested, or marked "unknown" on the Forge
- [ ] The SPT version watermark is untouched
- [ ] Extracting the release archive into the SPT root is enough to install it

## Finding conflicts

The wiki's [50/50 method](https://wiki.sp-tushonka.com/en/SPT_4x/5050-method): disable half the mods, test, repeat.
