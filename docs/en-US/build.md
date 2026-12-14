# Build, deploy, and verify

English · [简体中文](../zh-CN/build.md) · [Documentation index](./index.md)

The project uses a single MSBuild project to package C# source, CLIFF documents, and mod assets into the game's `Mods` folder. This page covers path resolution, build targets, output files, `info.ini`, and the localization verifier.

## Prerequisites

- **.NET SDK**: `global.json` requires `11.0.100` and allows rolling forward to a later 11.0.x feature band. The verifier targets `net11.0`; an SDK older than 11 can't build it.
- **Game**: Escape from Duckov is installed. The build reads managed assembly references from the game directory and checks that `TeamSoda.Duckov.Core.dll` exists.
- **Network or local cache**: The first restore needs NuGet packages (`Lib.Harmony` 2.4.1 and CliffFormat 1.2.0) and a .NET tool (`cliffformat.cli` 1.2.0).

## Path resolution

The project resolves the game root `DuckovPath` in this order:

1. A command-line property, for example `-p:DuckovPath="D:\Games\Escape from Duckov"`.
2. `local.props` in the project root. The project imports this file at the start of evaluation, and `.gitignore` excludes it.
3. The `DUCKOV_PATH` environment variable.
4. The default Steam installation path for the operating system.

Example `local.props`:

```xml
<Project>
  <PropertyGroup>
    <DuckovPath>E:\Steam\steamapps\common\Escape from Duckov</DuckovPath>
  </PropertyGroup>
</Project>
```

`ManagedDir`, `ModsRoot`, and `ModDir` are calculated from `DuckovPath` and the operating system:

| Platform | Default `DuckovPath` | `ManagedDir` | `ModsRoot` |
|---|---|---|---|
| Windows | `C:\Program Files (x86)\Steam\steamapps\common\Escape from Duckov` | `$(DuckovPath)\Duckov_Data\Managed` | `$(DuckovPath)\Duckov_Data\Mods` |
| macOS | `$(HOME)/Library/Application Support/Steam/steamapps/common/Escape from Duckov` | `$(DuckovPath)/Duckov.app/Contents/Resources/Data/Managed` | `$(DuckovPath)/Duckov.app/Contents/Mods` |
| Linux | `$(HOME)/.steam/steam/steamapps/common/Escape from Duckov` | `$(DuckovPath)/Duckov_Data/Managed` | `$(DuckovPath)/Duckov_Data/Mods` |

The deployment folder `ModDir` is `$(ModsRoot)/$(ModId)`. Before resolving game assembly references, `VerifyGameInstall` checks for `$(ManagedDir)/TeamSoda.Duckov.Core.dll`. If the file is missing, the build fails immediately and lists the three ways to configure the path.

## Build commands

```powershell
# Local iteration: sync CLIFF, compile, and deploy; skip localization verification by default
dotnet build -c Debug

# Pre-release check: sync CLIFF, compile, deploy, and run localization verification
dotnet build -c Release
```

Both configurations run `SyncCliff` and copy deployment files when `DeployMod` is enabled. Debug also copies the PDB, and Release doesn't. Localization verification is on by default for Release and off by default for Debug.

Common properties:

| Property | Default | Effect |
|---|---|---|
| `-p:DuckovPath="<path>"` | Platform default | Sets the game root. |
| `-p:DeployMod=false` | Enabled | Skips `DeployMod` and writes nothing to the game folder. |
| `-p:VerifyLocalization=true` or `false` | Release: `true`; Debug: off | Overrides the post-build verification switch. |
| `-p:SkipCliffSync=true` | Off | Skips `dotnet tool restore` and `cliff-format sync`, but still refreshes compile items from the `loc/**/*.cliff` files on disk. Use it only when `loc/` is already in sync with the source. |
| `-p:ModDisplayName=...`, `-p:ModDescription=...`, `-p:ModTags=...` | See the next table | Overrides the display information written to `info.ini`. |

To run a Release check without deploying:

```powershell
dotnet build -c Release -p:DeployMod=false
```

After a successful build, the log shows `Deployed <ModId> -> <ModDir>` when deployment is enabled and `Localization verification passed.` when verification is enabled and passes.

## Build pipeline

