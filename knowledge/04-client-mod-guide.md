# Client Mod Guide: From the First Line of Code

Target: SPT 4.1.x, BepInEx 5, C#.

## Status of the code below

| Part | Status |
|---|---|
| Step 1 skeleton (`.csproj`, `NuGet.Config`, `Plugin.cs`) | Compiled on 2026-12-04 with .NET SDK on this PC: 0 warnings, 0 errors. **Not run in game** |
| Steps 3 and 4 (game types, patches) | Taken from examples and other mods. **Not compiled or run by us** |

## Step 1: Skeleton that builds without the game

Replace `YourName` / `yourname` with your Forge username.

`NuGet.Config`
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="BepInEx" value="https://nuget.bepinex.dev/v3/index.json" />
  </packageSources>
</configuration>
```

`TCompass.csproj`
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>latest</LangVersion>
    <AssemblyName>YourName-TCompass</AssemblyName>
    <Version>0.1.0</Version>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="BepInEx.Core" Version="5.4.21" />
    <PackageReference Include="UnityEngine.Modules" Version="2022.3.43" IncludeAssets="compile" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

`Plugin.cs`
```csharp
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace TCompass
{
    [BepInPlugin("com.yourname.tcompass", "YourName-TCompass", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<bool> _enabled;
        private ConfigEntry<float> _northOffset;

        private void Awake()
        {
            _enabled = Config.Bind("General", "Enabled", true, "Show the compass");
            _northOffset = Config.Bind("General", "North Offset", 0f,
                new ConfigDescription("Degrees added to the camera yaw", new AcceptableValueRange<float>(-180f, 180f)));
            Logger.LogInfo("T-Compass loaded");
        }

        private void OnGUI()
        {
            Camera cam = Camera.main;
            if (!_enabled.Value || cam == null) return;

            float heading = Mathf.Repeat(cam.transform.eulerAngles.y + _northOffset.Value, 360f);
            GUI.Label(new Rect(Screen.width / 2f - 30f, 20f, 60f, 25f), Mathf.RoundToInt(heading) % 360 + "°");
        }
    }
}
```

Build:
```powershell
dotnet build -c Release
```
Output: `bin\Release\netstandard2.1\YourName-TCompass.dll`

## Step 2: Install and run

1. Copy the DLL to `<SPT folder>\BepInEx\plugins\YourName-TCompass\`.
2. Start server, launcher and game.
3. Look for `T-Compass loaded` in the BepInEx console.
4. Enter a raid. A number should appear at the top of the screen. It will probably also show in menus, which Step 3 fixes.
5. Press F12 to change settings.

If `Camera.main` is null in raid, nothing is drawn. The existing Compass HUD mod uses `Camera.current` instead.

## Step 3: Reference the real game assemblies

To use `EFT.*` types, put the project in `<SPT folder>\Development\TCompass\` and add:

```xml
<ItemGroup>
  <Reference Include="Assembly-CSharp" HintPath="..\..\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll" Private="false" />
  <Reference Include="Comfort" HintPath="..\..\EscapeFromTarkov_Data\Managed\Comfort.dll" Private="false" />
  <Reference Include="spt-reflection" HintPath="..\..\BepInEx\plugins\spt\spt-reflection.dll" Private="false" />
  <Reference Include="0Harmony" HintPath="..\..\BepInEx\core\0Harmony.dll" Private="false" />
</ItemGroup>

<Target Name="CopyToPlugins" AfterTargets="Build">
  <Copy SourceFiles="$(TargetPath)" DestinationFolder="..\..\BepInEx\plugins\YourName-TCompass\" />
</Target>
```

At that point you can replace the `UnityEngine.Modules` NuGet package with references to the DLLs in `Managed`.

Detect a raid:
```csharp
using Comfort.Common;
using EFT;

Player player = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance.MainPlayer : null;
if (player == null) return; // not in a raid
```
Check in dnSpy that the hideout does not also match, and handle it if it does.

Never commit or ship game DLLs.

## Step 4: Harmony patches (only when needed)

A patch runs our code around a game method. Pattern from [SPTClientModExamples](https://github.com/Jehree/SPTClientModExamples):

```csharp
using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

internal class JumpPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player), nameof(Player.Jump));

    [PatchPostfix]
    private static void Postfix()
    {
        // runs after Player.Jump
    }
}
// in Awake(): new JumpPatch().Enable();
```

- `Prefix` runs before the original. Returning `false` skips the original.
- `Postfix` runs after it.
- Prefer postfixes. Skipping originals breaks other mods.

## Good practice

- `Awake` sets up, `Update` does light periodic work, `OnGUI` or Canvas draws.
- Cache lookups. Do not call `FindObjectsOfType` every frame.
- Create styles and textures once.
- Clear cached raid objects when the raid ends.
- Wrap game access in `try/catch` and do not spam the log.
- No ASCII art or multi-line credits in logs (Forge rule).

## About the example template

[SPTClientModExamples](https://github.com/Jehree/SPTClientModExamples) is useful for reference paths, but:
- No license file was visible, so write our own project and do not copy it wholesale.
- Its GUID format does not match what The Forge requires.
- The wiki's guide for it predates 4.1 naming in places.
