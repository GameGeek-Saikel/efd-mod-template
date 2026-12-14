using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Duckov.Modding;
using UnityEngine;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     根据依赖声明解析程序集加载状态与已安装模组信息。
/// </summary>
internal static class DependencyResolver
{
    /// <summary>
    ///     解析全部依赖。
    /// </summary>
    /// <param name="definitions">依赖声明清单。</param>
    /// <returns>依赖状态；必选依赖缺失时窗口应显示该结果。</returns>
    internal static DependencyResolution Resolve(IReadOnlyList<ModDependencyDefinition> definitions)
    {
        var states = new List<DependencyState>(definitions.Count);
        int missingRequired = 0;

        foreach (ModDependencyDefinition definition in definitions)
        {
            Assembly assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate =>
                    string.Equals(candidate.GetName().Name, definition.AssemblyName, StringComparison.Ordinal));
            var state = new DependencyState(definition, assembly);
            if (TryFindInstalledMod(definition, out ModInfo installed))
            {
                state.InstalledMod = installed;
            }

            if (assembly != null)
            {
                state.Status = DependencyStatus.Loaded;
                states.Add(state);
                continue;
            }

            // 已订阅或本地安装但未启用的模组，与完全没有安装的模组分开提示。
            bool disabled = state.InstalledMod.HasValue && !ModManager.IsModActive(state.InstalledMod.Value, out _);
            state.Status = disabled ? DependencyStatus.Disabled : DependencyStatus.Missing;
            states.Add(state);

            string reason = disabled ? "已安装但未启用" : "未安装";
            if (definition.Required)
            {
                missingRequired++;
                Debug.LogError($"[EfdModTemplate] 缺少必选依赖 {definition.DisplayName}（{reason}），本模组不会应用 patch。");
                continue;
            }

            Debug.LogWarning($"[EfdModTemplate] 可选依赖 {definition.DisplayName} {reason}，相关功能不可用。");
        }

        return new DependencyResolution(states, missingRequired);
    }

    // 在 ModManager 的扫描结果中查找依赖对应的已安装模组：优先按创意工坊 ID，其次按程序集名匹配本地模组。
    private static bool TryFindInstalledMod(ModDependencyDefinition definition, out ModInfo info)
    {
        if (definition.WorkshopId != 0)
        {
            foreach (ModInfo candidate in ModManager.modInfos)
            {
                if (candidate.publishedFileId == definition.WorkshopId)
                {
                    info = candidate;
                    return true;
                }
            }
        }

        foreach (ModInfo candidate in ModManager.modInfos)
        {
            if (string.Equals(candidate.name, definition.AssemblyName, StringComparison.Ordinal))
            {
                info = candidate;
                return true;
            }
        }

        info = default;
        return false;
    }
}
