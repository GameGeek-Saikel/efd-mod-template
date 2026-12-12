using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace EfdModTemplate.VerifyLocalization;

/// <summary>
///     加载构建后的模组程序集，按 loc 目录校验中性资源和卫星程序集。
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

        string assemblyName = assembly.GetName().Name
                              ?? Path.GetFileNameWithoutExtension(assemblyPath);
        string resourcePrefix = string.IsNullOrWhiteSpace(options.ResourcePrefix)
            ? assemblyName + ".Resources"
            : options.ResourcePrefix;
        string assemblyDirectory = Path.GetDirectoryName(assemblyPath) ?? ".";
        CultureInfo sourceCulture;
        try
        {
            sourceCulture = CultureInfo.GetCultureInfo(options.SourceCulture);
        }
        catch (CultureNotFoundException)
        {
            Console.Error.WriteLine($"Unknown source culture: {options.SourceCulture}");
            return 2;
        }

        string sourceDirectory = Path.Combine(localizationRoot, options.SourceCulture);
        if (!Directory.Exists(sourceDirectory))
        {
            Console.Error.WriteLine($"Source culture directory not found: {sourceDirectory}");
            return 2;
        }

        var clans = Directory
            .EnumerateFiles(sourceDirectory, "*.cliff")
            .Select(path => Path.GetFileNameWithoutExtension(path)!)
            .Where(name => !string.IsNullOrEmpty(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        if (clans.Count == 0)
        {
            Console.Error.WriteLine($"No .cliff documents found under {sourceDirectory}.");
            return 2;
        }

        var cultures = Directory
            .EnumerateDirectories(localizationRoot)
            .Select(path => Path.GetFileName(path)!)
            .Where(name => !string.IsNullOrEmpty(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        bool failed = false;

        foreach (string clan in clans)
        {
            Console.WriteLine($"Clan: {clan}");
            var manager = new ResourceManager($"{resourcePrefix}.{clan}", assembly);
            ResourceSet? neutralSet;
            try
            {
                neutralSet = manager.GetResourceSet(sourceCulture, true, true);
            }
            catch (Exception exception) when (
                exception is MissingManifestResourceException or InvalidOperationException)
            {
                Console.Error.WriteLine($"  {options.SourceCulture}: {exception.Message}");
                failed = true;
                continue;
            }

            if (neutralSet is null)
            {
                Console.Error.WriteLine($"  Missing neutral resource set for {resourcePrefix}.{clan}.");
                failed = true;
                continue;
            }

            var keys = new List<string>();
            foreach (DictionaryEntry entry in neutralSet)
            {
                if (entry.Key is string key)
                {
                    keys.Add(key);
                }
            }

            keys.Sort(StringComparer.Ordinal);
            if (keys.Count == 0)
            {
                Console.Error.WriteLine($"  Neutral resource set {resourcePrefix}.{clan} is empty.");
                failed = true;
                continue;
            }

            Console.WriteLine("Culture  Satellite  Keys  Translated");
            foreach (string cultureName in cultures)
            {
                CultureInfo culture;
                try
                {
                    culture = CultureInfo.GetCultureInfo(cultureName);
                }
                catch (CultureNotFoundException)
                {
                    Console.Error.WriteLine($"  Skipping non-culture directory: {cultureName}");
                    continue;
                }

                bool isSource = string.Equals(cultureName, options.SourceCulture, StringComparison.OrdinalIgnoreCase);
                bool hasSatellite = isSource || File.Exists(
                    Path.Combine(assemblyDirectory, cultureName, assemblyName + ".resources.dll"));
                int translated = 0;
                foreach (string key in keys)
                {
                    string? value;
                    try
                    {
                        value = manager.GetString(key, culture);
                    }
                    catch (Exception exception) when (
                        exception is MissingManifestResourceException or InvalidOperationException)
                    {
                        value = null;
                    }

                    if (string.IsNullOrEmpty(value))
                    {
                        Console.Error.WriteLine($"  {cultureName}: missing {key}");
                        failed = true;
                        continue;
                    }

                    if (!isSource &&
                        !string.Equals(value, manager.GetString(key, sourceCulture), StringComparison.Ordinal))
                    {
                        translated++;
                    }
                }

                if (!hasSatellite)
                {
                    Console.Error.WriteLine(
                        $"  {cultureName}: missing {assemblyName}.resources.dll");
                    failed = true;
                }

                string satellite = isSource ? "neutral" : hasSatellite ? "yes" : "no";
                string translatedText = isSource ? "-" : translated.ToString(CultureInfo.InvariantCulture);
                Console.WriteLine($"{cultureName,-8} {satellite,-10} {keys.Count,4} {translatedText,10}");
            }

            Console.WriteLine();
        }

        if (failed)
        {
            Console.Error.WriteLine("Localization verification failed.");
            return 1;
        }

        Console.WriteLine("Localization verification passed.");
        return 0;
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
