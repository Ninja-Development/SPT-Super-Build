# SPT and Versions

## What SPT is

SPT runs Escape From Tarkov as a single-player game. A local server emulates the online backend and client plugins modify the game. A legitimately purchased copy of the game is required. SPT is separate from your live install: the [installer](https://sp-mod.com/installer) copies the game into a new folder and downgrades it if needed.

## Naming

| Name | Meaning |
|---|---|
| SPT / "SP-Tushonka" | The project (formerly under the `sp-tarkov` names) |
| The Forge | The mod site, https://sp-mod.com/ |
| Wiki | https://wiki.sp-tushonka.com/ (source: https://github.com/SP-Tushonka/wiki) |
| GitHub | https://github.com/SP-Tushonka |
| Discord | https://discord.sp-tushonka.com/ |

Older links using `sp-tarkov` or `forge.sp-tarkov.com` still turn up in searches. Prefer the new ones.

## Current versions (2026-12-04)

| Branch | State | Client runtime | Mod loader |
|---|---|---|---|
| **4.1.x** (latest 4.1.6, 2026-09-18) | Stable | Unity 2022.3, Mono | BepInEx 5 |
| **5.0** | Bleeding Edge, testing only | IL2CPP | BepInEx 6 (IL2CPP) |
| 4.0.x | Previous | Mono, obfuscated names | BepInEx 5 |
| 3.11 and older | Legacy (Node.js server) | Mono | BepInEx 5 |

- SPT 4.1.6 requires EFT `0.16.9.5.40743`, .NET 10 Desktop Runtime and ASP.NET Core Runtime 10.
- SPT 5.0 Bleeding Edge has no installer and no support, runs on the current live client, and is handed out through the Discord `#be-testing` channel.

## Version compatibility rules

SPT uses semantic versioning (`MAJOR.MINOR.PATCH`).

| Change | Effect on mods |
|---|---|
| Patch (4.1.3 → 4.1.6) | Mods generally keep working, with exceptions |
| Minor (4.0 → 4.1) | All mods must be updated and rebuilt |
| Major (4 → 5) | All mods break |

Patch exception to know about: 4.1.4 renamed some game fields that had been wrongly deobfuscated. Reflection by string name can fail at runtime without a build error.

## Recommendation: target SPT 4.1.x

- It is the stable release that players use, and the one The Forge lists mods for.
- Tooling and examples exist for it.

## Plan for 5.0

5.0 is a platform change, not a normal update. The official [`modules` 5.0x-dev branch](https://github.com/SP-Tushonka/modules/tree/5.0x-dev) targets `net10.0`, references `BepInEx.Unity.IL2CPP` and `Il2CppInterop.Runtime`, and builds against interop assemblies in `BepInEx/interop`. Third-party ports report different details (for example .NET 6), so check again when 5.0 is released.

To keep porting cheap:

- Keep compass maths (bearings, offsets, layout) in plain C# classes with no game or BepInEx references.
- Keep game access (player, exfils, quests) in one thin adapter class.
- Use as few Harmony patches as possible.

## Update traps between 4.0 and 4.1

- 4.1 deobfuscated the client: `GClass680` style names became real names. Old tutorials and old mod source will not compile unchanged. Lookup table: [Client Class Name Mappings](https://wiki.sp-tushonka.com/en/modding/SPT_41_Modding/client/Class_Name_Mappings).
- The server folder is `SPT_Runtime` in 4.1 (it was `SPT` in 4.0).
