using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// <see cref="UixFontFiles"/> on real folders and zips: only the asked language's files are found, and the cached copy is rewritten exactly
/// when it holds another font. Theories with a <c>zip</c> flag run on a mod folder and on a zip with the same files.
/// </summary>
public sealed class UixFontFilesTests : IDisposable
{
    private const string Domain = "betteruix";
    private const string FontsLang = "assets/betteruix/fonts-lang/";
    private const int Header = 4096;
    private static readonly DateTime Old = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private readonly string root = Directory.CreateTempSubdirectory("betteruix-fontfiles-").FullName;
    private readonly List<string> warnings = new();

    private string CacheDir => Path.Combine(root, "cache");

    public void Dispose() => Directory.Delete(root, recursive: true);

    // ---------- Helpers ----------

    private static byte[] Content(int length, byte seed = 1)
    {
        byte[] bytes = new byte[length];
        for (int i = 0; i < length; i++)
        {
            bytes[i] = (byte)(i * 31 + seed);
        }
        return bytes;
    }

    private string MakeFolder(string name, params (string Path, byte[] Bytes)[] files)
    {
        string folder = Path.Combine(root, name);
        Directory.CreateDirectory(folder);
        foreach ((string path, byte[] bytes) in files)
        {
            string file = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, bytes);
        }
        return folder;
    }

    private string MakeZip(string name, params (string Path, byte[] Bytes)[] files)
    {
        string path = Path.Combine(root, name + ".zip");
        File.Delete(path);
        using ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach ((string entry, byte[] bytes) in files)
        {
            using Stream stream = zip.CreateEntry(entry).Open();
            stream.Write(bytes);
        }
        return path;
    }

    private string Make(bool zip, params (string Path, byte[] Bytes)[] files) => zip ? MakeZip("mod", files) : MakeFolder("mod", files);

    private IReadOnlyList<string> CacheFonts(string source, string? language, string? cacheDir = null)
        => UixFontFiles.CacheLanguageFonts(source, Domain, language!, cacheDir ?? CacheDir, warnings.Add);

    private string Target(string language, string file) => Path.Combine(CacheDir, language, file);

    private void AssertNoTemporaryFiles() => Assert.Empty(Directory.GetFiles(CacheDir, "*.tmp", SearchOption.AllDirectories));

    /// <summary>A mod with every trap around the language folders.</summary>
    private static (string Path, byte[] Bytes)[] TrapFiles() => new[]
    {
        (FontsLang + "ja/JP-Regular.ttf", Content(10, 1)),
        (FontsLang + "ja/JP-Bold.otf", Content(11, 2)),
        (FontsLang + "ja/OFL.txt", Content(5, 3)),
        (FontsLang + "ja/nested/Nested.ttf", Content(12, 4)),
        (FontsLang + "ja-old/Old.ttf", Content(13, 5)),
        (FontsLang + "ko/KR.ttf", Content(14, 6)),
        (FontsLang + "zh-cn/SC.ttf", Content(15, 7)),
        (FontsLang + "zh-tw/TC.ttf", Content(16, 8)),
        (FontsLang + "Loose.ttf", Content(17, 9)),
        ("assets/betteruix/fonts/Alegreya.ttf", Content(18, 10)),
        ("assets/betteruix/fonts/ja/WrongFolder.ttf", Content(19, 11)),
        ("assets/othermod/fonts-lang/ja/OtherDomain.ttf", Content(20, 12)),
        ("other/assets/betteruix/fonts-lang/ja/Deeper.ttf", Content(21, 13)),
        ("fonts-lang/ja/NoAssets.ttf", Content(22, 14)),
    };

    // ---------- IsFontFile ----------

    [Theory]
    [InlineData("a.ttf", true)]
    [InlineData("a.otf", true)]
    [InlineData("dir/A.TTF", true)]
    [InlineData("OFL.txt", false)]
    [InlineData("a.ttf.tmp", false)]
    [InlineData("a.ttc", false)]
    [InlineData("ttf", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsFontFile_ByExtension(string? path, bool expected)
    {
        Assert.Equal(expected, UixFontFiles.IsFontFile(path));
    }

    // ---------- Finding the files ----------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneLanguage_OnlyItsOwnFiles(bool zip)
    {
        (string Path, byte[] Bytes)[] files = TrapFiles();
        string source = Make(zip, files);
        foreach ((string language, string[] names) in new[]
        {
            ("ja", new[] { "JP-Bold.otf", "JP-Regular.ttf" }), ("ko", new[] { "KR.ttf" }), ("zh-cn", new[] { "SC.ttf" }), ("zh-tw", new[] { "TC.ttf" }),
        })
        {
            string cache = Path.Combine(root, "cache-" + language);
            IReadOnlyList<string> cached = CacheFonts(source, language, cache);
            Assert.Equal(names.Select(n => Path.Combine(cache, language, n)), cached);
            // Nothing else was written either.
            Assert.Equal(cached, Directory.GetFiles(cache, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
            foreach (string name in names)
            {
                Assert.Equal(files.Single(f => f.Path == $"{FontsLang}{language}/{name}").Bytes, File.ReadAllBytes(Path.Combine(cache, language, name)));
            }
        }
        Assert.Empty(warnings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LanguageWithoutFonts_Empty_NothingCreated(bool zip)
    {
        string source = Make(zip, TrapFiles().Append((FontsLang + "th/OFL.txt", Content(5))).ToArray());
        foreach (string language in new[] { "th", "zh", "j", "en", "ar" })
        {
            Assert.Empty(CacheFonts(source, language));
        }
        Assert.False(Directory.Exists(CacheDir));
        Assert.Empty(warnings);
    }

    [Fact]
    public void MissingOrOtherSource_Empty_NothingCreated()
    {
        string dll = Path.Combine(root, "mod.dll");
        File.WriteAllBytes(dll, Content(10));
        foreach (string source in new[] { Path.Combine(root, "missing"), Path.Combine(root, "missing.zip"), dll, MakeFolder("empty"), MakeZip("empty") })
        {
            Assert.Empty(CacheFonts(source, "ja"));
        }
        Assert.False(Directory.Exists(CacheDir));
        Assert.Empty(warnings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BadLanguageCode_Empty_NothingCreated(bool zip)
    {
        string source = Make(zip, TrapFiles());
        foreach (string? language in new[] { "..", ".", "ja/../ko", "ja\\..\\ko", "../fonts-lang/ja", "ja/", "ja ", " ", "*", "C:", "", null })
        {
            Assert.Empty(CacheFonts(source, language));
        }
        Assert.False(Directory.Exists(CacheDir));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Zip_BackslashNames_AndCase_Found()
    {
        string source = MakeZip("mod", (@"assets\betteruix\fonts-lang\ja\Back.ttf", Content(10)), ("Assets/BetterUIX/Fonts-Lang/JA/Upper.TTF", Content(11)),
            (@"assets\betteruix\fonts-lang\ko\KR.ttf", Content(12)), (@"assets\betteruix\fonts-lang\ja\nested\Nested.ttf", Content(13)));
        Assert.Equal(new[] { Target("ja", "Back.ttf"), Target("ja", "Upper.TTF") }, CacheFonts(source, "ja"));
        Assert.Equal(Content(10), File.ReadAllBytes(Target("ja", "Back.ttf")));
        Assert.Equal(Content(11), File.ReadAllBytes(Target("ja", "Upper.TTF")));
    }

    [Fact]
    public void Zip_NamesLeavingTheFolder_Ignored()
    {
        string source = MakeZip("mod", (FontsLang + "ja/../../evil.ttf", Content(10)), (FontsLang + @"ja/..\..\evil2.ttf", Content(10)),
            (FontsLang + "ja//evil3.ttf", Content(10)), (FontsLang + "ja/Good.ttf", Content(10)));
        Assert.Equal(new[] { Target("ja", "Good.ttf") }, CacheFonts(source, "ja"));
        Assert.Equal(new[] { Target("ja", "Good.ttf") }, Directory.GetFiles(root, "*.ttf", SearchOption.AllDirectories));
    }

    [Fact]
    public void Zip_Damaged_Throws()
    {
        string source = Path.Combine(root, "broken.zip");
        File.WriteAllBytes(source, Content(100));
        Assert.Throws<InvalidDataException>(() => CacheFonts(source, "ja"));
        Assert.False(Directory.Exists(CacheDir));
    }

    [Fact]
    public void Zip_DamagedEntry_Throws_NoTemporaryFileLeft()
    {
        // The zip opens, but the entry's compressed data is broken: the copy fails half way.
        const string entry = FontsLang + "ja/A.ttf";
        string source = MakeZip("mod", (entry, Content(3 * Header)));
        using (var stream = new FileStream(source, FileMode.Open, FileAccess.Write))
        {
            // The data follows the 30-byte local header and the name; 0xFF starts a deflate block of the invalid type 3.
            stream.Position = 30 + entry.Length;
            stream.Write(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF });
        }
        Assert.Throws<InvalidDataException>(() => CacheFonts(source, "ja"));
        Assert.False(File.Exists(Target("ja", "A.ttf")));
        AssertNoTemporaryFiles();
    }

    [Fact]
    public void BlankArguments_Throw()
    {
        Assert.Throws<ArgumentException>(() => UixFontFiles.CacheLanguageFonts("", Domain, "ja", CacheDir));
        Assert.Throws<ArgumentException>(() => UixFontFiles.CacheLanguageFonts(root, "", "ja", CacheDir));
        Assert.Throws<ArgumentException>(() => UixFontFiles.CacheLanguageFonts(root, Domain, "ja", ""));
        Assert.Throws<ArgumentNullException>(() => UixFontFiles.IsSameFont(null!, 0, Path.Combine(root, "x")));
    }

    // ---------- Refreshing the cached copy ----------

    /// <summary>Caches <paramref name="before"/>, gives the copy an old date, then caches <paramref name="after"/>; true when it was rewritten.</summary>
    private bool Rewritten(bool zip, byte[] before, byte[] after)
    {
        string target = Assert.Single(CacheFonts(Make(zip, (FontsLang + "ja/A.ttf", before)), "ja"));
        File.SetLastWriteTimeUtc(target, Old);
        Assert.Equal(target, Assert.Single(CacheFonts(Make(zip, (FontsLang + "ja/A.ttf", after)), "ja")));
        AssertNoTemporaryFiles();
        Assert.Empty(warnings);
        bool rewritten = File.GetLastWriteTimeUtc(target) != Old;
        Assert.Equal(rewritten ? after : before, File.ReadAllBytes(target));
        return rewritten;
    }

    private static byte[] Changed(byte[] bytes, int index)
    {
        byte[] copy = (byte[])bytes.Clone();
        copy[index] ^= 0xFF;
        return copy;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UpToDateCopy_NotRewritten(bool zip)
    {
        foreach (int length in new[] { 0, 10, Header, Header + 1, 3 * Header })
        {
            Assert.False(Rewritten(zip, Content(length), Content(length)), $"{length} bytes");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SameLength_OtherStart_Refreshed(bool zip)
    {
        foreach ((int length, int index) in new[] { (10, 9), (Header, Header - 1), (3 * Header, 0), (3 * Header, Header - 1) })
        {
            byte[] bytes = Content(length);
            Assert.True(Rewritten(zip, bytes, Changed(bytes, index)), $"{length} bytes, byte {index} changed");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SameLength_OnlyLaterBytesDiffer_CountsAsTheSameFont(bool zip)
    {
        // By design: the start holds a checksum of every table, so real fonts never differ like this.
        byte[] bytes = Content(3 * Header);
        Assert.False(Rewritten(zip, bytes, Changed(bytes, Header)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OtherLength_Refreshed(bool zip)
    {
        // The first is also what an interrupted copy looks like: the same start, but shorter.
        Assert.True(Rewritten(zip, Content(2 * Header), Content(3 * Header)));
        Assert.True(Rewritten(zip, Content(3 * Header), Content(2 * Header)));
        Assert.True(Rewritten(zip, Content(0), Content(10)));
    }

    [Fact]
    public void IsSameFont_NoTargetOrOtherLength_False_WithoutOpeningTheSource()
    {
        Assert.False(UixFontFiles.IsSameFont(() => throw new InvalidOperationException("opened"), 10, Path.Combine(root, "missing.ttf")));
        string other = Path.Combine(root, "other.ttf");
        File.WriteAllBytes(other, Content(11));
        Assert.False(UixFontFiles.IsSameFont(() => throw new InvalidOperationException("opened"), 10, other));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LockedTarget_ExistingCopyReturned_Warned(bool zip)
    {
        byte[] before = Content(2 * Header);
        foreach (byte[] after in new[] { Changed(before, 0), Content(3 * Header) })
        {
            // Read sharing (a font in use) and none at all.
            foreach (FileShare share in new[] { FileShare.Read, FileShare.None })
            {
                warnings.Clear();
                string target = Assert.Single(CacheFonts(Make(zip, (FontsLang + "ja/A.ttf", before)), "ja"));
                Assert.Empty(warnings);
                string source = Make(zip, (FontsLang + "ja/A.ttf", after));
                using (new FileStream(target, FileMode.Open, FileAccess.Read, share))
                {
                    Assert.Equal(target, Assert.Single(CacheFonts(source, "ja")));
                    Assert.Contains(target, Assert.Single(warnings), StringComparison.Ordinal);
                    // Without a listener it must not fail either.
                    Assert.Equal(target, Assert.Single(UixFontFiles.CacheLanguageFonts(source, Domain, "ja", CacheDir)));
                }
                Assert.Equal(before, File.ReadAllBytes(target));
                AssertNoTemporaryFiles();
                // Free again: the next start refreshes it.
                Assert.Equal(target, Assert.Single(CacheFonts(source, "ja")));
                Assert.Equal(after, File.ReadAllBytes(target));
            }
        }
    }

    [Fact]
    public void OpenTarget_UpToDate_NoWarning()
    {
        string source = MakeFolder("mod", (FontsLang + "ja/A.ttf", Content(10)));
        string target = Assert.Single(CacheFonts(source, "ja"));
        using (new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Equal(target, Assert.Single(CacheFonts(source, "ja")));
        }
        Assert.Empty(warnings);
    }

    [Fact]
    public void UnwritableTarget_LeftOut_Warned_OthersStillCached()
    {
        // A folder where the file should go: the copy cannot be moved into place and there is no old one.
        Directory.CreateDirectory(Target("ja", "A.ttf"));
        string source = MakeFolder("mod", (FontsLang + "ja/A.ttf", Content(10)), (FontsLang + "ja/B.ttf", Content(11)));
        Assert.Equal(new[] { Target("ja", "B.ttf") }, CacheFonts(source, "ja"));
        Assert.Contains(Target("ja", "A.ttf"), Assert.Single(warnings), StringComparison.Ordinal);
        AssertNoTemporaryFiles();
    }
}
