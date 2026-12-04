# Roadmap: First Line of Code to Published Mod

## Phase 0: Decide
- [ ] Define what makes T-Compass different ([06](06-compass-research.md))
- [ ] Choose Forge username, GUID and plugin name
- [ ] Confirm target: SPT 4.1.x

## Phase 1: Set up ([03](03-dev-environment.md))
- [ ] Update the live game and launch it once
- [ ] Install Visual Studio / .NET SDK, dnSpy, 7-Zip
- [ ] Install a development copy of SPT and reach the main menu
- [ ] Enable the BepInEx console, add UnityExplorer
- [ ] Create a Git repository with a `.gitignore` for `bin/`, `obj/`, `*.dll`

## Phase 2: Hello world ([04](04-client-mod-guide.md))
- [ ] Build the skeleton plugin
- [ ] See "T-Compass loaded" in the console
- [ ] See a heading number in raid

## Phase 3: Core compass
- [ ] Show only in raid
- [ ] Calibrate north on every map
- [ ] Compass tape with N, NE, E...
- [ ] F12 settings: enable, hotkey, position, scale, opacity

## Phase 4: Features
- [ ] Our distinguishing feature
- [ ] Optional extract / transit / quest markers
- [ ] Move drawing from IMGUI to Canvas

## Phase 5: Quality ([07](07-testing-and-debugging.md))
- [ ] Release test checklist passes on a fresh install
- [ ] Profile performance

## Phase 6: Publish ([08](08-publishing.md))
- [ ] Public repo, LICENSE, README with build steps
- [ ] Package archive, GitHub release, VirusTotal scan
- [ ] Forge account with MFA, mod page, version
- [ ] Verify by downloading from the Forge and installing on a clean SPT

## Phase 7: Maintain
- [ ] Handle issues and comments
- [ ] Retest on each SPT release
- [ ] Plan the SPT 5.0 (IL2CPP, BepInEx 6) port ([01](01-spt-and-versions.md))

## Suggested project layout

```
T-Compass/
├── knowledge/          (this folder)
├── src/TCompass/
│   ├── Plugin.cs       entry point, config
│   ├── Core/           angle maths, no game references
│   ├── Game/           all EFT access (the part to rewrite for 5.0)
│   └── UI/             drawing
├── assets/
├── LICENSE
└── README.md
```

If the project lives outside `<SPT folder>\Development\`, make the game path an MSBuild property (for example `GameDir`) so references still resolve.