| Stage | Target or setting | Behavior |
|---|---|---|
| Project evaluation | `EfdModTemplate.csproj` | Imports `local.props`, calculates `DuckovPath`, `ManagedDir`, `ModsRoot`, and `ModDir`, and sets `netstandard2.1`, `x64`, and assembly references. Game assemblies are referenced with `Private=False`, so they aren't copied to the output folder. |
| Entry check | `VerifyModId` (`BeforeTargets="CoreCompile"`) | Reads `src/ModBehaviour.cs` and requires `namespace $(ModId)` in the source; otherwise the build fails before compilation. |
| Installation check | `VerifyGameInstall` (`BeforeTargets="ResolveAssemblyReferences"`) | Checks for `$(ManagedDir)/TeamSoda.Duckov.Core.dll`. |
| Info generation | `GenerateModInfo` (`BeforeTargets="Build"`) | Rewrites `obj/<Configuration>/info.ini` on every build. |
| Localization sync | `SyncCliff` (`BeforeTargets="AssignTargetPaths;CliffI18nAddAdditionalFiles"`, skipped in design-time builds) | Runs `dotnet tool restore` and `dotnet tool run cliff-format sync "src/Localization" --root "loc" --target-language ...`, then recollects `CliffTranslation` and `EmbeddedResource` items. |
| Compilation | .NET SDK | Compiles `EfdModTemplate.dll`, embeds `loc/**/*.cliff` as resources, and generates `CliffKeys`. |
| Deployment | `DeployMod` (`AfterTargets="Build"`, skipped when `DeployMod=false`) | Copies the assembly, `info.ini`, the three CliffFormat assemblies, the preview image, and the Debug PDB, then removes stale files from earlier deployments. |
| Verification | `VerifyLocalization` (`AfterTargets="Build"`, runs when enabled) | Runs the `eng/VerifyLocalization` console tool; see the next sections. |

CLIFF generation and embedding settings live in `EfdModTemplate.csproj`: `CliffI18nAccessorStyle=keys`, `CliffI18nNamespace=$(RootNamespace).Localization`, `CliffI18nClassName=CliffKeys`, `CliffI18nAccessibility=internal`, and `CliffI18nDefaultTranslationPath=loc/**/*.cliff`. `CliffFormat.Authoring` and `CliffFormat.I18n.Generators` are referenced with `PrivateAssets=all`. `Lib.Harmony` only provides `0Harmony.dll` for compile-time reference with `Private=False`.

## Project properties and info.ini

| Property | Default | Effect |
|---|---|---|
| `ModId` | `EfdModTemplate` | Derives `AssemblyName`, `RootNamespace`, `ModDir`, and the `name` in `info.ini`. Must equal the namespace in `src/ModBehaviour.cs`. |
| `ModDisplayName` | `模组模板` | `displayName` in `info.ini`. |
| `ModDescription` | `调试用模组骨架。` | `description` in `info.ini`. |
| `Version` | `0.1.0` | `version` in `info.ini`. |
| `ModTags` | `Utility` | `tags` in `info.ini`. |
| `PreviewImage` | `assets/preview.png` | Copied to `<ModDir>/preview.png` when the file exists. |
| `CliffVersion` | `1.2.0` | CliffFormat package version used by the main project. Keep it aligned with version `1.2.0` in [`dotnet-tools.json`](../../dotnet-tools.json) and [`eng/VerifyLocalization/VerifyLocalization.csproj`](../../eng/VerifyLocalization/VerifyLocalization.csproj). |

The build writes `info.ini` to `obj/<Configuration>/info.ini` and overwrites it on every build. To change display information, edit the project properties or replace `assets/preview.png`; don't edit files under `obj/` by hand. The default `info.ini` is:

```ini
name=EfdModTemplate
displayName=模组模板
description=调试用模组骨架。
version=0.1.0
tags=Utility
```

## Output files

The deployed folder looks like this:

```text
<ModsRoot>/<ModId>/
  <ModId>.dll
  info.ini
  CliffFormat.dll
  CliffFormat.I18n.dll
  CliffFormat.Authoring.dll
  preview.png
  <ModId>.pdb          Copied for Debug builds only
```

`DeployMod` also removes stale files:

- It deletes `$(ModDir)/*/$(TargetName).resources.dll` to remove satellite assemblies left by older RESX localization deployments.
- It deletes `$(ModDir)/0Harmony.dll` and `$(ModDir)/LICENSE-Harmony.txt` so an old bundled Harmony doesn't conflict with the HarmonyLib mod.
- In non-Debug configurations, it deletes `$(ModDir)/$(TargetName).pdb`.

The HarmonyLib mod provides `0Harmony.dll`, and this template doesn't deploy it. `CliffFormat.dll`, `CliffFormat.I18n.dll`, and `CliffFormat.Authoring.dll` must stay next to the mod assembly: the first two support runtime parsing and accessors, and `CliffFormat.Authoring.dll` supports the CLIFF declaration attributes compiled into the assembly. The verifier also requires all three beside the assembly.

