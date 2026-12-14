# Architecture overview

English · [简体中文](../zh-CN/architecture.md) · [Documentation index](./index.md)

This template is a Unity mod skeleton for Escape from Duckov. At build time, MSBuild validates the mod identity, generates `info.ini`, syncs CLIFF documents and generates RESX and satellite assemblies, and deploys the mod to the game's `Mods` folder. At runtime, `ModBehaviour` coordinates localization setup, dependency resolution, the dependency prompt, and Harmony patches.

## Design constraints

- Assemblies target `netstandard2.1` and `x64` to match the game's 64-bit Unity Mono runtime.
- The game loads a mod by its folder name, DLL file name, the `name` in `info.ini`, and the entry type's full name. The template ties those names to a single `ModId` and checks the entry namespace before compilation.
- `0Harmony.dll` isn't shipped with the mod. The HarmonyLib mod provides it, and dependency resolution checks at runtime whether it has loaded.
- CliffFormat is used only at build time to convert CLIFF to RESX and generate accessors, and it isn't deployed with the mod. Runtime localization uses only the main assembly, satellite assemblies, and the .NET ResourceManager.

## Modules

| Module | Location | Responsibility |
|---|---|---|
| Entry point | [`src/ModBehaviour.cs`](../../src/ModBehaviour.cs) | Derives from `Duckov.Modding.ModBehaviour` and coordinates startup, setup, and deactivation. |
| Dependency registry | [`src/ModDependency.cs`](../../src/ModDependency.cs) | Declares the dependency list; `Resolve()` delegates resolution to `DependencyResolver`. |
| Dependency subsystem | [`src/Dependencies/`](../../src/Dependencies/) | Dependency definitions, status resolution, Steam metadata queries, link opening, and the dependency prompt. See [Dependencies and the dependency prompt](./dependencies.md). |
| Localization registry | [`src/ModLocalization.cs`](../../src/ModLocalization.cs) | Registers the CLIFF clans that the mod uses and starts `LocalizationRuntime`. |
| Localization subsystem | [`src/Localization/`](../../src/Localization/) | CLIFF declarations, RESX strongly typed accessors, language mapping, and satellite assembly loading. See [CLIFF localization](./localization.md). |
| Patch host | [`src/Patching/HarmonyPatchHost.cs`](../../src/Patching/HarmonyPatchHost.cs) | Applies or removes all Harmony patches in the assembly when `0Harmony` is loaded. |
| Localization documents | [`loc/`](../../loc/) | Build-time `.cliff` source documents for each language; the build converts them to RESX, embeds the source language into the main assembly, and generates satellite assemblies for other languages. |
| Post-build verifier | [`eng/VerifyLocalization/`](../../eng/VerifyLocalization/) | Standalone .NET 11 console app that isn't compiled into the mod assembly. |
| Build pipeline | [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) | Path resolution, identity checks, `info.ini` generation, CLIFF sync, deployment, and verification targets. See [Build, deploy, and verify](./build.md). |

## Runtime flow

1. During the main menu scan, the game reads `info.ini` under `Mods/<ModId>` and creates the entry type when the player enables the mod.
2. During activation, the game calls `OnAfterSetup`. The template runs `ModLocalization.Initialize()`, checks the neutral resources of the registered clans, loads the satellite assembly for the current language, subscribes to the language change event, and writes a load message with the `[EfdModTemplate]` prefix. This initialization must complete before any clan accessor is used.
3. When Unity calls `Start`, the template runs `ModDependency.Resolve()` to check whether each dependency assembly has loaded.
4. If any required dependency isn't ready, the template calls `DependencyWindow.Show(resolution, info)` to open the full-screen prompt, then calls `ModManager.Instance?.DeactivateMod(info)` to deactivate itself and returns. No patches are applied in that session.
5. If every required dependency is ready, the template calls `HarmonyPatchHost.Apply(resolution)`. The host confirms that `0Harmony` is loaded, then runs `PatchAll` on the main assembly. Exceptions are caught and logged instead of propagating.
6. When the mod is deactivated, the game calls `OnBeforeDeactivate`. The template calls `HarmonyPatchHost.Remove()`, which runs `UnpatchAll` with the same Harmony ID.
7. When the game language changes, `LocalizationManager.OnSetLanguage` makes `LocalizationRuntime` load the satellite assembly for the new language and update `CliffResources.Culture`. Clan accessors then return text in the new language.

The dependency prompt opens when a required dependency is missing. When the player enables a disabled dependency, the prompt recalculates the required dependencies. Once every required dependency is ready, the prompt reactivates this mod and tells the player to restart. For prompt details and card actions, see [Dependencies and the dependency prompt](./dependencies.md).

## Game loading contract

These three rules come from the game code. Violating any of them can still compile, but the mod fails to load in the game.

| Rule | Game-side location | How the template handles it |
|---|---|---|
| The `name` in `info.ini` equals the DLL file name. | `ModInfo.dllPath` returns `Path.Combine(path, name + ".dll")`. | Both `AssemblyName` and the `name` in `info.ini` derive from `ModId`. |
| The entry type's full name is `<name>.ModBehaviour`. | `ModManager.ActivateMod` calls `GetType(name + ".ModBehaviour")`. | The namespace in [`src/ModBehaviour.cs`](../../src/ModBehaviour.cs) must equal `ModId`. `VerifyModId` checks that the source contains `namespace $(ModId)` before `CoreCompile`. |
| The deployment folder is `Application.dataPath/Mods/<name>`. | `ModManager.DefaultModFolderPath`. | `ModDir` is calculated from `ModsRoot` and `ModId`. |

`VerifyGameInstall` also checks for `$(ManagedDir)/TeamSoda.Duckov.Core.dll` before resolving game assembly references. If the managed assemblies are missing, the build stops with an actionable path configuration message instead of a series of `CS0246` errors.

## Extension points

| Task | Where to change it | Reference |
|---|---|---|
| Declare a required or optional dependency | `Definitions` in [`src/ModDependency.cs`](../../src/ModDependency.cs) | [Dependencies and the dependency prompt](./dependencies.md) |
| Add prompt text or mod content strings | A clan under [`src/Localization/`](../../src/Localization/), registered in [`src/ModLocalization.cs`](../../src/ModLocalization.cs) | [CLIFF localization](./localization.md) |
| Add a Harmony patch | A class with `[HarmonyPatch]` in any `.cs` file of the main assembly | `HarmonyPatchHost.Apply` runs `PatchAll` on the main assembly, and `Remove` undoes those patches with the same Harmony ID. |
| Change the mod identity or display information | `EfdModTemplate.csproj`, namespaces, CLIFF namespace, and the verifier | [Derive a new mod](./deriving-a-mod.md) |
| Change the build, deployment, or verification flow | MSBuild targets and properties in [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) | [Build, deploy, and verify](./build.md) |

## Related pages

- [Dependencies and the dependency prompt](./dependencies.md)
- [CLIFF localization](./localization.md)
- [Build, deploy, and verify](./build.md)
- [Derive a new mod](./deriving-a-mod.md)