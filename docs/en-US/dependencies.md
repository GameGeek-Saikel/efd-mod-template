# Dependencies and the dependency prompt

English · [简体中文](../zh-CN/dependencies.md) · [Documentation index](./index.md)

Mods for Escape from Duckov can depend on assemblies that other mods provide. The template declares all dependencies in one place, checks whether those assemblies have loaded at startup, and, when a required dependency is missing, deactivates itself and opens a full-screen dependency prompt. From the prompt, players can enable an installed dependency or open the page for a missing one.

## Declare dependencies

The dependency list is the `Definitions` array in [`src/ModDependency.cs`](../../src/ModDependency.cs). Each entry is a `ModDependencyDefinition`:

```csharp
private static readonly ModDependencyDefinition[] Definitions =
[
    new(HarmonyPatchHost.AssemblyName, "HarmonyLib", 3589088839UL, required: true),
    new("JmcModLib", "JmcModLib", 3613297900UL, required: false),
    new("ExternalMod", "ExternalMod", 0UL, required: false, webUrl: "https://www.nexusmods.com/...")
];
```

The template ships with three examples: the required `HarmonyLib` dependency, the optional `JmcModLib` dependency, and `ExternalLinkExample`, which isn't on the Workshop and uses `webUrl` to point to Nexus Mods. Replace them with your own dependencies.

| Parameter | Description |
|---|---|
| `assemblyName` | Required and must not be blank. The resolver matches it against the simple names of loaded assemblies in the current `AppDomain`, for example `0Harmony`. `HarmonyPatchHost.AssemblyName` holds this value. |
| `displayName` | Name shown when neither local mod information nor Steam metadata is available. Falls back to `assemblyName` when blank. |
| `workshopId` | Steam Workshop published file ID of the mod that provides the dependency. Use `0` when the dependency isn't on the Workshop. |
| `required` | When `true`, an unresolved dependency deactivates this mod. When `false`, the resolver only logs a warning. |
| `webUrl` | Optional page opened from the card when there is no Workshop ID. Only absolute HTTP and HTTPS URLs are accepted. The URL is checked when it opens; an invalid URL only logs a warning. |

When the resolver looks up the mod in `ModManager.modInfos`, it first compares `publishedFileId` with `workshopId`, then compares the mod's `name` with `assemblyName`. For a dependency installed locally without a Workshop ID, the mod's `name` (the `name` in its `info.ini`) must equal `assemblyName` for the resolver to recognize it as installed but disabled.

## Status resolution and loading

On each resolution pass, `DependencyResolver` checks every dependency in this order:

1. It looks for a loaded assembly in the current `AppDomain` whose simple name exactly matches `assemblyName`, case-sensitive. If it finds one, the status is `Loaded`.
2. Otherwise, it looks for the mod in `ModManager.modInfos`. If it finds the mod and `ModManager.IsModActive` returns `false`, the status is `Disabled`.
3. In every other case, the status is `Missing`. This includes finding no matching mod at all, and finding a mod that is active but has no loaded assembly.

| Status | Condition | Prompt label |
|---|---|---|
| `Loaded` | The matching assembly is loaded. | Enabled (`Notices.Dependencies.StatusLoaded`) |
| `Disabled` | The assembly isn't loaded, a matching mod exists, and that mod is disabled. | Disabled (`Notices.Dependencies.StatusDisabled`) |
| `Missing` | The assembly isn't loaded, and either no matching mod exists or the mod is enabled but its assembly isn't available. | Not installed (`Notices.Dependencies.StatusMissing`) |

[`ModBehaviour.Start`](../../src/ModBehaviour.cs) acts on the resolution result:

- **Every required dependency is `Loaded`**: `RequiredSatisfied` is `true`, and the template calls `HarmonyPatchHost.Apply(resolution)`. The host confirms that `0Harmony` is loaded before applying patches.
- **A required dependency isn't `Loaded`**: the resolver logs with `Debug.LogError` and increments the missing count. The template opens the dependency prompt, deactivates itself, and applies no patches.
- **An optional dependency isn't `Loaded`**: the resolver logs with `Debug.LogWarning`. It doesn't block loading or prevent the patch host from using other loaded dependencies.

`DependencyResolution.States` keeps each dependency's state in declaration order, and `TryGetAssembly` returns a loaded assembly by assembly name.

## Dependency prompt

### Opening and layout

When a required dependency isn't ready, `ModBehaviour.Start` calls `DependencyWindow.Show(resolution, info)`. Only one window instance can exist at a time; repeated calls while it's open are ignored.

The window is built entirely at runtime by [`DependencyWindow.cs`](../../src/Dependencies/DependencyWindow.cs) with Unity UI and TextMeshPro. It doesn't need prefabs, scenes, or extra assets:

