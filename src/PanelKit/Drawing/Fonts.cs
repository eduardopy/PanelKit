using FontStashSharp;

namespace PanelKit.Drawing;

/// <summary>Loads TrueType fonts for <see cref="Canvas"/>.</summary>
public static class Fonts
{
    /// <summary>Loads one or more font files into a FontSystem. Later files fill in glyphs the earlier ones lack.</summary>
    public static FontSystem FromFiles(params string[] paths)
    {
        var system = new FontSystem();
        foreach (string path in paths) system.AddFont(File.ReadAllBytes(path));
        return system;
    }

    /// <summary>
    /// Finds the first of <paramref name="fileNames"/> installed on this machine (Windows, macOS and the
    /// usual Linux folders) and loads it. Handy for prototypes; ship your own font file for a release.
    /// </summary>
    public static FontSystem FromSystem(params string[] fileNames)
    {
        string? path = FindSystemFont(fileNames);
        if (path is null)
            throw new FileNotFoundException("None of these fonts is installed: " + string.Join(", ", fileNames));
        return FromFiles(path);
    }

    public static string? FindSystemFont(params string[] fileNames)
    {
        string[] roots = SystemFontFolders().Where(Directory.Exists).ToArray();
        foreach (string name in fileNames)
        {
            foreach (string root in roots)
            {
                string direct = Path.Combine(root, name);
                if (File.Exists(direct)) return direct;
            }
            foreach (string root in roots)
            {
                string? found = SafeSearch(root, name);
                if (found is not null) return found;
            }
        }
        return null;
    }

    /// <summary>A sensible default list: a few common sans-serif faces across platforms.</summary>
    public static readonly string[] CommonSans =
        ["segoeui.ttf", "arial.ttf", "Arial.ttf", "DejaVuSans.ttf", "LiberationSans-Regular.ttf", "NotoSans-Regular.ttf", "Helvetica.ttc"];

    public static readonly string[] CommonSansBold =
        ["seguisb.ttf", "arialbd.ttf", "Arial Bold.ttf", "DejaVuSans-Bold.ttf", "LiberationSans-Bold.ttf", "NotoSans-Bold.ttf"];

    private static IEnumerable<string> SystemFontFolders()
    {
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (!string.IsNullOrEmpty(windows)) yield return windows;
        yield return @"C:\Windows\Fonts";
        yield return "/System/Library/Fonts";
        yield return "/Library/Fonts";
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(home))
        {
            yield return Path.Combine(home, "Library", "Fonts");
            yield return Path.Combine(home, ".local", "share", "fonts");
            yield return Path.Combine(home, ".fonts");
        }
        yield return "/usr/share/fonts";
        yield return "/usr/local/share/fonts";
    }

    private static string? SafeSearch(string root, string name)
    {
        try
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MatchCasing = MatchCasing.CaseInsensitive, MaxRecursionDepth = 4 };
            return Directory.EnumerateFiles(root, name, options).FirstOrDefault();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
