# CLIFF localization

English · [简体中文](../zh-CN/localization.md) · [Documentation index](./index.md)

The template uses CLIFF as the build-time localization exchange format, and .NET RESX resources as the final runtime format. Simplified Chinese is the game's source language, so `zh-CN` is the source language and `en-US`, `zh-TW`, `ja-JP`, `ko-KR`, `ru-RU`, `de-DE`, `fr-FR`, `es-ES`, and `pt-BR` are the nine translations. The `.cliff` files under [`loc/`](../../loc/) are build-time inputs only: `zh-CN` becomes the neutral resource embedded in the main assembly, and the other languages compile into satellite assemblies. CliffFormat packages are used only at build time and never enter the mod folder or build output.

## Data flow

1. **Source declarations**: each clan has a class under [`src/Localization/`](../../src/Localization/) that declares keys, source text, and metadata with `[CliffCatalog]`, `[CliffGroup]`, and `[CliffMessage]`. Accessors in the same class return runtime text.
2. **Document sync**: the `SyncCliff` target, which runs before the build, executes `dotnet tool restore` and `cliff-format sync` to write the declarations to `loc/<culture>/<clan>.cliff`. It generates or updates the source document and every target-language document.
3. **RESX generation**: the `CliffFormatGenerateResx` target from `CliffFormat.MSBuild` converts `CliffResource` items to `obj/<Configuration>/CliffResources/<clan>.resx` and `<clan>.<culture>.resx`, adds them as `EmbeddedResource` items with logical name `<RootNamespace>.Resources.<clan>.resources`, and `CliffFormat.I18n.Generators` generates the internal class `CliffResources`.
4. **Assembly compilation**: `zh-CN` is embedded into the main assembly as the neutral resource, and the other languages compile into `<culture>/<AssemblyName>.resources.dll` satellite assemblies.
5. **Runtime loading**: `LocalizationRuntime.Initialize` checks the neutral resource of every registered clan, explicitly loads the satellite assembly for the current game language, sets `CliffResources.Culture`, and subscribes to the game's language change event.
6. **Text lookup**: accessors call `Render` or `Format` with the generated `CliffResources` property and the `*Source` fallback string, and return text in the current language.

A canonical entry ID has four segments, `<namespace>.<clan>.<group>.<id>`, and is also the RESX resource key. The template's namespace is `efd-mod-template`. Metadata such as `type`, `emotion`, and `context` exists only in the CLIFF documents and doesn't enter RESX or the assembly.

## Declaring source text

The `notices` clan in [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs) is the reference implementation. The following code omits the other entries:

```csharp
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
            Render(CliffResources.Notices.Dependencies.WindowTitle, WindowTitleSource);
    }
}
```

Follow these conventions:

- The subclass name of [`LocalizationClan`](../../src/Localization/LocalizationClan.cs) and the second `[CliffCatalog]` argument determine the clan and file name. The first argument is the CLIFF namespace, used for resource keys and recognized by translation tools.
- Classes that derive from `LocalizationClan` register the clan name with `base("<clan>")` and provide a singleton referenced by `ModLocalization.Clans`.
- `cliff-format sync` writes the `[CliffMessage]` values `Id`, `Type`, `Emotions`, `Context`, and `MaxWidth`, along with the `*Source` constants, into the `.cliff` documents. `type`, `emotion`, `context`, and `max-width` are metadata for translators and tools; they don't affect runtime rendering.
- Accessors read entries through the generated `CliffResources.<Clan>.<Group>.<Id>` properties. Deleting or renaming an entry causes a compile-time error in its accessor. For entries with formatting arguments, use `Format(CliffResources..., *Source, args)` and placeholders such as `{0}` and `{1}`.
- Accessors return the corresponding `*Source` constant when a resource is missing or empty, so the source constants also serve as runtime fallback text.

`CliffResources` and RESX generation are configured in [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj): `NeutralLanguage=zh-CN`, `CliffResxOutputPath=obj/<Configuration>/CliffResources`, `CliffResxLogicalNamePrefix=$(RootNamespace).Resources`, `CliffResxRemoveStale=true`, `CliffI18nAccessorStyle=resources`, `CliffI18nClassName=CliffResources`, `CliffI18nResourceBaseName=$(RootNamespace).Resources.{clan}`, `CliffI18nNamespace=$(RootNamespace).Localization`, and `CliffI18nAccessibility=internal`. The declaration attributes (`[CliffCatalog]`, `[CliffGroup]`, and `[CliffMessage]`) are declared locally in [`src/Localization/CliffAuthoringAttributes.cs`](../../src/Localization/CliffAuthoringAttributes.cs) for compilation and `cliff-format sync` scanning only, so the assembly doesn't reference `CliffFormat.Authoring`. `CliffFormat.MSBuild` uses `IncludeAssets=build` and `CliffFormat.I18n.Generators` uses `IncludeAssets=build;analyzers`. Both set `PrivateAssets=all` and aren't copied to the output folder.

## Adding a clan

The `notices` clan holds only the mod's own load messages, warnings, and prompts; don't put mod content text in it. Create a separate clan per topic for item names, weapon descriptions, or quest text:

