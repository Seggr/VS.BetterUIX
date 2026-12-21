using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Path = System.IO.Path;

namespace BetterUIX.Fonts;

/// <summary>
/// Makes the mod's bundled TTF fonts available to Cairo for the lifetime of the process, without
/// installing them system-wide.
/// <para>
/// Vintage Story itself does not register fonts at runtime: <c>CairoFont.SetupContext</c> calls the
/// Cairo "toy" API <c>SelectFontFace(name)</c>, which resolves names through the platform font system
/// (GDI on Windows, fontconfig on Linux, CoreText on macOS), and the game's installer puts its fonts
/// into the user font folder (on this machine: %LOCALAPPDATA%\Microsoft\Windows\Fonts, registered in
/// HKCU\...\Fonts). We therefore register our fonts with the same platform font systems, but
/// process-private and at runtime:
/// </para>
/// <list type="bullet">
/// <item>Windows: <c>AddFontResourceExW(path, FR_PRIVATE)</c>, visible to GDI (and so to Cairo's win32
/// font backend, which the bundled libcairo-2.dll uses) in this process only. Undone on dispose.</item>
/// <item>Linux/FreeBSD: <c>FcConfigAppFontAddFile(NULL, path)</c> adds the file as an application font
/// to fontconfig's current configuration, which Cairo's FreeType backend queries.</item>
/// <item>macOS: <c>CTFontManagerRegisterFontsForURL(url, kCTFontManagerScopeProcess)</c>.</item>
/// </list>
/// Fonts are first copied to <c>Cache/betteruix/fonts</c>, because mods may be loaded straight from a
/// zip and because Windows keeps registered font files locked.
/// </summary>
internal sealed class FontRegistrar : IDisposable
{
    private const uint FR_PRIVATE = 0x10;
    private const uint kCTFontManagerScopeProcess = 1;

    private readonly ILogger logger;
    private readonly List<string> registeredFiles = new();
    private bool disposed;

    public FontRegistrar(ILogger logger)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<string> RegisteredFiles => registeredFiles;

    /// <summary>Counts up whenever a font file is registered or removed in this process: what Cairo draws a family with may have changed.</summary>
    public static int Changes { get; private set; }

    /// <summary>
    /// Registers every .ttf/.otf under <c>assets/&lt;domain&gt;/fonts/</c> of the mod (folder or zip).
    /// Returns the number of font files registered.
    /// </summary>
    public int RegisterModFonts(Mod mod, string domain)
    {
        ArgumentNullException.ThrowIfNull(mod);
        return RegisterFontsFrom(mod.SourcePath, domain);
    }

