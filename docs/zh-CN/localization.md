# CLIFF 本地化

[English](../en-US/localization.md) · 简体中文 · [文档索引](./index.md)

模板以 CLIFF 作为唯一的本地化格式，不生成 RESX，也不生成卫星程序集。游戏原文语言是简体中文，因此 `zh-CN` 是源语言，`en-US`、`zh-TW`、`ja-JP`、`ko-KR`、`ru-RU`、`de-DE`、`fr-FR`、`es-ES`、`pt-BR` 是 9 种译文。[`loc/`](../../loc/) 下所有 `.cliff` 文件在构建时嵌入主程序集，运行期由 CliffFormat.I18n 按当前游戏语言解析。

## 数据流

1. **源文声明**：每个 clan 在 [`src/Localization/`](../../src/Localization/) 下有一个类，用 `[CliffCatalog]`、`[CliffGroup]` 和 `[CliffMessage]` 声明键、源文与元数据，同一类中的访问器读取运行期文本。
2. **同步文档**：构建前运行的 `SyncCliff` 目标执行 `dotnet tool restore` 和 `cliff-format sync`，把声明写入 `loc/<culture>/<clan>.cliff`。源语言文档与各目标语言文档一并生成或更新。
3. **嵌入程序集**：构建把 `loc/**/*.cliff` 作为 `EmbeddedResource` 编入主程序集，逻辑名为 `<RootNamespace>.Cliff.<culture>.<clan>.cliff`。同时，`CliffFormat.I18n.Generators` 根据声明生成内部类 `CliffKeys`。
4. **运行期加载**：`LocalizationRuntime.Initialize` 读取所有内嵌 `.cliff` 资源，建立 `CliffI18n` 目录，把每个 clan 绑定到自己的作用域，并订阅游戏语言切换事件。
5. **文本读取**：访问器用生成的 `CliffKeys` 常量和 `*Source` 回退源文调用 `Render` 或 `Format`，返回当前语言的文本。

一个条目的键由四段组成：`<namespace>.<clan>.<group>.<id>`。模板的 namespace 是 `efd-mod-template`。

## 声明源文

`notices` clan 位于 [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs)，是声明方式的参考实现。以下代码省略了其余条目：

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

遵循以下约定：

- [`LocalizationClan`](../../src/Localization/LocalizationClan.cs) 的子类名和 `[CliffCatalog]` 的第二个参数决定 clan 与文件名；第一个参数是 CLIFF namespace，必须与 `LocalizationRuntime.CliffNamespace` 一致。
- 继承 `LocalizationClan` 的类使用 `base("<clan>")` 注册 clan 名，并提供一个单例供 `ModLocalization.Clans` 引用。
- `[CliffMessage]` 的 `Id`、`Type`、`Emotions`、`Context`、`MaxWidth` 和 `*Source` 常量由 `cliff-format sync` 写入 `.cliff` 文档。`type`、`emotion`、`context` 与 `max-width` 是给翻译和工具使用的元数据，不参与运行期文本渲染。
- 访问器通过生成的 `CliffKeys.<Clan>.<Group>.<Id>` 常量读取条目；删除或重命名条目会让访问器在编译期报错。带格式化参数的条目使用 `Instance.Format(..., *Source, args)`，占位符写作 `{0}`、`{1}`。
- 访问器在目录未加载或条目不存在时返回对应的 `*Source` 常量，因此源文常量同时充当运行期回退文本。

`CliffKeys` 的生成配置在 [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) 中：访问器风格为 `keys`，类名为 `CliffKeys`，命名空间为 `$(RootNamespace).Localization`，可访问性为 `internal`。修改 `ModId` 或 `RootNamespace` 时，`CliffKeys` 的命名空间会自动跟随，源码中的引用也要同步更新。

## 新增 clan

`notices` clan 只放模组自身的加载信息、警告与提示，不放模组内容文本。物品名、武器描述、任务文本这类内容按主题另建 clan：

1. 在 [`src/Localization/`](../../src/Localization/) 下新建类，例如 `Items : LocalizationClan`。使用 `base("items")`，把 `[CliffCatalog]` 的第二个参数设为 `"items"`，namespace 保持 `efd-mod-template` 或改为你为模组设定的 namespace。
2. 在类中添加 `[CliffGroup]`、`[CliffMessage]`、`*Source` 常量和访问器。访问器的键使用生成的 `CliffKeys.Items.<Group>.<Id>`。
3. 在 [`src/ModLocalization.cs`](../../src/ModLocalization.cs) 的 `Clans` 数组中注册该类的单例，每个 clan 占一行。
4. 运行一次构建。`SyncCliff` 调用 `cliff-format sync`，为每个已配置语言创建 `loc/<culture>/items.cliff`。新文件中的源文与元数据来自 C# 声明，译文和翻译状态需要你填写。
5. 把译文写入各语言的 `target`，按 CLIFF 规范更新 `status` 和 `reviewer`。`source`、元数据和 `reference` 由 `cliff-format sync` 维护，不要手工修改。

