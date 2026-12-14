using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CliffFormat.I18n;
using SodaCraft.Localizations;
using UnityEngine;

namespace EfdModTemplate.Localization;

/// <summary>
///     CLIFF 本地化运行时：加载内嵌 clan 文档，绑定访问类并跟随游戏语言切换。
/// </summary>
/// <remarks>
///     运行时用 <c>CliffFormat.I18n</c> 直接解析内嵌的 <c>loc/**/*.cliff</c>；
///     <c>type</c>、<c>emotion</c>、<c>context</c> 等元数据只出现在 CLIFF 文档中，不参与文本渲染。
/// </remarks>
internal static class LocalizationRuntime
{
    /// <summary>
    ///     CLIFF 文档的 namespace，与 <c>src/Localization</c> 的 <c>[CliffCatalog]</c> 声明一致。
    /// </summary>
    internal const string CliffNamespace = "efd-mod-template";

    private static CliffI18n _catalog;
    private static string _culture = GameLanguage.FallbackCulture;
    private static bool _initialized;

    /// <summary>
    ///     读取当前语言、加载内嵌 CLIFF 文档、绑定 clan 并监听语言切换；重复调用无效。
    /// </summary>
    /// <param name="clans">需要绑定的 clan 访问类。</param>
    internal static void Initialize(IReadOnlyList<LocalizationClan> clans)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _culture = GameLanguage.CurrentCulture();
        try
        {
            _catalog = CreateCatalog(_culture);
            foreach (LocalizationClan clan in clans)
            {
                clan.Bind(_catalog);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }

        LocalizationManager.OnSetLanguage += OnSetLanguage;
        Debug.Log($"[EfdModTemplate] CLIFF 本地化已加载，当前语言 {_culture}。");
    }

    private static CliffI18n CreateCatalog(string culture)
    {
        var catalog = CliffI18n.Create(new CliffI18nOptions
        {
            Locale = culture, FallbackLocale = GameLanguage.FallbackCulture, Missing = CliffMissingBehavior.Key
        });

        Assembly assembly = typeof(LocalizationRuntime).Assembly;
        int count = 0;
        foreach (string resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.EndsWith(".cliff", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                using Stream stream = assembly.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    continue;
                }

                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                catalog.Add(reader.ReadToEnd());
                count++;
            }
            catch (Exception e)
            {
                Debug.LogError($"[EfdModTemplate] 无法加载内嵌 CLIFF 资源 {resourceName}：{e.Message}");
            }
        }

        if (count == 0)
        {
            Debug.LogError("[EfdModTemplate] 没有找到内嵌的 CLIFF 本地化资源。");
        }

        return catalog;
    }

    private static void OnSetLanguage(SystemLanguage language)
    {
        _culture = GameLanguage.ToCulture(language);
        _catalog?.SetLocale(_culture);
    }
}
