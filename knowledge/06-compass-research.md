# Compass Research

## Existing mods (Forge API, 2026-12-04)

| Mod | SPT support | Latest | License | Notes |
|---|---|---|---|---|
| [Compass HUD](https://sp-mod.com/mod/2765/compass-hud) by Vinarator ([source](https://github.com/Vinarat0r/Compass-HUD)) | `~4 <4.1.0` (**not 4.1**) | 1.1.2, 2026-07-02 | MIT | Standalone top-of-screen compass, optional extract, transit and quest markers |
| [GamePanelHUD](https://sp-mod.com/mod/3358/gamepanelhud) (dustinmoon78 port of kmyuhkyuk's mod) | `4.1.6` | 4.0.2, 2026-11-23 | CC BY-NC-ND 4.0 on the Forge | All-in-one HUD including compass and markers. Needs KmyTarkovApi |
| [ImpactCue-UI-MOD](https://sp-mod.com/mod/3029/impactcue-ui-mod) | `4.1.x` | 2.0.3, 2026-10-12 | MIT | UI mod whose changelogs include a "Raid Compass" element |
| [Quest Marker](https://sp-mod.com/mod/2954/quest-marker) | `~4.1.0` | 1.4.0 | MIT | World markers for quests and extracts, not a compass |

Search query used: https://sp-mod.com/api/v0/mods?query=compass (11 hits; the rest matched only in descriptions and were not checked).

**What this means:** a plain compass for 4.1 is not an empty niche. The old standalone one has not been listed for 4.1, but two broader UI mods include a compass. T-Compass should have a clear angle.

## Possible angles (ideas, none validated with users)

- Lightweight standalone compass with no dependencies.
- "Immersive" mode that works only when the in-game compass item is carried or raised.
- Callout helper: bearings to pinged points.
- Clean, scalable Canvas design with good presets.

## Technical notes

### Heading
- Base value: the camera's yaw, `cam.transform.eulerAngles.y`, wrapped to 0–360.
- Unity's zero direction is not necessarily the map's north. Compass HUD adds 180° to the camera yaw.
- **To verify in game:** compare our heading with the in-game compass item on every map, and check whether one offset fits all.

### Bearing to a target
```csharp
Vector3 d = target - cam.transform.position;
float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + northOffset;
float relative = Mathf.DeltaAngle(heading, bearing); // negative = left, positive = right
```

### Game types to explore in dnSpy (4.1 names)
| Type | Use |
|---|---|
| `EFT.GameWorld` (via `Comfort.Common.Singleton<>`) | Raid state, main player |
| `EFT.Player` | Local player |
| `EFT.InventoryLogic.Compass`, `CompassTemplate` | The in-game compass item |
| `EFT.ICompassController` | Compass handling |
| `CommonAssets.Scripts.Game.ExfiltrationController` | Extracts |
| `EFT.Interactive.ExfiltrationPoint`, `TransitPoint` | Extract and transit positions |
| `EFT.Interactive.QuestTrigger` | Quest zones |
| `EFT.CameraControl.CameraManager` | Game camera handling |
| `EFT.UI.EftBattleUIScreen` | Raid HUD, useful to hide with the HUD |

Compass HUD reaches several of these by reflection and was written for 4.0, so confirm each name in the 4.1 assembly.

## Reuse rules

- **Compass HUD (MIT):** code may be reused if its copyright and license text are kept. The Forge separately requires the author's explicit permission to upload a modified version of their mod.
- **GamePanelHUD:** the Forge license is non-commercial, no-derivatives. Do not copy its code or assets. (Its release notes also mention GPL-3.0 source for a dependency.)
- Best approach: write our own implementation.
- Do not copy icons or art from the game or other mods into our release.
