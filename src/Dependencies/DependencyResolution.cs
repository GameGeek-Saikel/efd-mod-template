using System;
using System.Collections.Generic;
using System.Reflection;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     一次依赖解析的结果。
/// </summary>
internal sealed class DependencyResolution
{
    internal DependencyResolution(IReadOnlyList<DependencyState> states, int missingRequiredCount)
    {
        States = states;
        MissingRequiredCount = missingRequiredCount;
    }

    internal IReadOnlyList<DependencyState> States { get; }

    private int MissingRequiredCount { get; }

    internal bool RequiredSatisfied => MissingRequiredCount == 0;

    /// <summary>
    ///     按依赖声明中的程序集名查找已加载的程序集。
    /// </summary>
    /// <param name="assemblyName">依赖声明中的程序集名。</param>
    /// <param name="assembly">找到且已加载的程序集；否则为 <see langword="null" />。</param>
    /// <returns>依赖程序集已加载时为 <see langword="true" />。</returns>
    internal bool TryGetAssembly(string assemblyName, out Assembly assembly)
    {
        foreach (DependencyState state in States)
        {
            if (string.Equals(state.Definition.AssemblyName, assemblyName, StringComparison.Ordinal))
            {
                assembly = state.Assembly;
                return assembly != null;
            }
        }

        assembly = null;
        return false;
    }
}
