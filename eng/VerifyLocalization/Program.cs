using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using CliffFormat;

namespace EfdModTemplate.VerifyLocalization;

/// <summary>
///     加载构建后的模组程序集与卫星程序集，按 loc 目录校验 RESX 本地化资源。
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        var options = Options.Parse(args);
        if (options is null)
        {
            return 2;
        }

        string assemblyPath = Path.GetFullPath(options.AssemblyPath);
        string localizationRoot = Path.GetFullPath(options.LocalizationRoot);
        if (!File.Exists(assemblyPath))
        {
            Console.Error.WriteLine($"Assembly not found: {assemblyPath}");
            return 2;
        }

        if (!Directory.Exists(localizationRoot))
        {
            Console.Error.WriteLine($"Localization directory not found: {localizationRoot}");
            return 2;
        }

        var files = Directory
            .EnumerateFiles(localizationRoot, "*.cliff", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
        if (files.Count == 0)
        {
            Console.Error.WriteLine($"No .cliff documents found under {localizationRoot}.");
            return 2;
        }

        bool failed = false;
        var documents = new List<CliffDocument>();
        foreach (string file in files)
        {
            try
            {
                CliffDocument document = Cliff.Load(file);
                documents.Add(document);
                CheckHeader(document, localizationRoot, options.SourceCulture, ref failed);
            }
            catch (Exception exception) when (exception is CliffFormatException or IOException)
            {
                Console.Error.WriteLine($"{Path.GetRelativePath(localizationRoot, file)}: {exception.Message}");
                failed = true;
            }
        }

        CheckTranslationSet(documents, ref failed);

        Assembly assembly;
        try
        {
            assembly = Assembly.LoadFrom(assemblyPath);
        }
        catch (Exception exception) when (exception is IOException or BadImageFormatException)
        {
            Console.Error.WriteLine($"Cannot load assembly: {exception.Message}");
            return 2;
        }

        string assemblyDirectory = Path.GetDirectoryName(assemblyPath) ?? ".";
        foreach (string path in Directory.EnumerateFiles(assemblyDirectory, "CliffFormat*.dll"))
        {
            Console.Error.WriteLine($"CliffFormat runtime library must not be deployed: {Path.GetFileName(path)}");
            failed = true;
        }

        string assemblyName = assembly.GetName().Name ?? Path.GetFileNameWithoutExtension(assemblyPath);
        string resourcePrefix = string.IsNullOrWhiteSpace(options.ResourcePrefix)
            ? assemblyName + ".Resources"
            : options.ResourcePrefix;

        CheckResources(
            localizationRoot,
            documents,
            assembly,
            assemblyDirectory,
            assemblyName,
            resourcePrefix,
            options.SourceCulture,
            ref failed);

        if (failed)
        {
            Console.Error.WriteLine("Localization verification failed.");
            return 1;
        }

        Console.WriteLine("Localization verification passed.");
        return 0;
    }

    private static void CheckHeader(CliffDocument document, string localizationRoot, string sourceCulture,
        ref bool failed)
    {
        string? relative = document.Path is null ? null : Path.GetRelativePath(localizationRoot, document.Path);
        string? culture = document.Path is null ? null : Path.GetFileName(Path.GetDirectoryName(document.Path));
        string? clan = document.Path is null ? null : Path.GetFileNameWithoutExtension(document.Path);
        if (relative is null || culture is null || clan is null)
        {
            return;
        }

        if (!string.Equals(document.Header.TargetLanguage, culture, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine(
                $"{relative}: target-language '{document.Header.TargetLanguage}' does not match directory '{culture}'.");
            failed = true;
        }

        if (!string.Equals(document.Header.Clan, clan, StringComparison.Ordinal))
        {
            Console.Error.WriteLine($"{relative}: clan '{document.Header.Clan}' does not match file name '{clan}'.");
            failed = true;
        }

        if (!string.Equals(document.Header.SourceLanguage, sourceCulture, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine(
                $"{relative}: source-language '{document.Header.SourceLanguage}' does not match '{sourceCulture}'.");
            failed = true;
        }
    }

    private static void CheckTranslationSet(IReadOnlyList<CliffDocument> documents, ref bool failed)
    {
        IReadOnlyList<CliffDiagnostic> diagnostics = Cliff.ValidateTranslationSet(
            documents,
            new CliffValidateOptions { CheckWidth = false });
        foreach (CliffDiagnostic diagnostic in diagnostics)
        {
            if (diagnostic.Severity == CliffSeverity.Error)
            {
                Console.Error.WriteLine($"error {diagnostic.Code}: {diagnostic.Message}");
                failed = true;
            }
        }
    }

    private static void CheckResources(
        string localizationRoot,
        IReadOnlyList<CliffDocument> documents,
        Assembly assembly,
        string assemblyDirectory,
        string assemblyName,
        string resourcePrefix,
        string sourceCulture,
        ref bool failed)
    {
        var cultures = Directory
            .EnumerateDirectories(localizationRoot)
            .Select(path => Path.GetFileName(path)!)
            .Where(name => !string.IsNullOrEmpty(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var sourceDocuments = documents
            .Where(document => string.Equals(document.Header.TargetLanguage, sourceCulture,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(document => document.Header.Clan, StringComparer.Ordinal)
            .ToList();
        if (sourceDocuments.Count == 0)
        {
            Console.Error.WriteLine($"No source CLIFF documents found for {sourceCulture}.");
            failed = true;
            return;
        }

        CliffTranslationSet translationSet = CliffTranslationSet.Create(documents);
        foreach (CliffDiagnostic diagnostic in translationSet.Diagnostics)
        {
            if (diagnostic.Severity == CliffSeverity.Error)
            {
                Console.Error.WriteLine($"translation set {diagnostic.Code}: {diagnostic.Message}");
                failed = true;
            }
        }

        foreach (CliffDocument source in sourceDocuments)
        {
            string clanName = source.Header.Clan;
            var units = translationSet.Units
                .Where(unit => string.Equals(unit.Clan, clanName, StringComparison.Ordinal))
                .ToDictionary(unit => unit.CanonicalId, StringComparer.Ordinal);
            var manager = new ResourceManager($"{resourcePrefix}.{clanName}", assembly);
            Console.WriteLine($"Clan: {clanName}");
            Console.WriteLine("Culture  Keys  Translated");
            foreach (string culture in cultures)
            {
                bool isSource = string.Equals(culture, sourceCulture, StringComparison.OrdinalIgnoreCase);
                string documentPath = Path.Combine(localizationRoot, culture, clanName + ".cliff");
                if (!File.Exists(documentPath))
                {
                    Console.Error.WriteLine($"  {culture}: missing {clanName}.cliff");
                    failed = true;
                    continue;
                }

                string satellitePath = Path.Combine(assemblyDirectory, culture, assemblyName + ".resources.dll");
                if (!isSource && !File.Exists(satellitePath))
                {
                    Console.Error.WriteLine($"  {culture}: missing {assemblyName}.resources.dll");
                    failed = true;
                }

                CultureInfo cultureInfo;
                try
                {
                    cultureInfo = CultureInfo.GetCultureInfo(culture);
                }
                catch (CultureNotFoundException)
                {
                    Console.Error.WriteLine($"  Skipping non-culture directory: {culture}");
                    failed = true;
                    continue;
                }

                ResourceSet? resourceSet;
                try
                {
                    resourceSet = manager.GetResourceSet(cultureInfo, true, isSource);
                }
                catch (Exception exception) when (
                    exception is MissingManifestResourceException or InvalidOperationException)
                {
                    Console.Error.WriteLine($"  {culture}: {exception.Message}");
                    failed = true;
                    continue;
                }

                if (resourceSet is null)
                {
                    Console.Error.WriteLine($"  {culture}: missing resource set for {resourcePrefix}.{clanName}");
                    failed = true;
                    continue;
                }

                var values = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (DictionaryEntry entry in resourceSet)
                {
                    if (entry.Key is string key)
                    {
                        values[key] = entry.Value as string ?? string.Empty;
                    }
                }

                foreach (string key in units.Keys)
                {
                    if (!values.ContainsKey(key))
                    {
                        Console.Error.WriteLine($"  {culture}: missing resource {key}");
                        failed = true;
                    }
                }

                foreach (string key in values.Keys)
                {
                    if (!units.ContainsKey(key))
                    {
                        Console.Error.WriteLine($"  {culture}: unexpected resource {key}");
                        failed = true;
                    }
                }

                int translated = 0;
                foreach ((string key, CliffTranslationUnit unit) in units)
                {
                    if (!values.TryGetValue(key, out string? value))
                    {
                        continue;
                    }

                    string expected = isSource
                        ? unit.Source
                        : unit.Targets.TryGetValue(culture, out string? target) && !string.IsNullOrEmpty(target)
                            ? target
                            : unit.Source;
                    if (!string.Equals(value, expected, StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine($"  {culture}: stale or missing value for {key}");
                        failed = true;
                    }

                    if (!isSource && !string.Equals(value, unit.Source, StringComparison.Ordinal))
                    {
                        translated++;
                    }
                }

                string translatedText = isSource ? "-" : translated.ToString(CultureInfo.InvariantCulture);
                Console.WriteLine($"{culture,-8} {units.Count,4} {translatedText,10}");
            }

            Console.WriteLine();
        }
    }

    private sealed class Options
    {
        public string AssemblyPath { get; init; } = string.Empty;

        public string LocalizationRoot { get; init; } = "loc";

        public string? ResourcePrefix { get; init; }

        public string SourceCulture { get; init; } = "zh-CN";

        public static Options? Parse(string[] args)
        {
            string? assembly = null;
            string localization = "loc";
            string? resourcePrefix = null;
            string sourceCulture = "zh-CN";
            for (int index = 0; index < args.Length; index++)
            {
                switch (args[index])
                {
                    case "--assembly":
                        if (!TryRead(args, ref index, out assembly))
                        {
                            return null;
                        }

                        break;
                    case "--localization":
                        if (!TryRead(args, ref index, out localization))
                        {
                            return null;
                        }

                        break;
                    case "--resource-prefix":
                        if (!TryRead(args, ref index, out resourcePrefix))
                        {
                            return null;
                        }

                        break;
                    case "--source-culture":
                        if (!TryRead(args, ref index, out sourceCulture))
                        {
                            return null;
                        }

                        break;
                    default:
                        Console.Error.WriteLine($"Unknown argument: {args[index]}");
                        PrintUsage();
                        return null;
                }
            }

            if (string.IsNullOrWhiteSpace(assembly))
            {
                PrintUsage();
                return null;
            }

            return new Options
            {
                AssemblyPath = assembly,
                LocalizationRoot = localization,
                ResourcePrefix = resourcePrefix,
                SourceCulture = sourceCulture
            };
        }

        private static bool TryRead(string[] args, ref int index, out string value)
        {
            if (index + 1 >= args.Length)
            {
                Console.Error.WriteLine($"Missing value for {args[index]}.");
                value = string.Empty;
                return false;
            }

            value = args[++index];
            return true;
        }

        private static void PrintUsage()
        {
            Console.Error.WriteLine(
                "Usage: EfdModTemplate.VerifyLocalization --assembly <path> " +
                "[--localization <dir>] [--resource-prefix <prefix>] [--source-culture <tag>]");
        }
    }
}