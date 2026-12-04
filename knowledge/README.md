# T-Compass Knowledge Base

T-Compass is a planned mod for SPT (single-player Escape From Tarkov), to be published on [The Forge](https://sp-mod.com/).

**Research date:** 2026-12-04. SPT moves quickly, so re-check versions before relying on them.

## Where to find what

| I want to know... | File |
|---|---|
| What SPT is, which version to target, SPT 4.1 vs 5.0 | [01-spt-and-versions.md](01-spt-and-versions.md) |
| Languages, frameworks, client vs server mods | [02-tech-stack.md](02-tech-stack.md) |
| What to install and how to set up a dev environment | [03-dev-environment.md](03-dev-environment.md) |
| How to write a client mod, from the first line of code | [04-client-mod-guide.md](04-client-mod-guide.md) |
| How to write a server mod (only if we need one) | [05-server-mod-guide.md](05-server-mod-guide.md) |
| Compass-specific research and existing compass mods | [06-compass-research.md](06-compass-research.md) |
| Testing and debugging | [07-testing-and-debugging.md](07-testing-and-debugging.md) |
| Packaging and publishing on sp-mod.com | [08-publishing.md](08-publishing.md) |
| Rules we must not break | [09-rules-and-licensing.md](09-rules-and-licensing.md) |
| The whole journey as a checklist | [10-roadmap.md](10-roadmap.md) |
| Every source link, and what is still unverified | [11-sources.md](11-sources.md) |
| SPT chat bot commands (money, traders, levels) | [12-chat-bot-commands.md](12-chat-bot-commands.md) |

## Key facts at a glance

| Item | Value |
|---|---|
| Mod type for a HUD compass | Client mod (BepInEx plugin) |
| Language | C# |
| Recommended target | SPT 4.1.6 (latest stable) |
| Required game build | EFT `0.16.9.5.40743` (the SPT installer handles the downgrade) |
| Client target framework | `netstandard2.1` |
| Mod loader / patching | BepInEx 5 + Harmony |
| Publish site | https://sp-mod.com/ (needs MFA on the account) |
| Package format | `.7z` or `.zip`, extracts into the SPT root |
| Also required | Public source code, license file, VirusTotal link, direct download link |

## Open questions (decide before coding)

1. What should T-Compass do beyond showing a heading? Other mods already show compasses on SPT 4.1, see [06](06-compass-research.md).
2. What is your Forge username? It goes into the mod GUID and mod name.
3. Should the compass be always on, or only when the in-game compass item is carried or used?
