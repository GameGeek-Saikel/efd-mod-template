using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using SodaCraft.Localizations;
using UnityEngine;

namespace EfdModTemplate.Localization;

/// <summary>
///     RESX 本地化运行时：加载卫星程序集并跟随游戏语言切换。
/// </summary>
/// <remarks>
///     构建期把 <c>loc/**/*.cliff</c> 转成 RESX：源语言作为中性资源嵌入主程序集，
///     其他语言编译为卫星程序集。运行期只通过生成的 <see cref="CliffResources" /> 读取当前语言文本，
///     不依赖任何 CliffFormat 程序集；<c>type</c>、<c>emotion</c>、<c>context</c> 等元数据不进入程序集。
/// </remarks>
internal static class LocalizationRuntime
{
    private static string _culture = GameLanguage.FallbackCulture;
    private static bool _initialized;

    /// <summary>
    ///     检查已注册 clan 的资源、应用当前语言并监听语言切换；重复调用无效。
    /// </summary>
    /// <param name="clans">需要检查中性资源的 clan 访问类。</param>
    internal static void Initialize(IReadOnlyList<LocalizationClan> clans)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        VerifyClanResources(clans);
        SetCulture(GameLanguage.CurrentCulture());
        LocalizationManager.OnSetLanguage += OnSetLanguage;
        Debug.Log($"[EfdModTemplate] RESX 本地化已加载，当前语言 {_culture}。");
    }

    // 构建期把每个 clan 的 RESX 以 <AssemblyName>.Resources.<clan>.resources 嵌入主程序集。
    // 注册了却找不到中性资源通常是漏掉了 [CliffCatalog] 或 loc/ 下缺少源语言文档，启动时提示一次。
    private static void VerifyClanResources(IReadOnlyList<LocalizationClan> clans)
    {
        Assembly assembly = typeof(LocalizationRuntime).Assembly;
        string prefix = assembly.GetName().Name + ".Resources";
        var resources = new HashSet<string>(assembly.GetManifestResourceNames(), StringComparer.Ordinal);
        foreach (LocalizationClan clan in clans)
        {
            string resourceName = $"{prefix}.{clan.Name}.resources";
            if (!resources.Contains(resourceName))
            {
                Debug.LogError($"[EfdModTemplate] 找不到 clan '{clan.Name}' 的中性资源 {resourceName}。");
            }
        }
    }

    private static void SetCulture(string culture)
    {
        _culture = culture;
        LoadSatellite(culture);
        CliffResources.Culture = CultureInfo.GetCultureInfo(culture);
    }

    // Unity 的 Mono 按名称找不到模组目录下 <culture>/ 里的卫星程序集，ResourceManager 随即静默
    // 回退到中性资源，表现为只有第一种语言生效。切换前按路径显式加载一次，后续查找即可命中。
    private static void LoadSatellite(string culture)
    {
        Assembly assembly = typeof(LocalizationRuntime).Assembly;
        string directory = Path.GetDirectoryName(assembly.Location);
        if (string.IsNullOrEmpty(directory))
        {
            return;
        }

        string path = Path.Combine(directory, culture, assembly.GetName().Name + ".resources.dll");
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            Assembly.LoadFrom(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[EfdModTemplate] 无法加载 {culture} 的卫星程序集：{e.Message}");
        }
    }

    private static void OnSetLanguage(SystemLanguage language)
    {
        SetCulture(GameLanguage.ToCulture(language));
    }
}
