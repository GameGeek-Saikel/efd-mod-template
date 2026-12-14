namespace EfdModTemplate.Localization;

/// <summary>
///     <c>notices</c> clan 的 CLIFF 声明与运行期访问入口，对应 <c>loc/&lt;culture&gt;/notices.cliff</c>。
/// </summary>
/// <remarks>
///     <c>*Source</c> 常量及相关 CLIFF 特性供 <c>cliff-format sync</c> 写入 <c>loc/**/*.cliff</c>，
///     特性在 <c>CliffAuthoringAttributes.cs</c> 中本地声明，构建后的程序集不引用 CliffFormat.Authoring。
///     运行期访问器通过生成的 <see cref="CliffResources" /> 属性读取当前语言文本。
///     本地化资源不可用时，<c>*Source</c> 常量也作为回退源文。删除或重命名条目会在编译期报错。
/// </remarks>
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

    /// <summary>
    ///     依赖提示界面。
    /// </summary>
    [CliffGroup(Type = "sentence", Context = "启动时关于模组依赖的提示。")]
    internal static class Dependencies
    {
        // CLIFF 声明：cliff-format sync 读取以下常量与特性，写入 loc/<culture>/notices.cliff。

        [CliffMessage(
            Id = "window-title",
            Type = "sentence",
            Context = "依赖提示界面的标题。",
            MaxWidth = 40)]
        private const string WindowTitleSource = "前置依赖";

        [CliffMessage(
            Id = "summary",
            Type = "sentence",
            Emotions = ["serious", "urgent"],
            Context = "必选依赖缺失时显示；{0} 是缺失数量。",
            MaxWidth = 120)]
        private const string SummarySource = "缺少 {0} 个必选依赖，本模组已停用。";

        [CliffMessage(
            Id = "ready-summary",
            Type = "sentence",
            Emotions = ["serious"],
            Context = "必选依赖已全部启用、需要重启游戏时显示。",
            MaxWidth = 120)]
        private const string ReadySummarySource = "必选依赖已就绪，重启游戏后生效。";

        [CliffMessage(
            Id = "required-section",
            Type = "sentence",
            Context = "依赖提示界面中必选依赖分组的标题。",
            MaxWidth = 30)]
        private const string RequiredSectionSource = "必选依赖";

        [CliffMessage(
            Id = "required-hint",
            Type = "sentence",
            Context = "必选依赖分组下方的说明。",
            MaxWidth = 80)]
        private const string RequiredHintSource = "缺失时本模组无法加载，请先安装并启用。";

        [CliffMessage(
            Id = "optional-section",
            Type = "sentence",
            Context = "依赖提示界面中可选依赖分组的标题。",
            MaxWidth = 30)]
        private const string OptionalSectionSource = "可选依赖";

        [CliffMessage(
            Id = "optional-hint",
            Type = "sentence",
            Context = "可选依赖分组下方的说明。",
            MaxWidth = 80)]
        private const string OptionalHintSource = "缺失时相关功能不可用或体验不完整，建议安装。";

        [CliffMessage(
            Id = "status-loaded",
            Type = "sentence",
            Context = "依赖卡片右上角表示依赖已启用。",
            MaxWidth = 20)]
        private const string StatusLoadedSource = "已启用";

        [CliffMessage(
            Id = "status-missing",
            Type = "sentence",
            Context = "依赖卡片右上角表示依赖未安装。",
            MaxWidth = 20)]
        private const string StatusMissingSource = "未安装";

        [CliffMessage(
            Id = "status-disabled",
            Type = "sentence",
            Context = "依赖卡片右上角表示依赖已安装或已订阅但未启用。",
            MaxWidth = 20)]
        private const string StatusDisabledSource = "未启用";

        [CliffMessage(
            Id = "hint",
            Type = "sentence",
            Context = "依赖提示界面底部，说明点击卡片的行为以及需要重启。",
            MaxWidth = 160)]
        private const string HintSource = "点击未启用的卡片直接启用；点击未安装的卡片打开创意工坊或模组网页；完成后重启游戏。";

        [CliffMessage(
            Id = "close",
            Type = "sentence",
            Context = "依赖提示界面的关闭按钮。",
            MaxWidth = 20)]
        private const string CloseSource = "关闭";

        [CliffMessage(
            Id = "no-description",
            Type = "sentence",
            Context = "创意工坊条目没有可显示的描述时使用。",
            MaxWidth = 60)]
        private const string NoDescriptionSource = "该模组没有提供描述。";

        // 运行期访问器：使用生成的 CliffResources 读取当前语言文本，资源不可用时回退到 *Source 源文。

        /// <summary>
        ///     窗口标题。
        /// </summary>
        internal static string WindowTitle =>
            Render(CliffResources.Notices.Dependencies.WindowTitle, WindowTitleSource);

        /// <summary>
        ///     必选依赖全部启用、等待重启时的摘要。
        /// </summary>
        internal static string ReadySummary =>
            Render(CliffResources.Notices.Dependencies.ReadySummary, ReadySummarySource);

        /// <summary>
        ///     必选依赖分组标题。
        /// </summary>
        internal static string RequiredSection =>
            Render(CliffResources.Notices.Dependencies.RequiredSection, RequiredSectionSource);

        /// <summary>
        ///     必选依赖缺失时的说明。
        /// </summary>
        internal static string RequiredHint =>
            Render(CliffResources.Notices.Dependencies.RequiredHint, RequiredHintSource);

        /// <summary>
        ///     可选依赖分组标题。
        /// </summary>
        internal static string OptionalSection =>
            Render(CliffResources.Notices.Dependencies.OptionalSection, OptionalSectionSource);

        /// <summary>
        ///     可选依赖缺失时的说明。
        /// </summary>
        internal static string OptionalHint =>
            Render(CliffResources.Notices.Dependencies.OptionalHint, OptionalHintSource);

        /// <summary>
        ///     依赖已加载的状态标签。
        /// </summary>
        internal static string StatusLoaded =>
            Render(CliffResources.Notices.Dependencies.StatusLoaded, StatusLoadedSource);

        /// <summary>
        ///     依赖未安装的状态标签。
        /// </summary>
        internal static string StatusMissing =>
            Render(CliffResources.Notices.Dependencies.StatusMissing, StatusMissingSource);

        /// <summary>
        ///     依赖已安装但未启用时的状态标签。
        /// </summary>
        internal static string StatusDisabled =>
            Render(CliffResources.Notices.Dependencies.StatusDisabled, StatusDisabledSource);

        /// <summary>
        ///     依赖窗口底部的操作提示。
        /// </summary>
        internal static string Hint =>
            Render(CliffResources.Notices.Dependencies.Hint, HintSource);

        /// <summary>
        ///     关闭按钮的文字。
        /// </summary>
        internal static string Close =>
            Render(CliffResources.Notices.Dependencies.Close, CloseSource);

        /// <summary>
        ///     Steam 未返回描述时的占位文字。
        /// </summary>
        internal static string NoDescription =>
            Render(CliffResources.Notices.Dependencies.NoDescription, NoDescriptionSource);

        /// <summary>
        ///     窗口摘要，说明缺失数量与停用状态。
        /// </summary>
        /// <param name="missingCount">缺失的必选依赖数量。</param>
        /// <returns>格式化后的摘要文本。</returns>
        /// <remarks>
        ///     <c>{0}</c> 是缺失的必选依赖数量。
        /// </remarks>
        internal static string Summary(int missingCount)
        {
            return Format(CliffResources.Notices.Dependencies.Summary, SummarySource, missingCount);
        }
    }
}
