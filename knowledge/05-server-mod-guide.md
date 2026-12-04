# Server Mod Guide (SPT 4.1)

T-Compass does not need a server mod for a HUD compass. This is here in case we add an item, trader, quest or server config later.

## Requirements

- .NET 10 SDK (the examples README says .NET 9, but the 4.1 project files target `net10.0`)
- Examples: https://github.com/SP-Tushonka/server-mod-examples (numbered from simple to complex)
- Concepts: dependency injection and inversion of control

## Project file essentials

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Library</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <Version>1.0.0</Version>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="SPTushonka.Common" Version="4.1.3" />
    <PackageReference Include="SPTushonka.DI" Version="4.1.3" />
    <PackageReference Include="SPTushonka.Server.Core" Version="4.1.3" />
  </ItemGroup>
</Project>
```

NuGet packages are named `SPTushonka.*`; namespaces are still `SPTarkov.*`.

## Metadata (required)

A record implementing `IModMetadata` with: `ModGuid`, `Name`, `Author`, `Contributors`, `Version`, `SptVersion` (range such as `~4.1.3`; its minimum must match the NuGet version referenced), `Incompatibilities`, `ModDependencies`, `Url`, `License`, `HasPrepatcher`.

## Entry point

```csharp
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Common.Models.Logging;

[Injectable(TypePriority = OnLoadOrder.Preload + 1)]
public class MyMod(ISptLogger<MyMod> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        logger.Success("Loaded");
        return Task.CompletedTask;
    }
}
```

## Install and package

Folder: `SPT_Runtime/user/mods/<Author>-<ModName>/`. The example `01Logging.csproj` has a `ZipRelease` target that builds a correctly laid out zip in Release mode.

## 4.0 to 4.1 changes (short)

- `AbstractModMetadata` became the `IModMetadata` interface.
- `OnLoad` became `OnLoadAsync(CancellationToken)`.
- `DatabaseServer`, `DatabaseService`, `ConfigServer` are gone; inject tables and configs directly.
- Patches are DI managed (`[Injectable]`, `IEnumerable<IRuntimePatch>`).
- Custom items must be added at `Preload` (since 4.1.3).

Full details: wiki pages [Server 4.0 → 4.1](https://wiki.sp-tushonka.com/en/modding/SPT_41_Modding/Server_40_to_41) and [Server changes 4.1.3+](https://wiki.sp-tushonka.com/en/modding/SPT_41_Modding/Server_413_Changes).

Note: The Forge's Content Guidelines still show the older `override` metadata style. For 4.1 code, follow the wiki and the examples.
