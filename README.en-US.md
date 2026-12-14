<h1 align="center">Escape from Duckov mod template</h1>

<p align="center">
  <img src="docs/assets/banner.en-US.svg" alt="Escape from Duckov mod template" width="100%"/>
</p>

<p align="center">
  <a href="./README.md">简体中文</a>
  &nbsp;·&nbsp;
  <strong>English</strong>
</p>

A Unity mod skeleton for Escape from Duckov. The game loads a mod by matching a folder, a DLL with the same name, and the `name` in `info.ini`. This template collapses those names into a single `ModId` and checks the match during the build.

## What the template provides

- **Single source of identity**: `ModId` determines the assembly name, deployment folder name, and `name` in `info.ini`. If the entry namespace doesn't match `ModId`, `VerifyModId` fails the build before compilation.
- **Dependency resolution and prompt**: Handles required and optional dependencies. When a required dependency isn't ready, the template deactivates itself and opens a full-screen prompt modeled on the native Mods page, where players can enable installed dependencies or open the page for a missing one. See [Dependencies and the dependency prompt](docs/en-US/dependencies.md).
- **Harmony patch host**: Applies patches only when `0Harmony` is loaded, and removes this mod's patches when the mod is deactivated.
- **CLIFF localization**: Uses `zh-CN` as the source language with 9 translations. `loc/**/*.cliff` is a build-time exchange format only; the build converts it to RESX and satellite assemblies, and the runtime reads text through generated strongly typed resource accessors. The mod doesn't carry CliffFormat assemblies. See [CLIFF localization](docs/en-US/localization.md).
- **Build, deploy, and verify**: Syncs CLIFF documents, generates `info.ini`, and deploys to the game's `Mods` folder. Release builds verify localization by default. See [Build, deploy, and verify](docs/en-US/build.md).

## Requirements

| Item | Requirement |
|---|---|
| .NET SDK | `11.0.100` or a later 11.0.x, as constrained by `global.json`. The verifier targets `net11.0`. |
| Game | Escape from Duckov installed. The build reads managed assemblies under `Duckov_Data/Managed` on Windows and Linux, or `Duckov.app/Contents/Resources/Data/Managed` on macOS. |
| HarmonyLib | Required runtime dependency that provides `0Harmony.dll` (Workshop ID `3589088839`). When it's missing or disabled, the template shows the dependency prompt and skips its patches. |

## Quick start

1. **Set the game root.** Choose one option:

   - Create `local.props` in the project root (ignored by `.gitignore`):

     ```xml
     <Project>
       <PropertyGroup>
         <DuckovPath>E:\Steam\steamapps\common\Escape from Duckov</DuckovPath>
       </PropertyGroup>
     </Project>
     ```

   - Set the `DUCKOV_PATH` environment variable.
   - Pass `-p:DuckovPath="<game root>"` on the command line.

   For precedence and platform defaults, see [Build, deploy, and verify](docs/en-US/build.md).

2. **Build and deploy.**

   ```powershell
   dotnet build -c Debug
   ```

   The build syncs the CLIFF documents under `loc/` and generates RESX files and satellite assemblies, then copies the mod assembly, the `resources.dll` satellite assemblies for all 9 languages, `info.ini`, and `preview.png` to the game's `Mods/EfdModTemplate` folder. CliffFormat is used only at build time and is never copied into the mod folder. The first build also restores NuGet packages and the `cliff-format` tool.

3. **Enable the mod in game.** Start the game, open the mod menu from the main menu, and enable `EfdModTemplate` and `HarmonyLib`. Load messages with the `[EfdModTemplate]` prefix in the log confirm that initialization completed. If HarmonyLib isn't installed or enabled, enabling this mod shows the dependency prompt first.

4. **Run the Release check.**

   ```powershell
   dotnet build -c Release
   ```

   Release builds verify localization by default and print `Localization verification passed.` when every check passes. Add `-p:DeployMod=false` to verify without writing to the game folder.

Next, follow [Derive a new mod](docs/en-US/deriving-a-mod.md) to rename the template for your own mod, and read [Architecture overview](docs/en-US/architecture.md) to learn what each module does.

## Documentation

| Page | Contents |
|---|---|
| [Architecture overview](docs/en-US/architecture.md) | Module boundaries, runtime flow, game loading contract, and extension points |
| [Dependencies and the dependency prompt](docs/en-US/dependencies.md) | Dependency declarations, status resolution, Steam metadata, and card actions |
| [CLIFF localization](docs/en-US/localization.md) | Source declarations, clan registration, adding languages, RESX, and runtime loading |
| [Build, deploy, and verify](docs/en-US/build.md) | Path resolution, MSBuild targets, output files, the verifier, and troubleshooting |
| [Derive a new mod](docs/en-US/deriving-a-mod.md) | Rename checklist, verification steps, and notes |

Chinese documentation is in [docs/zh-CN/index.md](docs/zh-CN/index.md).

## Project layout

| Path | Contents |
|---|---|
| `EfdModTemplate.csproj` | MSBuild configuration for build, deployment, and verification |
| `src/ModBehaviour.cs` | Entry point that coordinates localization setup, dependency resolution, the dependency prompt, and patches |
| `src/Dependencies/` | Dependency definitions, resolution, status, Steam metadata, and the dependency prompt |
| `src/Localization/` | CLIFF declarations, RESX accessors, satellite assembly loading, and game language mapping |
| `src/Patching/` | Harmony patch host |
| `src/ModDependency.cs`, `src/ModLocalization.cs` | Registration entry points for dependencies and clans |
| `loc/<culture>/<clan>.cliff` | CLIFF source documents for each language; the build converts them to RESX and satellite assemblies |
| `eng/VerifyLocalization/` | Post-build localization verifier |
| `assets/` | Mod assets such as the preview image, copied into the `Mods` folder at build time |
| `docs/` | Architecture documentation and banner assets |

## Troubleshooting

| Symptom | What to do |
|---|---|
| The build can't find the game's managed assemblies. | Set the correct game root with `local.props`, `DUCKOV_PATH`, or `-p:DuckovPath="<path>"`. |
| The game can't load the mod after you change `ModId`. | The entry class namespace must equal the new `ModId`. Follow [Derive a new mod](docs/en-US/deriving-a-mod.md). |
| The dependency prompt appears at startup. | Enable installed dependencies in the prompt, or install HarmonyLib and restart the game. See [Dependencies and the dependency prompt](docs/en-US/dependencies.md). |
| You want to confirm that localization files are complete and current. | Run `dotnet build -c Release` and review the verifier output. See [Build, deploy, and verify](docs/en-US/build.md). |

## License

- Repository content (README, docs, and everything under `src/`, `eng/`, `loc/`, and `assets/`): **MIT License**, see [`LICENSE`](LICENSE).
- Escape from Duckov and its managed assemblies belong to their developers. This repository neither contains nor distributes game content; it references a local installation only at build time.

Copyright (c) 2026 Saikel-Orado-Liu aka GameGeek-Saikel