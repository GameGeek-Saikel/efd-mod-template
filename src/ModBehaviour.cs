using Duckov.Modding;
using EfdModTemplate.Dependencies;
using EfdModTemplate.Patching;
using UnityEngine;

namespace EfdModTemplate;

/// <summary>
///     模组入口：编排本地化、依赖解析、依赖提示界面与 Harmony patch。
/// </summary>
public sealed class ModBehaviour : Duckov.Modding.ModBehaviour
{
    // 模组在主菜单扫描阶段激活，Start 时依赖是否加载已确定。
    // 必选依赖缺失时停用本模组，避免模组菜单仍把它记为已启用；界面中启用全部必选依赖后由依赖窗口重新启用。
    private void Start()
    {
        DependencyResolution resolution = ModDependency.Resolve();
        if (!resolution.RequiredSatisfied)
        {
            DependencyWindow.Show(resolution, info);
            ModManager.Instance?.DeactivateMod(info);
            return;
        }

        HarmonyPatchHost.Apply(resolution);
    }

    /// <summary>
    ///     初始化本地化并记录加载日志。
    /// </summary>
    protected override void OnAfterSetup()
    {
        ModLocalization.Initialize();
        Debug.Log($"[EfdModTemplate] 加载完毕，版本号 {info.version}。");
    }

    /// <summary>
    ///     撤销本模组的 patch。
    /// </summary>
    protected override void OnBeforeDeactivate()
    {
        HarmonyPatchHost.Remove();
    }
}
