# Sources and Confidence

All read on 2026-12-04.

## How to search

| Question | Where to look |
|---|---|
| How-to guides | Wiki > Modding Resources: https://wiki.sp-tushonka.com/en/modding/Modding_Resources |
| Wiki content as text | The wiki renders with JavaScript; clone https://github.com/SP-Tushonka/wiki instead |
| Existing mods | Forge API, no key needed: `https://sp-mod.com/api/v0/mods?query=compass` (docs: https://sp-mod.com/developers) |
| SPT versions | `https://sp-mod.com/api/v0/spt/versions?sort=-version` |
| Releases and requirements | https://github.com/SP-Tushonka/build/releases |
| Exact upload form rules | https://github.com/SP-Tushonka/forge (`resources/views/pages/mod`, `mod-version`, `app/Rules`, `app/Policies`) |
| Help from modders | Discord `#mods-development` and `#mods-resources` |

## Links

**Official**
- https://sp-mod.com/ , /content-guidelines , /community-standards , /terms-of-service , /installer , /developers
- https://wiki.sp-tushonka.com/
- https://discord.sp-tushonka.com/
- https://github.com/SP-Tushonka/modules (branches `4.1x-dev`, `5.0x-dev`): SPT's own client plugins, good real examples
- https://github.com/SP-Tushonka/server-csharp
- https://github.com/SP-Tushonka/server-mod-examples
- https://deepwiki.com/SP-Tushonka/server-csharp (listed by the wiki; not read)

**Wiki pages**
- [Mod Types](https://wiki.sp-tushonka.com/en/SPT_4x/Mod_Types)
- [Client Modding Quick Guide](https://wiki.sp-tushonka.com/en/modding/tutorials/Client_Modding_Quick_Guide)
- [Client 4.0 → 4.1](https://wiki.sp-tushonka.com/en/modding/SPT_41_Modding/Client_40_to_41)
- [Class Name Mappings](https://wiki.sp-tushonka.com/en/modding/SPT_41_Modding/client/Class_Name_Mappings)
- [Changes 4.1.4+](https://wiki.sp-tushonka.com/en/modding/SPT_41_Modding/414_Changes)
- [dnSpy debugging](https://wiki.sp-tushonka.com/en/modding/tutorials/debug_dnSpy)
- [Installation Guide](https://wiki.sp-tushonka.com/en/SPT_4x/Installation_Guide)

**Community and tools**
- https://github.com/Jehree/SPTClientModExamples
- https://github.com/Vinarat0r/Compass-HUD
- https://db.sp-tushonka.com/ (item database)
- https://docs.bepinex.dev/ , https://harmony.pardeike.net/

## Not yet verified

| Item | How to verify |
|---|---|
| Skeleton plugin in a running game | Install SPT and try it |
| Raid detection snippet and game type behaviour | dnSpy and in game |
| North offset per map | Compare with in-game compass |
| Exact BepInEx and Unity versions in a 4.1.6 install | Check the BepInEx console header and `UnityPlayer.dll` |
| SPT 5.0 modding details | Official docs once released |
| AI-content rules outside the Content Guidelines | Community Standards, Discord |
| Whether new mods get staff review before showing | Ask on Discord |
| Wiki page URLs above | Derived from the wiki repository paths; not each opened in a browser |
