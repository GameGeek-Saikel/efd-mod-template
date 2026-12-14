# CLIFF localization

English · [简体中文](../zh-CN/localization.md) · [Documentation index](./index.md)

The template uses CLIFF as its only localization format. It generates no RESX files and no satellite assemblies. Simplified Chinese is the game's source language, so `zh-CN` is the source language and `en-US`, `zh-TW`, `ja-JP`, `ko-KR`, `ru-RU`, `de-DE`, `fr-FR`, `es-ES`, and `pt-BR` are the nine translations. All `.cliff` files under [`loc/`](../../loc/) are embedded into the main assembly at build time and parsed at runtime by CliffFormat.I18n for the current game language.

## Data flow

1. **Source declarations**: each clan has a class under [`src/Localization/`](../../src/Localization/) that declares keys, source text, and metadata with `[CliffCatalog]`, `[CliffGroup]`, and `[CliffMessage]`. Accessors in the same class read the runtime text.
2. **Document sync**: the `SyncCliff` target runs before compilation. It runs `dotnet tool restore` and `cliff-format sync`, which writes the declarations to `loc/<culture>/<clan>.cliff`. It updates the source document and the documents for every target language.
3. **Assembly embedding**: the build adds `loc/**/*.cliff` as `EmbeddedResource` items with the logical name `<RootNamespace>.Cliff.<culture>.<clan>.cliff`. `CliffFormat.I18n.Generators` also generates the internal class `CliffKeys` from the declarations.
4. **Runtime loading**: `LocalizationRuntime.Initialize` reads all embedded `.cliff` resources, creates the `CliffI18n` catalog, binds each clan to its scope, and subscribes to the game's language change event.
5. **Text lookup**: accessors call `Render` or `Format` with the generated `CliffKeys` constant and the `*Source` fallback string, and return text in the current language.

Each entry key has four parts: `<namespace>.<clan>.<group>.<id>`. The template's namespace is `efd-mod-template`.

## Declare source text

The `notices` clan in [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs) is the reference implementation. This excerpt omits the other entries:

```csharp
using CliffFormat.Authoring;

namespace EfdModTemplate.Localization;

[CliffCatalog(
    "efd-mod-template",
    "notices",
    SourceLanguage = "zh-CN",
    DefaultType = "sentence",
    Title = "模组提示",
    Info = "模组自身的信息、警告与提示；模组内容的字符串放到各自的 clan。",
    Standard = "沿用游戏内的 UI 术语；标签保持简短直接。")]
internal sealed class Notices : LocalizationClan
{
    private Notices() : base("notices")
    {
    }

    internal static Notices Instance { get; } = new();

    [CliffGroup(Type = "sentence", Context = "启动时关于模组依赖的提示。")]
    internal static class Dependencies
    {
        [CliffMessage(
            Id = "window-title",
            Type = "sentence",
            Context = "依赖提示界面的标题。",
            MaxWidth = 40)]
        private const string WindowTitleSource = "前置依赖";

        internal static string WindowTitle =>
            Instance.Render(CliffKeys.Notices.Dependencies.WindowTitle, WindowTitleSource);
    }
}
```

Follow these conventions:

- The subclass of [`LocalizationClan`](../../src/Localization/LocalizationClan.cs) and the second argument of `[CliffCatalog]` identify the clan and its file name. The first argument is the CLIFF namespace and must match `LocalizationRuntime.CliffNamespace`.
- A `LocalizationClan` subclass passes `"<clan>"` to `base` and exposes a singleton for `ModLocalization.Clans`.
- `cliff-format sync` writes the `[CliffMessage]` values `Id`, `Type`, `Emotions`, `Context`, and `MaxWidth`, along with the `*Source` constants, into the `.cliff` documents. `type`, `emotion`, `context`, and `max-width` are metadata for translators and tools; they don't affect runtime rendering.
- Accessors read entries through the generated `CliffKeys.<Clan>.<Group>.<Id>` constants. Deleting or renaming an entry causes a compile-time error in its accessor. For entries with formatting arguments, use `Instance.Format(key, *Source, args)` and placeholders such as `{0}` and `{1}`.
- When the catalog isn't loaded or an entry is missing, accessors return the matching `*Source` constant, so source constants double as runtime fallback text.

`CliffKeys` generation is configured in [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj): accessor style `keys`, class name `CliffKeys`, namespace `$(RootNamespace).Localization`, and accessibility `internal`. If you change `ModId` or `RootNamespace`, the namespace of `CliffKeys` follows automatically; update the references in your source files to match.

## Add a clan

The `notices` clan holds only this mod's own load messages, warnings, and notices. Put mod content such as item names, weapon descriptions, and quest text in separate clans by subject:

