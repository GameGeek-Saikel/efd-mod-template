using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using EfdModTemplate.Dependencies;
using HarmonyLib;
using UnityEngine;

namespace EfdModTemplate.Patching;

/// <summary>
///     Harmony patch 宿主：Harmony 程序集已加载时应用或撤销本模组的全部 patch。
/// </summary>
internal static class HarmonyPatchHost
{
    /// <summary>
    ///     HarmonyLib 提供的程序集名，依赖声明与 patch 宿主共用。
    /// </summary>
    internal const string AssemblyName = "0Harmony";

    private const string HarmonyId = "EfdModTemplate.patches";

    private static bool _patchesApplied;

    /// <summary>
    ///     应用本模组的 patch；Harmony 未加载时不执行。
    /// </summary>
    /// <param name="resolution">本次依赖解析结果。</param>
    internal static void Apply(DependencyResolution resolution)
    {
        if (_patchesApplied || !resolution.TryGetAssembly(AssemblyName, out Assembly harmony))
        {
            return;
        }

        try
        {
            int count = ApplyPatches();
            _patchesApplied = true;
            Debug.Log($"[EfdModTemplate] 依赖就绪，已应用 {count} 个 patch（Harmony {harmony.GetName().Version}）");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    /// <summary>
    ///     撤销本模组的 patch。
    /// </summary>
    internal static void Remove()
    {
        if (!_patchesApplied)
        {
            return;
        }

        try
        {
            RemovePatches();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return;
        }

        _patchesApplied = false;
        Debug.Log("[EfdModTemplate] 已撤销全部 patch");
    }

    // 以下方法体引用 Harmony 类型，只有确认 0Harmony 已加载后才会被调用并 JIT。
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ApplyPatches()
    {
        var harmony = new Harmony(HarmonyId);
        harmony.PatchAll(typeof(HarmonyPatchHost).Assembly);
        return harmony.GetPatchedMethods().Count();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RemovePatches()
    {
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
    }
}
