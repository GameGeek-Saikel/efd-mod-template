using Duckov.Modding;
using UnityEngine;

namespace EfdModTemplate;

/// <summary>
///     模组入口：解析依赖并应用 patch，必选依赖缺失时自动停用。
/// </summary>
public sealed class ModBehaviour : Duckov.Modding.ModBehaviour
{
    // 模组在主菜单扫描阶段激活，Start 时依赖是否加载已确定。
    private void Start()
    {
        if (!ModDependency.Resolve())
        {
            ModManager.Instance?.DeactivateMod(info);
            return;
        }

        ModDependency.ApplyPatches();
    }

    /// <summary>
    ///     记录加载日志并初始化本地化。
    /// </summary>
    protected override void OnAfterSetup()
    {
        Debug.Log($"[EfdModTemplate] 加载完毕，版本号 {info.version}。");
        ModLocalization.Initialize();
    }

    /// <summary>
    ///     撤销本模组的 patch。
    /// </summary>
    protected override void OnBeforeDeactivate()
    {
        ModDependency.RemovePatches();
    }
}
