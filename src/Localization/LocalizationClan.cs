using System;
using System.Globalization;

namespace EfdModTemplate.Localization;

/// <summary>
///     一个本地化 clan 的强类型访问器基类，集中提供资源回退与格式化。
/// </summary>
/// <remarks>
///     每个 <c>loc/&lt;culture&gt;/&lt;clan&gt;.cliff</c> 对应一个子类，子类集中提供该 clan
///     全部条目的强类型访问器；构建期生成的 <see cref="CliffResources" /> 提供本地化值，
///     在 <see cref="ModLocalization" /> 中注册其单例后即可随游戏语言切换。
/// </remarks>
internal abstract class LocalizationClan(string clan)
{
    /// <summary>
    ///     clan 名称，与 <c>[CliffCatalog]</c> 的第二个参数和 <c>.cliff</c> 文件名一致。
    /// </summary>
    internal string Name { get; } = clan;

    /// <summary>
    ///     返回不带格式化参数的条目文本。
    /// </summary>
    /// <param name="value">生成的 RESX 访问器读取到的文本。</param>
    /// <param name="fallback">资源缺失或为空时使用的源文。</param>
    /// <returns>当前语言的文本；本地化不可用时返回 <paramref name="fallback" />。</returns>
    protected static string Render(string value, string fallback)
    {
        return string.IsNullOrEmpty(value) ? fallback : value;
    }

    /// <summary>
    ///     格式带占位符的条目，参数按顺序绑定到 <c>{0}</c>、<c>{1}</c> 等占位符。
    /// </summary>
    /// <param name="value">生成的 RESX 访问器读取到的文本。</param>
    /// <param name="fallback">资源缺失或为空时使用的源文模板。</param>
    /// <param name="arguments">按位置对应的格式化参数。</param>
    /// <returns>当前语言格式化后的文本。</returns>
    protected static string Format(string value, string fallback, params object[] arguments)
    {
        string template = Render(value, fallback);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, arguments);
        }
        catch (FormatException)
        {
            return template;
        }
    }
}
