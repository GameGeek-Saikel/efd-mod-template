<h1 align="center">Escape from Duckov Mod Template</h1>

<p align="center">
  <img src="docs/assets/banner.en-US.svg" alt="Escape from Duckov Mod Template" width="100%"/>
</p>

<p align="center">
  <a href="./README.md">简体中文</a>
  &nbsp;·&nbsp;
  <strong>English</strong>
</p>

A Unity mod skeleton for *Escape from Duckov*. The game loads a mod from the alignment of three
things: a folder, a DLL with the same name, and an `info.ini`. This template collapses the three into a
single `ModId` and checks it during the build.

The template provides:

- A `ModBehaviour` entry point and a Harmony patch host with required and optional dependency resolution.
- A CLIFF → RESX localization pipeline with `zh-CN` as the source language and 9 satellite cultures.
- An MSBuild flow that deploys to the game's `Mods` folder after every build.

Assemblies target netstandard2.1 and x64 to match the game's Mono runtime.

Start at [`src/ModBehaviour.cs`](src/ModBehaviour.cs). Localization source lives in
[`src/i18n/Notices.cs`](src/i18n/Notices.cs), and the build-time checks in
[`eng/VerifyLocalization/Program.cs`](eng/VerifyLocalization/Program.cs).

---

## Requirements

| Item | Requirement |
|---|---|
| .NET SDK | 11. The version is pinned by `global.json`; a lower SDK cannot build the checker under `eng/`. |
| Game | *Escape from Duckov* installed. The build reads the managed assemblies under `<game root>/Duckov_Data/Managed`. |
| HarmonyLib | Runtime dependency that provides `0Harmony.dll`. Without it, this template deactivates itself and shows a notice. |

## Quick start

Point the build at the game root first, using any of:

- The `DUCKOV_PATH` environment variable.
- A `local.props` in the project root, not tracked by version control:

  ```xml
  <Project>
    <PropertyGroup>
      <DuckovPath>E:\Steam\steamapps\common\Escape from Duckov</DuckovPath>
    </PropertyGroup>
  </Project>
  ```

- The command line: `dotnet build -p:DuckovPath="<game root>"`.

Then build:

```powershell
dotnet build -c Debug
```

The build copies the assembly, satellite assemblies, `info.ini` and `preview.png` into
`<game root>/Duckov_Data/Mods/EfdModTemplate` and prunes stale satellite assemblies.
`-p:DeployMod=false` skips the deployment.

Release builds verify localization by default. `-p:VerifyLocalization=false` turns that off.

## Layout

| Path | Contents |
|---|---|
| `src/` | Runtime source |
| `src/i18n/Notices.cs` | CLIFF declarations for the `notices` clan, the only source of the mod's own notices |
| `loc/<culture>/<clan>.cliff` | CLIFF documents, maintained by `cliff-format sync` |
| `eng/VerifyLocalization/` | Post-build check of neutral resources and satellite assemblies |
| `assets/` | Mod assets, copied into the `Mods` folder at build time |

## Game-side loading rules

These three rules come from game code. Violating any of them never breaks the build; it only makes
the mod fail silently in game.

| Rule | Game-side source | How this template handles it |
|---|---|---|
| `info.ini`'s `name` equals the DLL file name | `ModInfo.dllPath` returns `Path.Combine(path, name + ".dll")` | `AssemblyName` and `name` both derive from `ModId` |
| The entry type's full name is `<name>.ModBehaviour` | `ModManager.ActivateMod` calls `GetType(name + ".ModBehaviour")` | `VerifyModId` rejects the mismatch before compilation |
| The deployment folder is `Application.dataPath/Mods/<name>` | `ModManager.DefaultModFolderPath` | `ModDir` derives from `ModId` |

`VerifyGameInstall` fails the build when the game's managed assemblies are missing, instead of
emitting a wall of `CS0246`.

## Deriving a new mod

Change these in order, then build once so `cliff-format sync` rewrites `loc/`.

1. `ModId` in `EfdModTemplate.csproj`.
2. The `namespace` in `src/ModBehaviour.cs`; it must equal the new `ModId`.
3. The remaining `namespace EfdModTemplate;` declarations: `src/ModDependency.cs`, `src/ModLocalization.cs`,
   `src/i18n/Notices.cs`, plus `using EfdModTemplate.Localization;` in `ModLocalization.cs`.
4. `HarmonyId` in `src/ModDependency.cs`; keep it globally unique.
5. The namespace, `Title` and `Info` of `[CliffCatalog]` in `src/i18n/Notices.cs`.
6. `AssemblyName` and `RootNamespace` under `eng/VerifyLocalization`, plus the namespace and usage string in `Program.cs`.
7. The project file, the solution, and the `.idea` directory.

The old `Duckov_Data/Mods/<old name>` folder is not removed automatically. Changing `name` also resets
the mod's ordering and enabled state, because both are keyed by `name`.

## Localization

The game ships with Chinese as its original language, so `zh-CN` is the source language and `en-US`
plus the other 8 cultures are translations.

`src/i18n/Notices.cs` is the only source for the `notices` clan: keys, source text, type, emotion,
context and max-width all live there. The `SyncCliff` target runs `cliff-format sync` before RESX
generation and writes them into `loc/**/*.cliff`; translators only touch `target`, `status` and `reviewer`.

The `notices` clan holds only the mod's own load messages, warnings and notices. It is not a home for
content strings. Add a clan per subject instead: declare a `[CliffCatalog]` class under `src/i18n/`, and
each clan maps to one `.cliff` file under `loc/` with the key shape `<namespace>.<clan>.<group>.<id>`.

To add a language, add the tag to `_CliffTargetLanguage` in `EfdModTemplate.csproj` and the matching
`SystemLanguage` mapping in `ModLocalization.Cultures`. The build creates `loc/<tag>/<clan>.cliff` for
every clan. The source language is not part of that list; its document is `loc/<source>/<clan>.cliff`.

Unity's Mono does not find satellite assemblies under a mod folder by name, so `ModLocalization` loads the
satellite by path before each switch. Keep that logic when deriving a mod; otherwise only the neutral resources
and the first switched-to language take effect.

CLIFF is a line-oriented, context-first localization format. See
[cliff-format/cliff](https://github.com/cliff-format/cliff) for its syntax and field definitions.

## License

- Repository content (README, docs, and everything under `src/`, `eng/`, `loc/`, `assets/`): **MIT License**, see [`LICENSE`](LICENSE).
- *Escape from Duckov* and its managed assemblies belong to their developers. This repository neither contains nor distributes game content; it references a local installation only at build time.

Copyright (c) 2026 Saikel-Orado-Liu aka GameGeek-Saikel
