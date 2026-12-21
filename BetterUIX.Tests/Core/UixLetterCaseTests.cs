using System.Linq;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>Capitals by language and the small-caps split (<see cref="UixLetterCase"/>): scripts without letter case stay whole.</summary>
public class UixLetterCaseTests
{
    [Theory]
    [InlineData("Çıkış", "tr", "ÇIKIŞ")]
    [InlineData("indir", "tr", "İNDİR")]
    [InlineData("indir", " TR ", "İNDİR")]
    [InlineData("indir", "en", "INDIR")]
    [InlineData("indir", null, "INDIR")]
    [InlineData("Çıkış", "en", "ÇIKIŞ")]
    [InlineData("Schließen", "de", "SCHLIESSEN")]
    [InlineData("Настройки", "ru", "НАСТРОЙКИ")]
    [InlineData("été", "fr", "ÉTÉ")]
    [InlineData("Đặt", "vi", "ĐẶT")]
    [InlineData("設定 Mod", "ja", "設定 MOD")]
    [InlineData("الإعدادات", "ar", "الإعدادات")]
    [InlineData("", "tr", "")]
    [InlineData(null, "tr", "")]
    public void Upper_ByTheLanguagesRules(string? text, string? language, string expected)
        => Assert.Equal(expected, UixLetterCase.Upper(text, language));

    /// <summary>One full-size run with exactly the given text.</summary>
    [Theory]
    [InlineData("الإعدادات", "ar")]
    [InlineData("خادم اللعبة الخاص بك", "ar")]
    [InlineData("إدارة Mods", "ar")]
    [InlineData("設定", "ja")]
    [InlineData("ゲームサーバー", "ja")]
    [InlineData("MODマネージャー", "ja")]
    [InlineData("MOD 管理", "zh-cn")]
    [InlineData("Mod 관리자", "ko")]
    [InlineData("싱글 플레이", "ko")]
    [InlineData("การตั้งค่า", "th")]
    [InlineData("เซิฟเวอร์ 2 (LAN)", "th")]
    [InlineData("\U00020000 a b", "zh-tw")]
    public void SmallCaps_WithoutLetterCase_OneWholeRun(string text, string language)
        => Assert.Equal(new[] { (text, false) }, UixLetterCase.SmallCaps(text, language));

    /// <summary>Runs separated by '|', small ones marked with '~'.</summary>
    [Theory]
    [InlineData("Çıkış", "tr", "Ç|~IKIŞ")]
    [InlineData("içerik indir", "tr", "İ|~ÇERİK| İ|~NDİR")]
    [InlineData("Spiel schließen", "de", "S|~PIEL| S|~CHLIESSEN")]
    [InlineData("Вийти", "uk", "В|~ИЙТИ")]
    [InlineData("Nº 3 del mundo", "es-es", "N|~º| 3 D|~EL| M|~UNDO")]
    [InlineData("Cafe\u0301 noir", "fr", "C|~AFE\u0301| N|~OIR")]
    [InlineData("e\u0301te\u0301", "fr", "E\u0301|~TE\u0301")]
    [InlineData("Map (v2)", "en", "M|~AP| (V2)")]
    [InlineData("123", "en", "123")]
    [InlineData("", "en", "")]
    [InlineData(null, "en", "")]
    public void SmallCaps_CasedLetters(string? text, string language, string expected)
        => Assert.Equal(expected, string.Join("|", UixLetterCase.SmallCaps(text, language).Select(r => (r.Small ? "~" : "") + r.Text)));
}
