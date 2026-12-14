using System.Globalization;
using System.Reflection;
using System.Text;
using CliffFormat;
using CliffFormat.I18n;

namespace EfdModTemplate.VerifyLocalization;

/// <summary>
///     加载构建后的模组程序集，校验 CLIFF 翻译集、内嵌资源与运行时回退。
/// </summary>
internal static class Program
{
    private static readonly string[] RuntimeLibraries = ["CliffFormat.dll", "CliffFormat.I18n.dll", "CliffFormat.Authoring.dll"];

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
        foreach (string library in RuntimeLibraries)
        {
            if (!File.Exists(Path.Combine(assemblyDirectory, library)))
            {
                Console.Error.WriteLine($"Missing runtime library next to assembly: {library}");
                failed = true;
            }
        }

        var embedded = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in assembly.GetManifestResourceNames())
        {
            if (!name.EndsWith(".cliff", StringComparison.Ordinal))
            {
                continue;
            }

            using Stream stream = assembly.GetManifestResourceStream(name) ??
                                  throw new InvalidOperationException($"Missing stream for {name}.");
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            embedded[name] = reader.ReadToEnd();
        }

        CheckEmbeddedResources(localizationRoot, files, embedded, ref failed);
        CheckCultures(localizationRoot, files, embedded, options.SourceCulture, ref failed);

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

    private static void CheckEmbeddedResources(
        string localizationRoot,
        IReadOnlyList<string> files,
        IReadOnlyDictionary<string, string> embedded,
        ref bool failed)
    {
        var matched = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in files)
        {
            string relative = Path.GetRelativePath(localizationRoot, file).Replace('\\', '/').Replace('/', '.');
            string suffix = "." + relative;
            string? resourceName = embedded.Keys
                .Where(name => name.EndsWith(suffix, StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)
                .FirstOrDefault();
            if (resourceName is null)
            {
                Console.Error.WriteLine($"Missing embedded CLIFF resource for {relative}.");
                failed = true;
                continue;
            }

            matched.Add(resourceName);
            string fileText = File.ReadAllText(file);
            if (!string.Equals(fileText, embedded[resourceName], StringComparison.Ordinal))
            {
                Console.Error.WriteLine($"Embedded CLIFF resource is stale for {relative}.");
                failed = true;
            }
        }

        foreach (string resourceName in embedded.Keys.OrderBy(name => name, StringComparer.Ordinal))
        {
            if (!matched.Contains(resourceName))
            {
                Console.Error.WriteLine($"Unexpected embedded CLIFF resource: {resourceName}");
                failed = true;
            }
        }
    }

    private static void CheckCultures(
        string localizationRoot,
        IReadOnlyList<string> files,
        IReadOnlyDictionary<string, string> embedded,
        string sourceCulture,
        ref bool failed)
    {
        var cultures = Directory
            .EnumerateDirectories(localizationRoot)
            .Select(path => Path.GetFileName(path)!)
            .Where(name => !string.IsNullOrEmpty(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var sourceDocuments = new List<CliffDocument>();
        foreach (string file in files)
        {
            string? culture = Path.GetFileName(Path.GetDirectoryName(file));
            if (!string.Equals(culture, sourceCulture, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                sourceDocuments.Add(Cliff.Load(file));
            }
            catch (Exception exception) when (exception is CliffFormatException or IOException)
            {
                Console.Error.WriteLine($"{Path.GetRelativePath(localizationRoot, file)}: {exception.Message}");
                failed = true;
            }
        }

        if (sourceDocuments.Count == 0)
        {
            Console.Error.WriteLine($"No source CLIFF documents found for {sourceCulture}.");
            failed = true;
            return;
        }

        var catalog = CliffI18n.Create(new CliffI18nOptions
        {
            Locale = sourceCulture, FallbackLocale = sourceCulture, Missing = CliffMissingBehavior.Throw
        });
        foreach (string text in embedded.Values)
        {
            try
            {
                catalog.Add(text);
            }
            catch (Exception exception) when (exception is CliffFormatException or CliffI18nException)
            {
                Console.Error.WriteLine($"Cannot parse embedded CLIFF resource: {exception.Message}");
                failed = true;
            }
        }

        foreach (CliffDocument source in sourceDocuments.OrderBy(document => document.Header.Clan,
                     StringComparer.Ordinal))
        {
            string clanName = source.Header.Clan;
            Console.WriteLine($"Clan: {clanName}");
            Console.WriteLine("Culture  Keys  Translated");
            foreach (string culture in cultures)
            {
                bool isSource = string.Equals(culture, sourceCulture, StringComparison.OrdinalIgnoreCase);
                if (!File.Exists(Path.Combine(localizationRoot, culture, clanName + ".cliff")))
                {
                    Console.Error.WriteLine($"  {culture}: missing {clanName}.cliff");
                    failed = true;
                    continue;
                }

                catalog.SetLocale(culture);
                int keys = 0;
                int translated = 0;
                foreach (CliffGroup group in source.Groups)
                {
                    CliffScope scope = catalog.Scope(source.Header.Namespace, clanName, group.Path);
                    foreach (CliffEntry entry in group.Entries)
                    {
                        keys++;
                        try
                        {
                            string value = scope.Render(entry.Id);
                            if (string.IsNullOrEmpty(value))
                            {
                                Console.Error.WriteLine($"  {culture}: empty value for {entry.Id}");
                                failed = true;
                                continue;
                            }

                            if (!isSource && !string.Equals(value, entry.Source, StringComparison.Ordinal))
                            {
                                translated++;
                            }
                        }
                        catch (CliffI18nException exception)
                        {
                            Console.Error.WriteLine($"  {culture}: missing {entry.Id}: {exception.Message}");
                            failed = true;
                        }
                    }
                }

                string translatedText = isSource ? "-" : translated.ToString(CultureInfo.InvariantCulture);
                Console.WriteLine($"{culture,-8} {keys,4} {translatedText,10}");
            }

            Console.WriteLine();
        }

        foreach (CliffI18nDiagnostic diagnostic in catalog.Diagnostics())
        {
            if (diagnostic.Severity == CliffSeverity.Error)
            {
                Console.Error.WriteLine($"runtime {diagnostic.Code}: {diagnostic.Message}");
                failed = true;
            }
        }
    }

    private sealed class Options
    {
        public string AssemblyPath { get; init; } = string.Empty;

        public string LocalizationRoot { get; init; } = "loc";

        public string SourceCulture { get; init; } = "zh-CN";

        public static Options? Parse(string[] args)
        {
            string? assembly = null;
            string localization = "loc";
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
                AssemblyPath = assembly, LocalizationRoot = localization, SourceCulture = sourceCulture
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
                "[--localization <dir>] [--source-culture <tag>]");
        }
    }
}
