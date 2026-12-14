using EfdModTemplate.Dependencies;
using EfdModTemplate.Patching;

namespace EfdModTemplate;

/// <summary>
///     依赖注册表：声明本模组的依赖并解析其状态。
/// </summary>
internal static class ModDependency
{
    // 依赖清单。WorkshopId 用于在 Steam 创意工坊中定位提供该依赖的模组；
    // 不在创意工坊的依赖把 WorkshopId 填 0，并用 webUrl 指向 Nexus Mods、CurseForge 等模组网页。
    // 每新增一个依赖，在下面加一行即可。
    private static readonly ModDependencyDefinition[] Definitions =
    [
        new(HarmonyPatchHost.AssemblyName, "HarmonyLib", 3589088839UL, true),
        new("JmcModLib", "JmcModLib", 3613297900UL, false),
        // 外部网页链接示例：未上传到创意工坊的依赖，点击卡片由浏览器打开该链接。
        new("ExternalLinkExample", "Nexus Mods 示例", 0UL, false, "https://www.nexusmods.com/escapefromduckov/mods/84")
    ];

    /// <summary>
    ///     解析全部依赖。
    /// </summary>
    /// <returns>依赖状态；必选依赖缺失时窗口应显示该结果。</returns>
    internal static DependencyResolution Resolve()
    {
        return DependencyResolver.Resolve(Definitions);
    }
}
