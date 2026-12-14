using EfdModTemplate.Localization;

namespace EfdModTemplate;

/// <summary>
///     本地化注册表：声明本模组使用的 CLIFF clan 并初始化本地化运行时。
/// </summary>
internal static class ModLocalization
{
    // 本地化 clan 注册表：每新增一个 clan，在 src/Localization/ 下添加访问类并在下面加一行。
    private static readonly LocalizationClan[] Clans =
    [
        Notices.Instance
    ];

    /// <summary>
    ///     初始化本地化运行时并跟随游戏语言切换；重复调用无效。
    /// </summary>
    internal static void Initialize()
    {
        LocalizationRuntime.Initialize(Clans);
    }
}
