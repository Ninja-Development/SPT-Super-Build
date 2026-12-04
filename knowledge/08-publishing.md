# Publishing on The Forge (sp-mod.com)

Sources: [Content Guidelines](https://sp-mod.com/content-guidelines) (last updated 2026-10-14) and the [Forge source code](https://github.com/SP-Tushonka/forge) (upload form rules, read 2026-12-04). Re-read the guidelines before submitting.

## 1. Account

- [ ] Register at https://sp-mod.com/register (email or Discord). Terms require age 18+.
- [ ] Verify your email.
- [ ] **Enable MFA.** You cannot create a mod or a version without it.

## 2. Source repository

- [ ] Public repository (GitHub recommended) with the exact code used to build the release
- [ ] `LICENSE` file
- [ ] `README.md` with build instructions
- [ ] No game DLLs and no decompiled game code
- [ ] No obfuscation or minification

## 3. Naming and version

```csharp
[BepInPlugin("com.yourname.tcompass", "YourName-TCompass", "1.0.0")]
```

| Field | Rule |
|---|---|
| GUID | `com.username.modname`; lowercase letters, numbers, hyphens, dots; unique; must match the Forge entry (and any server mod) |
| Plugin name | `Username-ModName`; letters, numbers and exactly one dash |
| Version | SemVer; identical in the plugin, `.csproj`, server part and Forge |

## 4. Package

`.7z` or `.zip`, no password, extracts straight into the SPT root:

```
YourName-TCompass-1.0.0.zip
└── BepInEx/
    └── plugins/
        └── YourName-TCompass/
            ├── YourName-TCompass.dll
            ├── LICENSE
            └── (our assets)
```

Compilations and modpacks are not allowed. Include only our own mod.

## 5. Host and scan

- [ ] Create a GitHub Release tagged with the version and attach the archive.
- [ ] The download URL must be direct. The form checks it: public domain name (no IP address), reachable, `.7z`/`.zip`, a file size reported. No landing pages, and the link must stay up indefinitely.
- [ ] Upload the build to https://www.virustotal.com/ and copy the report link. At least one is required **for every version**.

## 6. Create the mod page

| Field | Rule |
|---|---|
| Name | Required, max 75 characters |
| Teaser | Required, max 255 characters |
| Description | Required: step-by-step install, usage and configuration |
| Thumbnail | Optional; jpg, png, webp, gif or avif; max 2 MB |
| Mod GUID | See above (required by the time a client version is added) |
| License | Required (pick from the list) |
| Category | Required (a "UI" category exists) |
| Source code links | Required, 1–4 |
| Flags | Contains ads, cheat warning, comments, issues, add-ons, profile notice |

Do not paste raw logs into the description; the Forge rejects them (use https://codepaste.sp-mod.com).

## 7. Add a version

| Field | Rule |
|---|---|
| Version number | SemVer |
| Description | Required (changelog) |
| Download link | Direct link from step 5 |
| SPT version constraint | Only what you tested, for example `~4.1.6` |
| VirusTotal links | Required; must start with `https://www.virustotal.com/` |
| Fika compatibility | Compatible, incompatible or unknown |
| Dependencies | Add every required mod with a version constraint |
| Publish date | Optional |

## 8. After release

- Answer comments and bug reports.
- For each update: bump version, build, test, new GitHub release, new VirusTotal link, new Forge version.
- When SPT updates, retest before widening the version constraint. A mod that fails on a listed version can be disabled.

## Version constraint cheat sheet

| Constraint | Accepts |
|---|---|
| `4.1.6` | Only 4.1.6 |
| `~4.1.6` | 4.1.6 and later 4.1.x |
| `^4.1.6` | 4.1.6 and later 4.x (risky) |

## Problems

Appeals and questions: contact address given in the Content Guidelines, section 9.3, or the SPT Discord.
