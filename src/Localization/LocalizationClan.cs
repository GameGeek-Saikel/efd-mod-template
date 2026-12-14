using System.Collections.Generic;
using System.Globalization;
using CliffFormat.I18n;

namespace EfdModTemplate.Localization;

/// <summary>
///     把一个 CLIFF clan 文档绑定到当前语言。
/// </summary>
/// <remarks>
///     每个 <c>loc/&lt;culture&gt;/&lt;clan&gt;.cliff</c> 对应一个子类，子类集中提供该 clan
///     全部条目的强类型访问器；在 <see cref="ModLocalization" /> 中注册其单例后即可随游戏语言切换。
/// </remarks>
internal abstract class LocalizationClan
{
    private readonly string _clan;
    private CliffScope _scope;

    protected LocalizationClan(string clan)
    {
        _clan = clan;
    }

    /// <summary>
    ///     将 clan 作用域绑定到运行时目录。
    /// </summary>
    /// <param name="catalog">已加载的 CLIFF 运行时目录。</param>
    internal void Bind(CliffI18n catalog)
    {
        _scope = catalog.Scope(LocalizationRuntime.CliffNamespace, _clan);
    }

    /// <summary>
    ///     渲染不带格式化参数的条目。
    /// </summary>
    /// <param name="entryId">CLIFF 条目的规范 ID。</param>
    /// <param name="fallback">本地化目录不可用或缺少该条目时使用的源文。</param>
    /// <returns>当前语言的文本；本地化不可用时返回 <paramref name="fallback" />。</returns>
    protected string Render(string entryId, string fallback)
    {
        return _scope == null || !_scope.Has(entryId) ? fallback : _scope.Render(entryId);
    }

    /// <summary>
    ///     渲染带 ICU 格式化参数的条目，参数按顺序绑定到 <c>{0}</c>、<c>{1}</c> 等占位符。
    /// </summary>
    /// <param name="entryId">CLIFF 条目的规范 ID。</param>
    /// <param name="fallback">本地化目录不可用或缺少该条目时使用的源文模板。</param>
    /// <param name="arguments">按位置对应的格式化参数。</param>
    /// <returns>当前语言格式化后的文本。</returns>
    protected string Format(string entryId, string fallback, params object[] arguments)
    {
        if (_scope == null || !_scope.Has(entryId))
        {
            return string.Format(CultureInfo.InvariantCulture, fallback, arguments);
        }

        var parameters = new Dictionary<string, object>(arguments.Length);
        for (int index = 0; index < arguments.Length; index++)
        {
            parameters[index.ToString(CultureInfo.InvariantCulture)] = arguments[index];
        }

        return _scope.Render(entryId, parameters);
    }
}