1. Create a class under [`src/Localization/`](../../src/Localization/), for example `Items : LocalizationClan`. Use `base("items")`, set the second `[CliffCatalog]` argument to `"items"`, and keep namespace `efd-mod-template` or use the namespace you chose for your mod.
2. Add `[CliffGroup]`, `[CliffMessage]`, `*Source` constants, and accessors. Accessors use the generated `CliffResources.Items.<Group>.<Id>`.
3. Register the class singleton in the `Clans` array in [`src/ModLocalization.cs`](../../src/ModLocalization.cs), one clan per line.
4. Run a build. `SyncCliff` calls `cliff-format sync`, which creates `loc/<culture>/items.cliff` for every configured language and generates the matching RESX files and `CliffResources` members. Source text and metadata in the new files come from the C# declarations; you fill in translations and translation states.
5. Put each translation in `target` and update `status` and `reviewer` according to the CLIFF specification. `cliff-format sync` maintains `source`, metadata, and `reference`; don't edit them by hand.

Each clan maps to one `.cliff` file per language folder, and the file name must equal the `[CliffCatalog]` clan name. Post-build verification fails when a header doesn't match its folder, the translation set has errors, or a language folder is missing a clan document. For details, see [Build, deploy, and verify](./build.md).

## Adding a language

Use BCP 47 language tags. Adding a language requires updating both the build configuration and the runtime mapping:

1. Add the tag to `_CliffTargetLanguage` in the `SyncCliff` target of [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj). The current value is `en-US;zh-TW;ja-JP;ko-KR;ru-RU;de-DE;fr-FR;es-ES;pt-BR`.
2. Add the matching `SystemLanguage` mapping for the new tag in the `Cultures` dictionary of [`src/Localization/GameLanguage.cs`](../../src/Localization/GameLanguage.cs). Only languages the game can report need a mapping.
3. Run a build. `cliff-format sync` creates `loc/<tag>/<clan>.cliff` for every clan, translators fill in `target`, and `CliffFormat.MSBuild` generates the `<tag>/<AssemblyName>.resources.dll` satellite assembly.

Game languages without a mapping fall back to `GameLanguage.FallbackCulture`, which is `zh-CN`. The source language isn't part of `_CliffTargetLanguage`; its document is always `loc/zh-CN/<clan>.cliff`. The template fixes Simplified Chinese as the source language. To change the source language, update the `SourceLanguage` of every `[CliffCatalog]`, `NeutralLanguage`, `GameLanguage.FallbackCulture`, the `GameLanguage` mappings, `--source-culture` in the verification command, and the related build settings.

## Runtime behavior

[`ModBehaviour.OnAfterSetup`](../../src/ModBehaviour.cs) calls `ModLocalization.Initialize()` once, which delegates to `LocalizationRuntime.Initialize(Clans)`. Repeated calls have no effect. Initialization must complete before any accessor is used; otherwise accessors can return only the `*Source` fallback text.

`LocalizationRuntime` works as follows:

- It checks that every registered clan has a `<AssemblyName>.Resources.<clan>.resources` neutral resource in the main assembly. A missing resource logs an error, and the rest of the mod lifecycle continues.
- It gets the current language from `GameLanguage.CurrentCulture()`: it reads `LocalizationManager.CurrentLanguage` when the game's localization manager is initialized and `Application.systemLanguage` otherwise, then maps the value to a BCP 47 tag.
- It calls `LoadSatellite`, which explicitly loads `<assembly directory>/<culture>/<AssemblyName>.resources.dll`. Unity's Mono runtime doesn't find satellite assemblies in the mod folder by name, so ResourceManager silently falls back to the neutral resource. After the explicit load, lookup by path succeeds.
- It sets `CliffResources.Culture = CultureInfo.GetCultureInfo(culture)` so generated accessors read text from the current language's resources.
- It subscribes to `LocalizationManager.OnSetLanguage`. The event maps the new language to a BCP 47 tag and calls `SetCulture` without reloading the assembly.

`LocalizationClan.Render` handles entries without arguments. `LocalizationClan.Format` handles entries with formatting arguments. Both use the `*Source` fallback text when the resource value is empty; `Format` formats with `string.Format(CultureInfo.InvariantCulture, template, arguments)` and returns the unformatted template when a placeholder is invalid.

## Post-build verification

Release builds run `eng/VerifyLocalization` by default. The verifier checks that every `.cliff` header matches its path, reports no translation-set errors, and reads the neutral resource and every satellite assembly to compare key sets and text values with the `.cliff` documents, counting translations that differ from the source text. A `CliffFormat*.dll` file in the assembly folder also fails verification. For arguments, exit codes, and troubleshooting, see [Build, deploy, and verify](./build.md).

CLIFF is a line-oriented, context-first localization format. For field semantics, status values, and editing rules, see [cliff-format/cliff](https://github.com/cliff-format/cliff).

## Related pages

- [Architecture overview](./architecture.md)
- [Dependencies and the dependency prompt](./dependencies.md)
- [Build, deploy, and verify](./build.md)
- [Derive a new mod](./deriving-a-mod.md)