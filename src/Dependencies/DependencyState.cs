using System.Reflection;
using Duckov.Modding;
using UnityEngine;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     依赖的解析状态。
/// </summary>
internal enum DependencyStatus
{
    /// <summary>
    ///     没有找到对应的已安装模组。
    /// </summary>
    Missing,

    /// <summary>
    ///     模组已安装或已订阅，但当前未启用。
    /// </summary>
    Disabled,

    /// <summary>
    ///     依赖程序集已加载。
    /// </summary>
    Loaded
}

/// <summary>
///     一个依赖的运行时状态：程序集是否已加载，以及从 Steam 或本地模组获取的展示信息。
/// </summary>
internal sealed class DependencyState
{
    internal DependencyState(ModDependencyDefinition definition, Assembly assembly)
    {
        Definition = definition;
        Assembly = assembly;
        DisplayName = definition.DisplayName;
        Description = string.Empty;
        Status = assembly != null ? DependencyStatus.Loaded : DependencyStatus.Missing;
    }

    /// <summary>
    ///     该状态的依赖声明。
    /// </summary>
    internal ModDependencyDefinition Definition { get; }

    /// <summary>
    ///     已加载的依赖程序集；未加载时为 <see langword="null" />。
    /// </summary>
    internal Assembly Assembly { get; private set; }

    /// <summary>
    ///     依赖当前的解析状态。
    /// </summary>
    internal DependencyStatus Status { get; set; }

    /// <summary>
    ///     在 <c>ModManager</c> 中找到的已安装或已订阅的同名模组信息。
    /// </summary>
    internal ModInfo? InstalledMod { get; set; }

    /// <summary>
    ///     界面显示的依赖名称。
    /// </summary>
    internal string DisplayName { get; set; }

    /// <summary>
    ///     界面显示的依赖描述。
    /// </summary>
    internal string Description { get; set; }

    /// <summary>
    ///     界面显示的依赖预览图；没有时为 <see langword="null" />。
    /// </summary>
    internal Texture2D Preview { get; set; }

    /// <summary>
    ///     依赖在界面中被启用并加载出程序集后更新状态。
    /// </summary>
    /// <param name="assembly">新加载的程序集。</param>
    internal void MarkLoaded(Assembly assembly)
    {
        Assembly = assembly;
        Status = DependencyStatus.Loaded;
    }
}
