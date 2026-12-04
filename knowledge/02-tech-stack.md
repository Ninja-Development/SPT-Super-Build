# Technical Stack

## Two kinds of mod

| | Client mod | Server mod |
|---|---|---|
| Runs in | The game (Unity) | The SPT server |
| Good for | HUD, camera, input, gameplay behaviour | Items, traders, quests, database, configs |
| Language (4.x) | C# | C# (Node.js/TypeScript only on 3.x and older) |
| Target framework | `netstandard2.1` | `net10.0` |
| Framework | BepInEx 5 plugin, Harmony patches | SPT dependency injection, NuGet packages `SPTushonka.*` |
| Install path | `BepInEx/plugins/` | `SPT_Runtime/user/mods/` |
| Settings UI | In-game F12 menu | Config files or web pages |
| Restart needed | Game | Server |

A mod can be both. **A compass is a client mod.** Add a server part only if we later need a new item, quest or server-side data.

## Client stack (SPT 4.1)

| Piece | Role |
|---|---|
| C# | The only language needed |
| BepInEx 5.4.x | Loads our DLL into the game. Our class extends `BaseUnityPlugin` |
| HarmonyX (`0Harmony.dll`) | Runs our code before or after game methods |
| `spt-reflection.dll` | SPT's `ModulePatch` base class for patches |
| Unity engine DLLs | Camera, GUI, textures, input |
| `Assembly-CSharp.dll` | The game's own code (`EFT.*` types) |
| `Comfort.dll` | `Singleton<T>`, used to reach the game world |
| BepInEx `ConfigEntry` | User settings, shown in the F12 menu |

## UI options for drawing a compass

| Option | Effort | Looks | Notes |
|---|---|---|---|
| IMGUI (`OnGUI`) | Low | Basic | Best for the first prototype. Allocates memory each frame if written carelessly |
| Unity UI (`Canvas`) built in code | Medium | Good | Better performance and scaling |
| Canvas from a Unity AssetBundle | High | Best | Needs the Unity Editor version that matches the game (2022.3.x for 4.1; confirm from `UnityPlayer.dll` properties) |

Suggested path: IMGUI prototype, then Canvas.

## Knowledge needed

- C# basics: classes, properties, events, `try/catch`.
- Unity basics: `MonoBehaviour` (`Awake`, `Update`, `OnGUI`), `Transform`, vectors and angles.
- Reading decompiled code in dnSpy.
- Git and GitHub, because public source is mandatory.

## Learning links

- C#: https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/tutorials/
- BepInEx: https://docs.bepinex.dev/
- Harmony: https://harmony.pardeike.net/articles/intro.html
- Semantic versioning: https://semver.org/
