using System.Collections.Generic;
using SodaCraft.Localizations;
using UnityEngine;

namespace EfdModTemplate.Localization;

/// <summary>
///     把游戏语言映射为 BCP 47 标签，并读取当前游戏语言。
/// </summary>
internal static class GameLanguage
{
    /// <summary>
    ///     游戏语言无法映射时使用的回退标签，与 CLIFF 源语言一致。
    /// </summary>
    internal const string FallbackCulture = "zh-CN";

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

    /// <summary>
    ///     返回当前游戏语言对应的 BCP 47 标签。
    /// </summary>
    /// <returns>当前游戏语言的 BCP 47 标签；无法识别时返回 <see cref="FallbackCulture" />。</returns>
    internal static string CurrentCulture()
    {
        SystemLanguage language = LocalizationManager.Initialized
            ? LocalizationManager.CurrentLanguage
            : Application.systemLanguage;
        return ToCulture(language);
    }

    /// <summary>
    ///     把 Unity 语言枚举转换为 BCP 47 标签。
    /// </summary>
    /// <param name="language">Unity 语言枚举。</param>
    /// <returns>对应的 BCP 47 标签；无法识别时返回 <see cref="FallbackCulture" />。</returns>
    internal static string ToCulture(SystemLanguage language)
    {
        return Cultures.GetValueOrDefault(language, FallbackCulture);
    }
}
