using System;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     描述一个模组依赖，以及提供该依赖的 Steam 创意工坊条目或外部模组网页。
/// </summary>
internal sealed class ModDependencyDefinition
{
    /// <summary>
    ///     创建依赖声明。
    /// </summary>
    /// <param name="assemblyName">用于判断依赖是否已加载的程序集名。</param>
    /// <param name="displayName">Steam 元数据就绪前显示的后备名称。</param>
    /// <param name="workshopId">Steam 创意工坊的 published file ID；不在工坊时填 0。</param>
    /// <param name="required">缺失时是否停用本模组。</param>
    /// <param name="webUrl">依赖未上传到创意工坊时打开的模组网页链接；未配置时为 <see langword="null" />。</param>
    /// <exception cref="ArgumentException">程序集名为空时抛出。</exception>
    internal ModDependencyDefinition(
        string assemblyName,
        string displayName,
        ulong workshopId,
        bool required,
        string webUrl = null)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            throw new ArgumentException("程序集名不能为空。", nameof(assemblyName));
        }

        AssemblyName = assemblyName;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? assemblyName : displayName;
        WorkshopId = workshopId;
        Required = required;
        WebUrl = string.IsNullOrWhiteSpace(webUrl) ? null : webUrl.Trim();
    }

    /// <summary>
    ///     用于判断依赖是否已加载的程序集名。
    /// </summary>
    internal string AssemblyName { get; }

    /// <summary>
    ///     Steam 元数据就绪前显示的后备名称。
    /// </summary>
    internal string DisplayName { get; }

    /// <summary>
    ///     Steam 创意工坊的 published file ID；不在工坊时为 0。
    /// </summary>
    internal ulong WorkshopId { get; }

    /// <summary>
    ///     缺失时是否停用本模组。
    /// </summary>
    internal bool Required { get; }

    /// <summary>
    ///     依赖未上传到 Steam 创意工坊时打开的模组网页链接。
    /// </summary>
    internal string WebUrl { get; }
}
