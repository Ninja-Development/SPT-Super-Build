# Development Environment

## Hardware and game

| Need | Minimum |
|---|---|
| OS | Windows 10/11 64-bit |
| RAM | 32 GB |
| GPU | DX11, 8 GB VRAM |
| Disk | SSD, 70 GB+ free (for the SPT copy) |
| Game | Owned, updated, and launched to the main menu at least once |

## Software

| Tool | Why | Link |
|---|---|---|
| Visual Studio 2022+ (workload "Game development with Unity"), or Rider, or VS Code | Writing and building C# | https://visualstudio.microsoft.com/ |
| .NET SDK | `dotnet build`. SDK 8 or 9 builds a `netstandard2.1` client plugin. **SDK 10** is needed for server mods and for building SPT itself | https://dotnet.microsoft.com/en-us/download |
| .NET 10 Desktop + ASP.NET Core runtimes | To run SPT 4.1 | https://dotnet.microsoft.com/en-us/download/dotnet/10.0 |
| Git + GitHub account | Public source and releases | https://git-scm.com/downloads |
| dnSpyEx | Read and debug game code | https://github.com/dnSpyEx/dnSpy/releases/latest |
| UnityExplorer (BepInEx 5, **Mono**) | Inspect live game objects | https://github.com/sinai-dev/UnityExplorer/releases/latest |
| 7-Zip or NanaZip | Package and extract mods. The wiki warns that other tools can corrupt files | https://www.7-zip.org/ |

## Seen on this PC (2026-12-04)

- Present: Git 2.40, .NET SDK 8.0.407 and 9.0.315, a Visual Studio 2022 folder (installed workloads not checked).
- Missing: .NET 10 SDK.
- Not found in the usual folders (may be installed elsewhere): 7-Zip, the live game, an SPT install.

## Setting up the development SPT install

1. Update the live game and start it to the main menu.
2. Download the [SPT Installer](https://sp-mod.com/installer) and keep it outside the live game folder.
3. Install into a new empty folder, for example `C:\Games\SPT-Dev`. Avoid Program Files, Desktop, Downloads, and paths with characters like `;,[]{}`.
4. Run `SPT.Server`, wait for "Server has started", run `SPT.Launcher`, create a profile, reach the main menu, quit.
5. In `BepInEx\config\BepInEx.cfg`, under `[Logging.Console]` set `Enabled = true`, and set `LogLevels = All` (the Quick Guide calls this `LogChannels`; use whichever key your file has).
6. Install UnityExplorer like any client mod.
7. Create `<SPT folder>\Development\` for mod projects, so relative reference paths work and can be moved to a new SPT install.

Keep this install for development only. Do not play your main profile on it.

## Reading the game code

1. Open dnSpy, then File > Open `<SPT folder>\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll`.
2. Optional: File > Export to Project, into a folder named after the SPT version.
3. Search with Ctrl+Shift+F for `Compass`, `ExfiltrationController`, `MainPlayer`.

Keep decompiled game code **out of our Git repository**. It is not ours to publish.
