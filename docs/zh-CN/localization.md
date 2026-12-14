# CLIFF 本地化

[English](../en-US/localization.md) · 简体中文 · [文档索引](./index.md)

模板以 CLIFF 作为构建期的本地化交换格式，最终运行格式是 .NET RESX 资源。游戏原文语言是简体中文，因此 `zh-CN` 是源语言，`en-US`、`zh-TW`、`ja-JP`、`ko-KR`、`ru-RU`、`de-DE`、`fr-FR`、`es-ES`、`pt-BR` 是 9 种译文。[`loc/`](../../loc/) 下的 `.cliff` 文件只作为构建期输入：`zh-CN` 转成中性资源嵌入主程序集，其他语言编译为卫星程序集。CliffFormat 程序包只在构建期使用，不会进入模组目录或输出目录。

## 数据流

1. **源文声明**：每个 clan 在 [`src/Localization/`](../../src/Localization/) 下有一个类，用 `[CliffCatalog]`、`[CliffGroup]` 和 `[CliffMessage]` 声明键、源文与元数据，同一类中的访问器读取运行期文本。
2. **同步文档**：构建前运行的 `SyncCliff` 目标执行 `dotnet tool restore` 和 `cliff-format sync`，把声明写入 `loc/<culture>/<clan>.cliff`。源语言文档与各目标语言文档一并生成或更新。
3. **生成 RESX**：`CliffFormat.MSBuild` 的 `CliffFormatGenerateResx` 目标把 `CliffResource` 项转成 `obj/<Configuration>/CliffResources/<clan>.resx` 与 `<clan>.<culture>.resx`，以逻辑名 `<RootNamespace>.Resources.<clan>.resources` 加入 `EmbeddedResource`。`CliffFormat.I18n.Generators` 同时生成内部类 `CliffResources`。
4. **编译程序集**：`zh-CN` 作为中性资源编入主程序集；其余语言编译为 `<culture>/<AssemblyName>.resources.dll` 卫星程序集。
5. **运行期加载**：`LocalizationRuntime.Initialize` 检查已注册 clan 的中性资源，按当前游戏语言显式加载卫星程序集、设置 `CliffResources.Culture`，并订阅游戏语言切换事件。
6. **文本读取**：访问器用生成的 `CliffResources` 属性和 `*Source` 回退源文调用 `Render` 或 `Format`，返回当前语言的文本。

一个条目的规范 ID 由四段组成：`<namespace>.<clan>.<group>.<id>`，它同时是 RESX 的资源键。模板的 namespace 是 `efd-mod-template`。`type`、`emotion`、`context` 等元数据只存在于 CLIFF 文档中，不进入 RESX 或程序集。

## 声明源文

`notices` clan 位于 [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs)，是声明方式的参考实现。以下代码省略了其余条目：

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

遵循以下约定：

- [`LocalizationClan`](../../src/Localization/LocalizationClan.cs) 的子类名和 `[CliffCatalog]` 的第二个参数决定 clan 与文件名；第一个参数是 CLIFF namespace，仅用于生成资源键和供翻译工具识别。
- 继承 `LocalizationClan` 的类使用 `base("<clan>")` 注册 clan 名，并提供一个单例供 `ModLocalization.Clans` 引用。
- `[CliffMessage]` 的 `Id`、`Type`、`Emotions`、`Context`、`MaxWidth` 和 `*Source` 常量由 `cliff-format sync` 写入 `.cliff` 文档。`type`、`emotion`、`context` 与 `max-width` 是给翻译和工具使用的元数据，不参与运行期文本渲染。
- 访问器通过生成的 `CliffResources.<Clan>.<Group>.<Id>` 属性读取文本；删除或重命名条目会让访问器在编译期报错。带格式化参数的条目使用 `Format(CliffResources..., *Source, args)`，占位符写作 `{0}`、`{1}`。
- 访问器在资源缺失或为空时返回对应的 `*Source` 常量，因此源文常量同时充当运行期回退文本。

`CliffResources` 与 RESX 的生成配置在 [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) 中：`NeutralLanguage=zh-CN`、`CliffResxOutputPath=obj/<Configuration>/CliffResources`、`CliffResxLogicalNamePrefix=$(RootNamespace).Resources`、`CliffResxRemoveStale=true`、`CliffI18nAccessorStyle=resources`、`CliffI18nClassName=CliffResources`、`CliffI18nResourceBaseName=$(RootNamespace).Resources.{clan}`、`CliffI18nNamespace=$(RootNamespace).Localization`、`CliffI18nAccessibility=internal`。声明特性（`[CliffCatalog]`、`[CliffGroup]`、`[CliffMessage]`）由 [`src/Localization/CliffAuthoringAttributes.cs`](../../src/Localization/CliffAuthoringAttributes.cs) 在本地声明，只供源码编译与 `cliff-format sync` 扫描，程序集因此不引用 `CliffFormat.Authoring`。`CliffFormat.MSBuild` 以 `IncludeAssets=build` 引用，`CliffFormat.I18n.Generators` 以 `IncludeAssets=build;analyzers` 引用，两者均设置 `PrivateAssets=all`，不复制到输出目录。

## 新增 clan

`notices` clan 只放模组自身的加载信息、警告与提示，不放模组内容文本。物品名、武器描述、任务文本这类内容按主题另建 clan：

