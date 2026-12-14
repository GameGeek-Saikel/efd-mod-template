using System;

namespace EfdModTemplate.Localization;

// CLIFF 声明特性只在构建期供 cliff-format sync 扫描，运行期不会读取。
// 这些特性由本文件声明，模组程序集因此不引用 CliffFormat.Authoring 程序集。
// 属性值由特性语法写入编译元数据，供 cliff-format 工具识别声明；C# 代码不会读取这些访问器。
// ReSharper disable UnusedAutoPropertyAccessor.Global
/// <summary>
///     标记一个 CLIFF clan 的声明类。特性值由 <c>cliff-format sync</c> 读取，不参与运行期本地化。
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class CliffCatalogAttribute(string @namespace, string clan) : Attribute
{
    /// <summary>
    ///     CLIFF namespace。
    /// </summary>
    public string Namespace { get; } = @namespace;

    /// <summary>
    ///     CLIFF clan 名，与 <c>loc/&lt;culture&gt;/&lt;clan&gt;.cliff</c> 的文件名一致。
    /// </summary>
    public string Clan { get; } = clan;

    /// <summary>
    ///     源语言标签。模板固定使用 <c>zh-CN</c>。
    /// </summary>
    public string SourceLanguage { get; set; } = "zh-CN";

    /// <summary>
    ///     未指定 <c>type</c> 时使用的默认类型标签。
    /// </summary>
    public string DefaultType { get; set; } = "sentence";

    /// <summary>
    ///     clan 的短标题。
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    ///     面向译者的 clan 说明。
    /// </summary>
    public string Info { get; set; }

    /// <summary>
    ///     译名与文风约定。
    /// </summary>
    public string Standard { get; set; }

    /// <summary>
    ///     依赖的术语表或参考文档路径。
    /// </summary>
    public string[] Dependencies { get; set; }
}

/// <summary>
///     标记一个 CLIFF 分组类，覆盖由类名和 XML 注释推导的分组元数据。
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class CliffGroupAttribute : Attribute
{
    /// <summary>
    ///     点分分组路径；省略时按类名转换为 kebab-case。
    /// </summary>
    public string Path { get; set; }

    /// <summary>
    ///     分组继承的类型标签。
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    ///     分组继承的译者上下文。
    /// </summary>
    public string Context { get; set; }

    /// <summary>
    ///     分组继承的最大显示宽度；<c>0</c> 表示不限制。
    /// </summary>
    public int MaxWidth { get; set; }

    /// <summary>
    ///     分组继承的情绪标签。
    /// </summary>
    public string[] Emotions { get; set; }
}

/// <summary>
///     把一个 <c>const string</c> 字段标记为 CLIFF 条目；字段值即源文，字段名转换为条目 ID。
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class CliffMessageAttribute : Attribute
{
    /// <summary>
    ///     显式条目 ID；省略时按字段名转换为 kebab-case。
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    ///     覆盖分组类型的类型标签。
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    ///     覆盖 XML 摘要的条目上下文。
    /// </summary>
    public string Context { get; set; }

    /// <summary>
    ///     最大显示宽度；<c>0</c> 表示不限制。
    /// </summary>
    public int MaxWidth { get; set; }

    /// <summary>
    ///     条目情绪标签。
    /// </summary>
    public string[] Emotions { get; set; }

    /// <summary>
    ///     最新的审校者标识。
    /// </summary>
    public string Reviewer { get; set; }
}
