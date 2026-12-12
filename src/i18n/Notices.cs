using CliffFormat.Authoring;

namespace EfdModTemplate;

/// <summary>
///     声明模组自身的提示文本：加载信息、警告与通知。
/// </summary>
/// <remarks>
///     此 clan 只放模组骨架的提示语，不放模组内容的字符串。物品名、武器描述这类内容字符串
///     按主题另建 clan，每个 clan 对应 loc/ 下的一个 .cliff 文件。
///     声明文件不参与编译，CliffFormat.Authoring 仅供 IDE 解析特性。
/// </remarks>
[CliffCatalog(
    "efd-mod-template",
    "notices",
    SourceLanguage = "zh-CN",
    DefaultType = "sentence",
    Title = "模组提示",
    Info = "模组自身的信息、警告与提示；模组内容的字符串放到各自的 clan。",
    Standard = "沿用游戏内的 UI 术语；标签保持简短直接。")]
internal static class Notices
{
    /// <summary>
    ///     依赖相关的提示。
    /// </summary>
    [CliffGroup(Type = "sentence", Context = "启动时关于模组依赖的提示。")]
    internal static class Dependencies
    {
        /// <summary>
        ///     列出缺失的依赖并提示玩家安装。
        /// </summary>
        /// <remarks>
        ///     生成键为 efd-mod-template.notices.dependencies.missing-dependency；
        ///     代码中使用 CliffResources.Notices.Dependencies.MissingDependency。
        ///     {0} 是换行分隔的依赖显示名列表。
        /// </remarks>
        [CliffMessage(
            Type = "sentence",
            Emotions = new[] { "serious", "urgent" },
            Context = "必选依赖缺失时显示；{0} 是换行分隔的依赖显示名列表。",
            MaxWidth = 120)]
        public const string MissingDependency =
            "缺少必选依赖：\n{0}\n请在创意工坊订阅并启用后重启游戏。";
    }
}
