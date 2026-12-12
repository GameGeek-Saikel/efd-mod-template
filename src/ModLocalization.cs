using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using EfdModTemplate.Localization;
using SodaCraft.Localizations;
using UnityEngine;

namespace EfdModTemplate;

/// <summary>
///     把游戏语言映射为 BCP 47 标签，并驱动构建期生成的 RESX 强类型访问器。
/// </summary>
/// <remarks>
///     运行时只读取字符串。type、emotion、context 等 CLIFF 元数据只服务译者和 AI，
///     不进入 RESX，也不进入程序集。
/// </remarks>
internal static class ModLocalization
{
    // 与 EfdModTemplate.csproj 的 NeutralLanguage 一致：中性资源是 zh-CN。
    private const string FallbackLanguage = "zh-CN";

    // 游戏 StreamingAssets/Localization 下的十种语言与 BCP 47 标签的对应关系。
    private static readonly Dictionary<SystemLanguage, string> Cultures = new()
    {
        [SystemLanguage.English] = "en-US",
        [SystemLanguage.ChineseSimplified] = "zh-CN",
        [SystemLanguage.ChineseTraditional] = "zh-TW",
        [SystemLanguage.Japanese] = "ja-JP",
        [SystemLanguage.Korean] = "ko-KR",
        [SystemLanguage.Russian] = "ru-RU",
        [SystemLanguage.German] = "de-DE",
        [SystemLanguage.French] = "fr-FR",
        [SystemLanguage.Spanish] = "es-ES",
        [SystemLanguage.Portuguese] = "pt-BR"
    };

    private static bool _initialized;

    /// <summary>
    ///     当前语言标签，例如 zh-CN。
    /// </summary>
    private static string Culture { get; set; } = FallbackLanguage;

    /// <summary>
    ///     记录当前语言并监听语言切换；重复调用无效。
    /// </summary>
    internal static void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        SetCulture(CurrentCulture());
        LocalizationManager.OnSetLanguage += OnSetLanguage;
        Debug.Log($"[EfdModTemplate] RESX 本地化已加载，当前语言 {Culture}。");
    }

    /// <summary>
    ///     返回当前语言的缺失依赖提示。
    /// </summary>
    /// <param name="dependencies">逐行列出依赖名的文本。</param>
    /// <returns>格式化后的提示文本；占位符无效时返回未格式化的模板。</returns>
    internal static string MissingDependency(string dependencies)
    {
        string template = CliffResources.Notices.Dependencies.MissingDependency;
        try
        {
            return string.Format(template, dependencies);
        }
        catch (FormatException e)
        {
            Debug.LogException(e);
            return template;
        }
    }

    // 访问器由 CliffFormat.I18n.Generators 在构建期生成；
    // 切换语言时只需更新它使用的 CultureInfo。
    private static void SetCulture(string culture)
    {
        Culture = culture;
        LoadSatellite(culture);
        CliffResources.Culture = CultureInfo.GetCultureInfo(culture);
    }

    // Unity 的 Mono 按名称找不到模组目录下 <culture>/ 里的卫星程序集，ResourceManager 随即静默
    // 回退到中性资源，表现为只有第一种语言生效。切换前按路径显式加载一次，后续查找即可命中。
    private static void LoadSatellite(string culture)
    {
        Assembly assembly = typeof(ModLocalization).Assembly;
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
        SetCulture(ToCulture(language));
    }

    private static string CurrentCulture()
    {
        SystemLanguage language = LocalizationManager.Initialized
            ? LocalizationManager.CurrentLanguage
            : Application.systemLanguage;
        return ToCulture(language);
    }

    private static string ToCulture(SystemLanguage language)
    {
        return Cultures.GetValueOrDefault(language, FallbackLanguage);
    }
}
