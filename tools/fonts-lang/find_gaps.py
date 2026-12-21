"""Works out which characters each language font has to borrow and writes merge/<lang>.txt.

Only needed when the character sets change: build_fonts.py reads the committed lists. Needs Windows (the vanilla
fonts are read from C:/Windows/Fonts) and a Vintage Story install.

    python -I find_gaps.py --sources <cache folder of build_fonts.py> --game A:/Vintagestory-1.22.7
"""
import argparse
import glob
import json
import os
import re
import unicodedata

from fontTools.ttLib import TTCollection, TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))

# Vanilla's Windows fonts (GuiCompositeSettings.onLanguageChanged): base + decorative family. Vanilla uses meiryo for ja,
# an optional Windows feature that may be missing, so ja is measured against the character sets alone.
VANILLA = {
    "ko": ["malgun.ttf", "malgunbd.ttf"],
    "zh-cn": ["msyhl.ttc", "msyh.ttc"],
    "zh-tw": ["msjhl.ttc", "msjh.ttc"],
    "th": ["LeelUIsl.ttf", "LeelawUI.ttf"],
}
BASE = {"ja": "zen-regular", "ko": "gowun-regular", "zh-cn": "noto-sc", "zh-tw": "noto-tc", "th": "thai-regular"}

# Non-ASCII characters BetterUIX draws from code (the lang files are read below).
UI_SYMBOLS = "\u2026\u00b7\u00d7\u00b0\u2022\u201c\u201d\u2018\u2019\u2013\u2014\u2212\u2190\u2192\u2039\u203a\u00ab\u00bb"

# Joyo and jinmeiyo kanji outside JIS X 0208. The compatibility ideographs among the jinmeiyo old forms are taken as
# every F900-FAFF ideograph of JIS X 0213. Joyo U+20B9F is left out: the game's text path cannot draw beyond U+FFFF.
JOYO_JINMEIYO = (
    "\u4fe0\u4ff1\u541e\u6451\u7130\u79b1\u7c1e\u7e6b\u7e61\u840a\u8523\u87ec\u881f\u91ac\u985a\u9dd7\u7de3\u6a6b\u6eab\u6e34"
    "\u5bec\u865b\u85b0\u63ed\u64ca\u9ec3\u9ed1\u7dd6\u6d89\u72c0\u7028\u5de2\u7626\u589e\u537d\u5fb5\u5fb7\u665a\u6b65\u6bcf"
    "\u8cf4\u7da0\u6dda\u66c6\u6b77\u934a\u90de\u9304\u5861\u525d\u9830"
)


def dbcs(codec, hi0, hi1, lo0):
    """Every character of a double-byte character set."""
    out = set()
    for hi in range(hi0, hi1 + 1):
        for lo in range(lo0, 256):
            try:
                text = bytes([hi, lo]).decode(codec)
            except UnicodeDecodeError:
                continue
            out.update(ord(c) for c in text if ord(c) > 0x7F)
    return out


def jis0213_compat():
    out = set()
    for cp in range(0xF900, 0xFB00):
        try:
            chr(cp).encode("euc_jis_2004")
        except UnicodeEncodeError:
            continue
        if unicodedata.category(chr(cp)) == "Lo":
            out.add(cp)
    return out


def charsets():
    span = lambda a, b: set(range(a, b + 1))
    alphabets = (span(0xA0, 0xFF) - {0xAD}) | span(0x100, 0x17F) | span(0x400, 0x45F)
    alphabets |= {c for c in span(0x384, 0x3CE) if unicodedata.category(chr(c)) != "Cn"}
    jis = dbcs("euc_jp", 0xA1, 0xF4, 0xA1)
    # The code points Microsoft's cp932 uses for the same JIS cells.
    jis |= {0xFF5E, 0x2225, 0xFF0D, 0xFFE0, 0xFFE1, 0xFFE2, 0x2015}
    kanji = {ord(c) for c in JOYO_JINMEIYO} | jis0213_compat()
    return {
        "ja": jis | kanji | alphabets,
        "all": dbcs("gb2312", 0xA1, 0xF7, 0xA1) | dbcs("big5", 0xA1, 0xF9, 0x40) | dbcs("cp949", 0xA1, 0xFE, 0xA1) | jis | alphabets,
    }


def cmap_of(path):
    fonts = TTCollection(path).fonts if path.lower().endswith(".ttc") else [TTFont(path, lazy=True)]
    out = set()
    for font in fonts:
        out |= set(font.getBestCmap())
    return out


def lang_characters(game, language):
    """What the game's own texts need: the language file and the English file it falls back to, and BetterUIX's texts."""
    files = glob.glob(os.path.join(game, "assets", "*", "lang", language + ".json"))
    files += glob.glob(os.path.join(game, "assets", "*", "lang", "en.json"))
    files += glob.glob(os.path.join(REPO, "BetterUIX", "assets", "betteruix", "lang", "*.json"))
    out = {ord(c) for c in UI_SYMBOLS} | {0x200B}
    for path in files:
        with open(path, encoding="utf-8-sig") as handle:
            text = re.sub(r"\\u([0-9a-fA-F]{4})", lambda m: chr(int(m.group(1), 16)), handle.read())
        out |= {ord(c) for c in text}
    return {c for c in out if 0x20 < c < 0x10000}


def ranges(chars):
    out = []
    for cp in sorted(chars):
        if out and out[-1][1] == cp - 1:
            out[-1][1] = cp
        else:
            out.append([cp, cp])
    return ["%04X" % a if a == b else "%04X-%04X" % (a, b) for a, b in out]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sources", required=True)
    parser.add_argument("--game", required=True)
    parser.add_argument("--windows-fonts", default="C:/Windows/Fonts")
    args = parser.parse_args()
    with open(os.path.join(HERE, "sources.json"), encoding="utf-8") as handle:
        sources = json.load(handle)
    sets = charsets()
    for language, base in BASE.items():
        have = cmap_of(os.path.join(args.sources, base, sources[base]["file"]))
        if language == "ja":
            want = set(sets["ja"])
        else:
            vanilla = set()
            for name in VANILLA[language]:
                vanilla |= cmap_of(os.path.join(args.windows_fonts, name))
            want = sets["all"] & vanilla
        want |= lang_characters(args.game, language)
        missing = ranges({c for c in want - have if c < 0x10000 and not 0xE000 <= c < 0xF900})
        with open(os.path.join(HERE, "merge", language + ".txt"), "w", encoding="ascii", newline="\r\n") as handle:
            for i in range(0, len(missing), 12):
                handle.write(" ".join(missing[i:i + 12]) + "\n")
        print(language, "characters to merge:", sum(int(r.split("-")[-1], 16) - int(r.split("-")[0], 16) + 1 for r in missing))


if __name__ == "__main__":
    main()