- The canvas uses `ScreenSpaceOverlay` with a sorting order of `30000` and scales from a 1920×1080 reference resolution.
- While the window is open, it disables other canvases in the scene and checks for newly enabled canvases every 0.2 seconds. It restores the canvases when it closes.
- The font comes from a TextMeshPro text in the scene, or from `TMP_Settings.defaultFontAsset` when none is found. If the scene has no `EventSystem`, the window creates a temporary one.
- When both required and optional dependencies are declared, two 780-wide panels sit side by side. When no optional dependencies are declared, only the required panel appears, centered and 900 wide.
- Each panel has a title with an accent bar, hint text, and an independently scrolling list. The list uses a rounded mask, and its top and bottom outlines fade in or out according to how far the content overflows.
- Each card shows a preview image, name, assembly name, description, and status label. Without a preview image, it shows the first letter of the name as a placeholder.

Layout, font size, and color constants are grouped at the top of `DependencyWindow.cs`. After a game update, you can recalibrate them against the native Mods page.

### Names, descriptions, and preview images

Card information is filled in this order:

1. At initialization, local mod information from `ModManager.modInfos` overrides `displayName`, `description`, and `preview` when the value is non-empty.
2. The window then sends one Steam UGC batch query for all non-zero Workshop IDs. Non-empty titles and descriptions override the card text, and cards without a preview image download the Workshop preview with `UnityWebRequestTexture`. If Steam isn't initialized, the window skips the query and keeps the existing information. If the query takes more than 10 seconds or fails, the window keeps the existing information and logs a warning.
3. If the description is still empty, the window shows `Notices.Dependencies.NoDescription`. When `ModManager.OnScan` reports a new local preview image, the card refreshes.

The summary at the top shows the number of required dependencies that aren't ready (`Notices.Dependencies.Summary`). Once that count reaches zero, the summary switches to `ReadySummary`.

### Card clicks

| Card status | Action on click |
|---|---|
| `Disabled` | Calls `ModManager.Instance.ActivateMod` to enable the dependency, then looks for its assembly in the `AppDomain`. On success, the status becomes `Loaded` and the card and summary refresh. Once every required dependency is ready, the window calls `ActivateMod` again to re-enable this mod. If `ActivateMod` returns `null` or the assembly isn't found, the window logs a warning and opens the dependency page instead. |
| `Missing` | Opens the dependency page. |
| `Loaded` | Opens the dependency page. |

To open a dependency page, `DependencyWindow` chooses the target as follows:

1. When `workshopId` is non-zero, it calls `SteamWorkshopLauncher.Open(workshopId)`. If Steam is initialized, the overlay opens `steam://url/CommunityFilePage/<id>`. If Steam isn't initialized or the call throws, the default browser opens `https://steamcommunity.com/sharedfiles/filedetails/?id=<id>`.
2. When `workshopId` is `0` and `webUrl` is set, it calls `SteamWorkshopLauncher.OpenWeb(webUrl)`, which opens the URL through `Application.OpenURL`. The URL must be an absolute HTTP or HTTPS URL; otherwise the window only logs a warning.
3. When neither target is available, the window logs a warning.

The back button closes the window. If no required dependency is still unresolved at that point, the window re-enables this mod first. If a required dependency is still unresolved, this mod stays disabled. Re-enabling makes the mod appear enabled in the mod menu and load normally on the next launch; the template doesn't reapply its own patches in the current session, which is why the prompt tells the player to restart the game. When the window is destroyed, it unsubscribes from `ModManager.OnScan`, stops its coroutines, restores hidden canvases, and destroys the sprites and textures it generated.

### Change the prompt text

Titles, summaries, panel headings, status labels, hints, and placeholder descriptions in the dependency prompt come from `Notices.Dependencies` in the `notices` clan, defined in [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs). Edit the CLIFF declarations there instead of changing `DependencyWindow.cs`. Log messages are hard-coded C# strings and aren't localized.

## Common pitfalls

- Set `assemblyName` to the assembly's simple name without the `.dll` suffix. For example, the HarmonyLib mod provides `0Harmony`, not `HarmonyLib`.
- For a local dependency that isn't on the Workshop, if `ModInfo.name` differs from `assemblyName`, the resolver reports `Missing` rather than `Disabled`. Make the names match or configure a Workshop ID.
- Missing Workshop metadata doesn't affect dependency status. When Steam isn't available, cards use local mod information or the name from the dependency declaration.

## Related pages

- [Architecture overview](./architecture.md)
- [CLIFF localization](./localization.md)
- [Build, deploy, and verify](./build.md)
- [Derive a new mod](./deriving-a-mod.md)