1. 在 [`src/Localization/`](../../src/Localization/) 下新建类，例如 `Items : LocalizationClan`。使用 `base("items")`，把 `[CliffCatalog]` 的第二个参数设为 `"items"`，namespace 保持 `efd-mod-template` 或改为你为模组设定的 namespace。
2. 在类中添加 `[CliffGroup]`、`[CliffMessage]`、`*Source` 常量和访问器。访问器使用生成的 `CliffResources.Items.<Group>.<Id>`。
3. 在 [`src/ModLocalization.cs`](../../src/ModLocalization.cs) 的 `Clans` 数组中注册该类的单例，每个 clan 占一行。
4. 运行一次构建。`SyncCliff` 调用 `cliff-format sync`，为每个已配置语言创建 `loc/<culture>/items.cliff`，并生成对应的 RESX 与 `CliffResources` 成员。新文件中的源文与元数据来自 C# 声明，译文和翻译状态需要你填写。
5. 把译文写入各语言的 `target`，按 CLIFF 规范更新 `status` 和 `reviewer`。`source`、元数据和 `reference` 由 `cliff-format sync` 维护，不要手工修改。

每个 clan 在每个语言目录下对应一个 `.cliff` 文件，文件名必须等于 `[CliffCatalog]` 的 clan 名。文件头与目录不一致、翻译集存在错误或某个语言目录缺少 clan 文档时，构建后校验会失败，详见[构建、部署与校验](./build.md)。

## 新增语言

语言标签使用 BCP 47 格式。新增一种语言需要同时修改构建配置和运行期映射：

1. 在 [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) 的 `SyncCliff` 目标中，把标签加入 `_CliffTargetLanguage`。现有值为 `en-US;zh-TW;ja-JP;ko-KR;ru-RU;de-DE;fr-FR;es-ES;pt-BR`。
2. 在 [`src/Localization/GameLanguage.cs`](../../src/Localization/GameLanguage.cs) 的 `Cultures` 字典中，为新标签添加对应的 `SystemLanguage` 映射。只有游戏能够上报的语言才需要映射。
3. 运行构建。`cliff-format sync` 会为每个 clan 创建 `loc/<tag>/<clan>.cliff`，随后由译者填写 `target`；`CliffFormat.MSBuild` 会为它生成 `<tag>/<AssemblyName>.resources.dll` 卫星程序集。

无法映射的游戏语言会回退到 `GameLanguage.FallbackCulture`，即 `zh-CN`。源语言不包含在 `_CliffTargetLanguage` 中，它的文档始终位于 `loc/zh-CN/<clan>.cliff`。本模板把源语言固定为简体中文；如需更换源语言，要同时修改 `[CliffCatalog]` 的 `SourceLanguage`、`NeutralLanguage`、`GameLanguage.FallbackCulture`、`GameLanguage` 映射、校验命令的 `--source-culture` 参数和相关构建配置。

## 运行期行为

`ModLocalization.Initialize()` 在 [`ModBehaviour.OnAfterSetup`](../../src/ModBehaviour.cs) 中调用一次，转交给 `LocalizationRuntime.Initialize(Clans)`。重复调用无效；必须在使用任何访问器之前完成初始化，否则访问器只能返回 `*Source` 回退源文。

`LocalizationRuntime` 按以下方式工作：

- 检查每个已注册 clan 是否在主程序集中有 `<AssemblyName>.Resources.<clan>.resources` 中性资源；缺失时记录一条错误，模组的其余生命周期继续执行。
- 通过 `GameLanguage.CurrentCulture()` 取得当前语言：游戏本地化管理器已初始化时读取 `LocalizationManager.CurrentLanguage`，否则读取 `Application.systemLanguage`，再映射为 BCP 47 标签。
- 调用 `LoadSatellite`：按 `<程序集目录>/<culture>/<AssemblyName>.resources.dll` 显式加载卫星程序集。Unity 的 Mono 按名称找不到模组目录下的卫星程序集，ResourceManager 会静默回退到中性资源；显式加载后按路径查找即可命中。
- 设置 `CliffResources.Culture = CultureInfo.GetCultureInfo(culture)`，让生成的访问器从当前语言的资源读取文本。
- 订阅 `LocalizationManager.OnSetLanguage`。事件触发时把新语言映射为 BCP 47 标签并调用 `SetCulture`，无需重新加载程序集。

`LocalizationClan.Render` 用于无参数条目，`LocalizationClan.Format` 用于带格式化参数的条目。两者在资源值为空时使用 `*Source` 回退文本；`Format` 使用 `string.Format(CultureInfo.InvariantCulture, template, arguments)` 格式化，占位符无效时返回未格式化的模板。

## 构建后校验

Release 构建默认执行 `eng/VerifyLocalization`。工具检查每个 `.cliff` 的文件头与路径一致、翻译集诊断无错误，并逐个语言读取中性资源与卫星程序集，比对资源键集合和文本值是否与 `.cliff` 文档一致，统计译文与源文不同的条目数。程序集目录中出现 `CliffFormat*.dll` 也会导致校验失败。工具的调用方式、退出码和排障方法见[构建、部署与校验](./build.md)。

CLIFF 是行式、上下文优先的本地化格式。字段语义、状态取值和编辑规则以 [cliff-format/cliff](https://github.com/cliff-format/cliff) 为准。

## 相关文档

- [架构总览](./architecture.md)
- [依赖系统与依赖提示界面](./dependencies.md)
- [构建、部署与校验](./build.md)
- [派生新模组](./deriving-a-mod.md)