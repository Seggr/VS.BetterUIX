using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// The language font files of a mod folder or zip (<c>assets/&lt;domain&gt;/fonts-lang/&lt;language&gt;/*.ttf|otf</c>): only the files directly in
/// ONE language's folder are found, and each is copied to that language's own cache folder. The files are up to 20 MB, so an up-to-date copy
/// is recognised without reading them whole (<see cref="IsSameFont"/>). No engine dependency.
/// </summary>
public static class UixFontFiles
{
    /// <summary>
    /// The asset folder of the language fonts. Not under <c>fonts/</c>: every file below that folder is registered at each start. Not an
    /// asset category of the game either, so its asset manager never reads the files.
    /// </summary>
    public const string LanguageFolder = "fonts-lang";

    /// <summary>
    /// How much of the start of two font files is compared. An OpenType file starts with its table directory (12 bytes + 16 per table),
    /// which holds a checksum of every table, so equal starts and lengths mean equal fonts.
    /// </summary>
    private const int HeaderBytes = 4096;

    /// <summary>Whether <paramref name="path"/> is a font file by extension (.ttf / .otf).</summary>
    public static bool IsFontFile(string? path)
        => path is not null && (path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".otf", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Copies <paramref name="language"/>'s font files from <paramref name="sourcePath"/> (a mod folder or .zip) to
    /// <c><paramref name="cacheDir"/>/&lt;language&gt;/</c> unless an equal copy is there, and returns the cached paths by file name. Empty when the
    /// source has no such folder (nothing is then created) or <paramref name="language"/> is not a plain language code. A file that cannot be
    /// refreshed but exists (in use by another game instance) is returned as it is; one that cannot be written is left out; both are
    /// reported to <paramref name="warn"/>.
    /// </summary>
    /// <exception cref="IOException">The source cannot be listed or read.</exception>
    /// <exception cref="InvalidDataException">The zip is damaged.</exception>
    public static IReadOnlyList<string> CacheLanguageFonts(string sourcePath, string domain, string language, string cacheDir, Action<string>? warn = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);
        ArgumentException.ThrowIfNullOrEmpty(domain);
        ArgumentException.ThrowIfNullOrEmpty(cacheDir);
        var result = new List<string>();
        if (!IsLanguageCode(language))
        {
            return result;
        }
        string targetDir = Path.Combine(cacheDir, language);
        if (Directory.Exists(sourcePath))
        {
            string dir = Path.Combine(sourcePath, "assets", domain, LanguageFolder, language);
            if (Directory.Exists(dir))
            {
                foreach (string file in Directory.EnumerateFiles(dir))
                {
                    if (IsFontFile(file))
                    {
                        Cache(() => File.OpenRead(file), new FileInfo(file).Length, Path.Combine(targetDir, Path.GetFileName(file)), result, warn);
                    }
                }
            }
        }
        else if (File.Exists(sourcePath) && sourcePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            string prefix = $"assets/{domain}/{LanguageFolder}/{language}/";
            using ZipArchive zip = ZipFile.OpenRead(sourcePath);
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !IsFontFile(name))
                {
                    continue;
                }
                string fileName = name[prefix.Length..];
                if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    // A subfolder ('/' is never valid in a file name) or a name this system cannot store.
                    continue;
                }
                Cache(entry.Open, entry.Length, Path.Combine(targetDir, fileName), result, warn);
            }
        }
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    /// <summary>
    /// Whether the file <paramref name="target"/> holds the same font as a source of <paramref name="length"/> bytes: same length and same
    /// first 4 KB (the table directory with the checksum of every table).
    /// </summary>
    public static bool IsSameFont(Func<Stream> open, long length, string target)
    {
        ArgumentNullException.ThrowIfNull(open);
        var info = new FileInfo(target);
        if (!info.Exists || info.Length != length)
        {
            return false;
        }
        byte[] wanted = new byte[HeaderBytes];
        byte[] actual = new byte[HeaderBytes];
        using Stream source = open();
        using FileStream cached = File.OpenRead(target);
        int read = source.ReadAtLeast(wanted, HeaderBytes, throwOnEndOfStream: false);
        return cached.ReadAtLeast(actual, HeaderBytes, throwOnEndOfStream: false) == read
            && wanted.AsSpan(0, read).SequenceEqual(actual.AsSpan(0, read));
    }

    private static bool IsLanguageCode(string? language)
    {
        if (string.IsNullOrEmpty(language))
        {
            return false;
        }
        foreach (char c in language)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c != '-')
            {
                return false;
            }
        }
        return true;
    }

    private static void Cache(Func<Stream> open, long length, string target, List<string> result, Action<string>? warn)
    {
        // Written beside the target and moved into place, so an interrupted copy never leaves a broken font of the right name.
        string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if (!IsSameFont(open, length, target))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using (Stream source = open())
                using (FileStream copy = File.Create(temporary))
                {
                    source.CopyTo(copy);
                }
                File.Move(temporary, target, overwrite: true);
            }
            result.Add(target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (File.Exists(target))
            {
                warn?.Invoke($"Could not refresh the cached font {target} ({ex.Message}); using the existing copy.");
                result.Add(target);
            }
            else
            {
                warn?.Invoke($"Could not write the font {target}: {ex.Message}");
            }
        }
        finally
        {
            // Gone already after a successful move; also reached for a damaged zip entry, whose exception goes to the caller.
            TryDelete(temporary);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left in the cache folder; it is never registered.
        }
    }
}