1. Create a class under [`src/Localization/`](../../src/Localization/), for example `Items : LocalizationClan`. Pass `"items"` to `base`, set the second `[CliffCatalog]` argument to `"items"`, and keep the namespace `efd-mod-template` or use the namespace you chose for your mod.
2. Add `[CliffGroup]`, `[CliffMessage]`, `*Source` constants, and accessors. Keys for accessors use the generated `CliffKeys.Items.<Group>.<Id>`.
3. Register the class's singleton in the `Clans` array in [`src/ModLocalization.cs`](../../src/ModLocalization.cs); each clan takes one line.
4. Run a build. `SyncCliff` calls `cliff-format sync`, which creates `loc/<culture>/items.cliff` for every configured language. Source text and metadata in the new files come from the C# declarations; you fill in translations and translation states.
5. Put each translation in `target` and update `status` and `reviewer` according to the CLIFF specification. `cliff-format sync` maintains `source`, metadata, and `reference`; don't edit them by hand.

Each clan maps to one `.cliff` file per language folder, and the file name must equal the `[CliffCatalog]` clan name. Post-build verification fails when a header doesn't match its folder, the translation set has errors, or a language folder is missing a clan document. For details, see [Build, deploy, and verify](./build.md).

## Add a language

Language tags use BCP 47 format. Adding a language requires changes to both the build configuration and the runtime mapping:

1. Add the tag to `_CliffTargetLanguage` in the `SyncCliff` target in [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj). The current value is `en-US;zh-TW;ja-JP;ko-KR;ru-RU;de-DE;fr-FR;es-ES;pt-BR`.
2. Add the matching `SystemLanguage` mapping to the `Cultures` dictionary in [`src/Localization/GameLanguage.cs`](../../src/Localization/GameLanguage.cs). Map only languages that the game can report.
3. Run a build. `cliff-format sync` creates `loc/<tag>/<clan>.cliff` for every clan, and translators then fill in `target`.

Game languages without a mapping fall back to `GameLanguage.FallbackCulture`, which is `zh-CN`. The source language isn't part of `_CliffTargetLanguage`; its document is always `loc/zh-CN/<clan>.cliff`. The template fixes Simplified Chinese as the source language. To change the source language, update the `SourceLanguage` of every `[CliffCatalog]`, `GameLanguage.FallbackCulture`, the `GameLanguage` mappings, `--source-culture` in the verification command, and the related build settings.

## Runtime behavior

`ModLocalization.Initialize()` is called once from [`ModBehaviour.OnAfterSetup`](../../src/ModBehaviour.cs) and delegates to `LocalizationRuntime.Initialize(Clans)`. Repeated calls have no effect. Initialize before using any accessor; otherwise accessors can only return their `*Source` fallback text.

`LocalizationRuntime` works as follows:

- `GameLanguage.CurrentCulture()` gets the current language: it reads `LocalizationManager.CurrentLanguage` when the game's localization manager is initialized, and `Application.systemLanguage` otherwise. It then maps the value to a BCP 47 tag.
- It creates a `CliffI18n` catalog with the current locale, fallback locale `zh-CN`, and `CliffMissingBehavior.Key`.
- It walks the main assembly's manifest resources and loads every resource whose name ends in `.cliff`. If one resource fails to parse, it logs an error and continues with the others. If it finds no `.cliff` resources at all, it logs an error.
- It calls `Bind` on every registered clan to get a `CliffScope` from `CliffNamespace` and the clan name. Runtime lookup uses `LocalizationRuntime.CliffNamespace`, not the namespace in the `.cliff` header. If the two values differ, the build and verifier can still pass, but accessors fall back to source text at runtime.
- It subscribes to `LocalizationManager.OnSetLanguage`. When the event fires, it maps the new language to a BCP 47 tag and calls `SetLocale`; no assembly reload or satellite assembly probing is needed.
- Exceptions during initialization are caught and logged with `Debug.LogException`, and the rest of the mod's lifecycle continues.

`LocalizationClan.Render` handles entries without arguments. `Format` handles entries with ICU placeholders: it maps positional arguments to named parameters `"0"`, `"1"`, and so on, then lets CliffFormat render them. When the catalog isn't available, `Format` falls back to `string.Format(CultureInfo.InvariantCulture, fallback, arguments)`.

## Post-build verification

Release builds run `eng/VerifyLocalization` by default. The verifier checks that every `.cliff` header matches its path, reports no translation-set errors, compares embedded resources with files on disk for exact matches, confirms that the three CliffFormat runtime libraries sit next to the assembly, and renders every source key in every language while counting translations that differ from the source text. For arguments, exit codes, and troubleshooting, see [Build, deploy, and verify](./build.md).

CLIFF is a line-oriented, context-first localization format. For field semantics, status values, and editing rules, see [cliff-format/cliff](https://github.com/cliff-format/cliff).

## Related pages

- [Architecture overview](./architecture.md)
- [Dependencies and the dependency prompt](./dependencies.md)
- [Build, deploy, and verify](./build.md)
- [Derive a new mod](./deriving-a-mod.md)