## Localization verifier

[`eng/VerifyLocalization`](../../eng/VerifyLocalization/) is a standalone `net11.0` console app. It isn't part of the main project's compile items and isn't deployed to the game folder. The `VerifyLocalization` target runs it with:

```text
dotnet run --project eng/VerifyLocalization/VerifyLocalization.csproj -c Release -- --assembly <TargetPath> --localization <project>/loc --source-culture zh-CN
```

After a build, you can also run it manually:

```powershell
dotnet run --project eng/VerifyLocalization/VerifyLocalization.csproj -c Release -- --assembly bin/Release/EfdModTemplate.dll --localization loc --source-culture zh-CN
```

| Argument | Default | Description |
|---|---|---|
| `--assembly` | Required | Path to the mod assembly to verify. |
| `--localization` | `loc` | Root folder of the CLIFF documents. |
| `--source-culture` | `zh-CN` | Source language tag. |

The verifier runs these checks:

1. It enumerates and parses every `.cliff` file under the localization root. If there are no files or any file fails to parse, verification fails.
2. It checks each document header: `target-language` equals the language folder, `clan` equals the file name, and `source-language` equals `--source-culture`.
3. It calls `Cliff.ValidateTranslationSet` with `CheckWidth=false`, so `max-width` isn't treated as an error.
4. It loads the assembly and checks that the three CliffFormat assemblies are in the same folder.
5. It compares every embedded `.cliff` resource in the assembly with the file on disk. Missing, stale, or unexpected embedded resources all fail verification.
6. It builds a runtime catalog from all embedded resources, then renders every key of every source-language clan in every language. A missing language document, missing entry, or empty render result fails verification. For non-source languages, it counts entries whose rendered text differs from the source text. It also reports error-level diagnostics from the catalog.
7. It reports key and translation counts per language; the source language shows `-` in the translation column. When all checks pass, it prints `Localization verification passed.`

Exit codes are `0` for success, `1` for verification failure, and `2` for invalid arguments, missing inputs, or an assembly that can't be loaded.

The verifier and the main project must reference compatible CliffFormat versions. When you upgrade the CLIFF toolchain, update `CliffVersion` in `EfdModTemplate.csproj`, `cliffformat.cli` in `dotnet-tools.json`, and `CliffFormat.I18n` in `eng/VerifyLocalization/VerifyLocalization.csproj` together.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `找不到游戏托管程序集：...` (can't find game managed assemblies) | `DuckovPath` isn't set or points to the wrong folder. | Set the game root with the command line, `local.props`, or `DUCKOV_PATH`, and confirm that `ManagedDir/TeamSoda.Duckov.Core.dll` exists. |
| `src/ModBehaviour.cs 的 namespace 必须等于 ModId ...` | You changed `ModId` but didn't update the entry class namespace. | Set the `namespace` in `src/ModBehaviour.cs` to the new `ModId`; see [Derive a new mod](./deriving-a-mod.md). |
| The build fails in `SyncCliff` or during tool restore. | `cliffformat.cli` isn't restored, network access is missing, or versions differ. | Run `dotnet tool restore` and check `dotnet-tools.json` against `CliffVersion`. Don't use `-p:SkipCliffSync=true` after changing source declarations. |
| A Release build reports `Missing embedded CLIFF resource`, `Embedded CLIFF resource is stale`, or `Missing runtime library next to assembly`. | `loc/` is out of sync, or CliffFormat assemblies are missing from the output folder. | Rebuild without `SkipCliffSync`, confirm that the three CliffFormat assemblies sit next to the mod assembly, and run verification again. |
| The game doesn't list the mod or can't activate it. | The folder name, DLL name, `info.ini` `name`, or entry type full name doesn't match. | Check the game loading contract in [Architecture overview](./architecture.md) and review log lines with the `[EfdModTemplate]` prefix. |
| The dependency prompt appears after you enable the template. | A required dependency isn't installed or enabled, most often HarmonyLib. | Enable installed dependencies in the prompt, or open the listed page, install the dependency, and restart the game. See [Dependencies and the dependency prompt](./dependencies.md). |

## Related pages

- [Architecture overview](./architecture.md)
- [Dependencies and the dependency prompt](./dependencies.md)
- [CLIFF localization](./localization.md)
- [Derive a new mod](./deriving-a-mod.md)