每个 clan 在每个语言目录下对应一个 `.cliff` 文件，文件名必须等于 `[CliffCatalog]` 的 clan 名。文件头与目录不一致、翻译集存在错误或某个语言目录缺少 clan 文档时，构建后校验会失败，详见[构建、部署与校验](./build.md)。

## 新增语言

语言标签使用 BCP 47 格式。新增一种语言需要同时修改构建配置和运行期映射：

1. 在 [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) 的 `SyncCliff` 目标中，把标签加入 `_CliffTargetLanguage`。现有值为 `en-US;zh-TW;ja-JP;ko-KR;ru-RU;de-DE;fr-FR;es-ES;pt-BR`。
2. 在 [`src/Localization/GameLanguage.cs`](../../src/Localization/GameLanguage.cs) 的 `Cultures` 字典中，为新标签添加对应的 `SystemLanguage` 映射。只有游戏能够上报的语言才需要映射。
3. 运行构建。`cliff-format sync` 会为每个 clan 创建 `loc/<tag>/<clan>.cliff`，随后由译者填写 `target`。

无法映射的游戏语言会回退到 `GameLanguage.FallbackCulture`，即 `zh-CN`。源语言不包含在 `_CliffTargetLanguage` 中，它的文档始终位于 `loc/zh-CN/<clan>.cliff`。本模板把源语言固定为简体中文；如需更换源语言，要同时修改 `[CliffCatalog]` 的 `SourceLanguage`、`GameLanguage.FallbackCulture`、`GameLanguage` 映射、校验命令的 `--source-culture` 参数和相关构建配置。

## 运行期行为

`ModLocalization.Initialize()` 在 [`ModBehaviour.OnAfterSetup`](../../src/ModBehaviour.cs) 中调用一次，转交给 `LocalizationRuntime.Initialize(Clans)`。重复调用无效；必须在使用任何访问器之前完成初始化，否则访问器只能返回 `*Source` 回退源文。

`LocalizationRuntime` 按以下方式工作：

- 通过 `GameLanguage.CurrentCulture()` 取得当前语言：游戏本地化管理器已初始化时读取 `LocalizationManager.CurrentLanguage`，否则读取 `Application.systemLanguage`，再映射为 BCP 47 标签。
- 创建 `CliffI18n` 目录，设置当前 locale、回退 locale `zh-CN` 和 `CliffMissingBehavior.Key`。
- 遍历主程序集的所有清单资源，加载名称以 `.cliff` 结尾的资源；单个资源解析失败时记录错误并继续加载其余资源。没有找到任何 `.cliff` 资源时记录一条错误。
- 对每个已注册 clan 调用 `Bind`，用 `CliffNamespace` 和 clan 名取得 `CliffScope`。运行期查找使用的是 `LocalizationRuntime.CliffNamespace`，而不是 `.cliff` 文件头里的 namespace；两处值不一致时构建和校验可能通过，但运行期访问器会退回到源文。
- 订阅 `LocalizationManager.OnSetLanguage`。事件触发时把新语言映射为 BCP 47 标签并调用 `SetLocale`，无需重新加载程序集或探测卫星程序集。
- 初始化过程中出现的异常会被捕获并用 `Debug.LogException` 记录，模组的其余生命周期继续执行。

`LocalizationClan.Render` 用于无参数条目，`Format` 用于带 ICU 占位符的参数化条目。`Format` 把按位置传入的参数映射为名为 `"0"`、`"1"` 的命名参数后交给 CliffFormat 渲染；目录不可用时改用 `string.Format(CultureInfo.InvariantCulture, fallback, arguments)`。

## 构建后校验

Release 构建默认执行 `eng/VerifyLocalization`。工具检查每个 `.cliff` 的文件头与路径一致、翻译集诊断无错误、内嵌资源与磁盘文件完全一致、三个 CliffFormat 运行库与程序集位于同一目录，并逐个语言渲染所有源文键、统计译文与源文不同的条目数。工具的调用方式、退出码和排障方法见[构建、部署与校验](./build.md)。

CLIFF 是行式、上下文优先的本地化格式。字段语义、状态取值和编辑规则以 [cliff-format/cliff](https://github.com/cliff-format/cliff) 为准。

## 相关文档

- [架构总览](./architecture.md)
- [依赖系统与依赖提示界面](./dependencies.md)
- [构建、部署与校验](./build.md)
- [派生新模组](./deriving-a-mod.md)