    /// <summary>
    /// Registers every .ttf/.otf under <c>assets/&lt;domain&gt;/fonts/</c> of <paramref name="sourcePath"/> (a mod folder or zip). The
    /// main menu uses it with the folder of BetterUIX.dll, because no <see cref="Mod"/> exists before the first world (the game loads
    /// a zipped mod's dll from its unpack folder, which holds the assets too). Returns the number of font files registered.
    /// </summary>
    public int RegisterFontsFrom(string sourcePath, string domain)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);
        string cacheDir = Path.Combine(GamePaths.Cache, "betteruix", "fonts");
        Directory.CreateDirectory(cacheDir);

        List<string> files = ExtractFonts(sourcePath, domain, cacheDir);
        if (files.Count == 0)
        {
            logger.Warning("[BetterUIX] No font files found in assets/{0}/fonts of {1}", domain, sourcePath);
            return 0;
        }

        int count = 0;
        foreach (string file in files)
        {
            if (RegisterFile(file))
            {
                registeredFiles.Add(file);
                count++;
            }
        }
        logger.Notification("[BetterUIX] Registered {0}/{1} font files for this process ({2}).", count, files.Count, RuntimeInformation.OSDescription);
        return count;
    }

    /// <summary>
    /// Registers the font files of one language, <c>assets/&lt;domain&gt;/fonts-lang/&lt;language&gt;/</c> of <paramref name="sourcePath"/> (a mod
    /// folder or zip), from their copy in <c>Cache/betteruix/fonts/lang/&lt;language&gt;/</c> (<see cref="UixFontFiles"/>). Returns the number of
    /// files registered; null (not logged) when the source has none.
    /// </summary>
    public int? RegisterLanguageFonts(string sourcePath, string domain, string language)
    {
        string cacheDir = Path.Combine(GamePaths.Cache, "betteruix", "fonts", "lang");
        bool failed = false;
        IReadOnlyList<string> files = UixFontFiles.CacheLanguageFonts(sourcePath, domain, language, cacheDir, message =>
        {
            failed = true;
            logger.Warning("[BetterUIX] {0}", message);
        });
        if (files.Count == 0)
        {
            return failed ? 0 : null;
        }
        int count = 0;
        foreach (string file in files)
        {
            if (RegisterFile(file))
            {
                registeredFiles.Add(file);
                count++;
            }
        }
        logger.Notification("[BetterUIX] Registered {0}/{1} font files for language '{2}'.", count, files.Count, language);
        return count;
    }

    /// <summary>
    /// Checks that <paramref name="family"/> has every character of <paramref name="characters"/> (<see cref="UixGlyphCheck"/>).
    /// <see cref="CairoResolvesFamily"/> only measures Latin text, which a font without the language's script passes too.
    /// </summary>
    public static bool CairoDrawsCharacters(string family, string characters)
    {
        var drawn = new List<byte[]>();
        foreach (Rune character in characters.EnumerateRunes())
        {
            drawn.Add(CharacterPicture(family, character.ToString()));
        }
        return UixGlyphCheck.AllDrawn(drawn, MissingCharacterPictures(family));
    }

    /// <summary>
    /// What <paramref name="family"/> shows for a character it does not have (<see cref="CharacterPicture"/>): an unassigned code point and a
    /// private-use one.
    /// </summary>
    public static byte[][] MissingCharacterPictures(string family)
        => new[] { CharacterPicture(family, "\u0378"), CharacterPicture(family, "\uE83A") };

    /// <summary>
    /// The pixels of <paramref name="character"/> drawn alone in <paramref name="family"/>. There is room left of the pen: a combining mark
    /// (Thai) sits before it.
    /// </summary>
    public static byte[] CharacterPicture(string family, string character)
    {
        const int size = 64;
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using (var ctx = new Context(surface))
        {
            ctx.SelectFontFace(family, FontSlant.Normal, FontWeight.Normal);
            ctx.SetFontSize(32.0);
            ctx.MoveTo(24.0, 44.0);
            ctx.ShowText(character);
        }
        surface.Flush();
        byte[] pixels = new byte[surface.Stride * size];
        Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
        return pixels;
    }

    /// <summary>
    /// Checks that Cairo really resolves <paramref name="family"/> to a different face than an unknown
    /// family name (i.e. it did not silently fall back to the default font).
    /// </summary>
    public static bool CairoResolvesFamily(string family)
    {
        const string sample = "Hamburgefontsiv 0123456789";
        using var surface = new ImageSurface(Format.Argb32, 4, 4);
        using var ctx = new Context(surface);
        TextExtents Measure(string name)
        {
            ctx.SelectFontFace(name, FontSlant.Normal, FontWeight.Normal);
            ctx.SetFontSize(40.0);
            return ctx.TextExtents(sample);
        }
        TextExtents wanted = Measure(family);
        TextExtents fallback = Measure("BetterUIX Nonexistent Font Family");
        return Math.Abs(wanted.Width - fallback.Width) > 0.01 || Math.Abs(wanted.Height - fallback.Height) > 0.01;
    }

    private List<string> ExtractFonts(string sourcePath, string domain, string cacheDir)
    {
        var result = new List<string>();
        string prefix = $"assets/{domain}/fonts/";

        if (Directory.Exists(sourcePath))
        {
            string fontDir = Path.Combine(sourcePath, "assets", domain, "fonts");
            if (!Directory.Exists(fontDir))
            {
                return result;
            }
            foreach (string file in Directory.EnumerateFiles(fontDir))
            {
                if (IsFontFile(file))
                {
                    TryCopyToCache(File.ReadAllBytes(file), Path.Combine(cacheDir, Path.GetFileName(file)), result);
                }
            }
        }
        else if (File.Exists(sourcePath) && sourcePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            using ZipArchive zip = ZipFile.OpenRead(sourcePath);
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !IsFontFile(name))
                {
                    continue;
                }
                using Stream stream = entry.Open();
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                TryCopyToCache(buffer.ToArray(), Path.Combine(cacheDir, Path.GetFileName(name)), result);
            }
        }
        else
        {
            logger.Warning("[BetterUIX] Unsupported mod source for font extraction: {0}", sourcePath);
        }
        return result;
    }

    private static bool IsFontFile(string path)
        => path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".otf", StringComparison.OrdinalIgnoreCase);

    private void TryCopyToCache(byte[] data, string target, List<string> result)
    {
        try
        {
            if (!File.Exists(target) || !File.ReadAllBytes(target).AsSpan().SequenceEqual(data))
            {
                File.WriteAllBytes(target, data);
            }
            result.Add(target);
        }
        catch (IOException ex) when (File.Exists(target))
        {
            // Typically: still registered (locked) from an earlier session in this process. Reuse it.
            logger.Warning("[BetterUIX] Could not refresh cached font {0} ({1}); using the existing copy.", target, ex.Message);
            result.Add(target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Error("[BetterUIX] Could not write font {0}: {1}", target, ex.Message);
        }
    }

    private bool RegisterFile(string path)
    {
        Changes++;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                int added = AddFontResourceExW(path, FR_PRIVATE, IntPtr.Zero);
                if (added <= 0)
                {
                    logger.Error("[BetterUIX] AddFontResourceEx failed for {0} (Win32 error {1}).", path, Marshal.GetLastPInvokeError());
                }
                return added > 0;
            }
            if (OperatingSystem.IsMacOS())
            {
                return CoreTextFonts.Register(path, logger);
            }
            if (OperatingSystem.IsLinux() || OperatingSystem.IsFreeBSD())
            {
                bool ok = FcConfigAppFontAddFile(IntPtr.Zero, path) != 0;
                if (!ok)
                {
                    logger.Error("[BetterUIX] FcConfigAppFontAddFile failed for {0}.", path);
                }
                return ok;
            }
            logger.Warning("[BetterUIX] Runtime font registration is not implemented for {0}.", RuntimeInformation.OSDescription);
            return false;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            logger.Error("[BetterUIX] Font registration API unavailable ({0}): {1}", ex.GetType().Name, ex.Message);
            return false;
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        Changes++;
        foreach (string path in registeredFiles)
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    RemoveFontResourceExW(path, FR_PRIVATE, IntPtr.Zero);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    CoreTextFonts.Unregister(path);
                }
                // fontconfig has no per-file removal (FcConfigAppFontClear would drop every app font in
                // the process), so Linux registrations simply live until the process exits.
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                logger.Warning("[BetterUIX] Could not unregister font {0}: {1}", path, ex.Message);
            }
        }
        registeredFiles.Clear();
    }

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern int AddFontResourceExW(string name, uint fl, IntPtr res);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveFontResourceExW(string name, uint fl, IntPtr res);

    [DllImport("libfontconfig.so.1", CallingConvention = CallingConvention.Cdecl)]
    private static extern int FcConfigAppFontAddFile(IntPtr config, [MarshalAs(UnmanagedType.LPUTF8Str)] string file);

    /// <summary>macOS CoreText process-scope font registration.</summary>
    private static class CoreTextFonts
    {
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const string CoreText = "/System/Library/Frameworks/CoreText.framework/CoreText";

        public static bool Register(string path, ILogger logger)
        {
            IntPtr url = CreateUrl(path);
            if (url == IntPtr.Zero)
            {
                logger.Error("[BetterUIX] CFURLCreateFromFileSystemRepresentation failed for {0}.", path);
                return false;
            }
            try
            {
                bool ok = CTFontManagerRegisterFontsForURL(url, kCTFontManagerScopeProcess, out IntPtr error);
                if (error != IntPtr.Zero)
                {
                    CFRelease(error);
                }
                if (!ok)
                {
                    logger.Error("[BetterUIX] CTFontManagerRegisterFontsForURL failed for {0}.", path);
                }
                return ok;
            }
            finally
            {
                CFRelease(url);
            }
        }

        public static void Unregister(string path)
        {
            IntPtr url = CreateUrl(path);
            if (url == IntPtr.Zero)
            {
                return;
            }
            try
            {
                CTFontManagerUnregisterFontsForURL(url, kCTFontManagerScopeProcess, out IntPtr error);
                if (error != IntPtr.Zero)
                {
                    CFRelease(error);
                }
            }
            finally
            {
                CFRelease(url);
            }
        }

        private static IntPtr CreateUrl(string path)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(path);
            return CFURLCreateFromFileSystemRepresentation(IntPtr.Zero, bytes, bytes.Length, false);
        }

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFURLCreateFromFileSystemRepresentation(
            IntPtr allocator, byte[] buffer, nint bufLen, [MarshalAs(UnmanagedType.I1)] bool isDirectory);

        [DllImport(CoreFoundation)]
        private static extern void CFRelease(IntPtr cf);

        [DllImport(CoreText)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CTFontManagerRegisterFontsForURL(IntPtr fontUrl, uint scope, out IntPtr error);

        [DllImport(CoreText)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CTFontManagerUnregisterFontsForURL(IntPtr fontUrl, uint scope, out IntPtr error);
    }
}
