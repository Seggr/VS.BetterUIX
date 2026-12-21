"""Builds the language fonts BetterUIX ships: BetterUIX/assets/betteruix/fonts-lang/<lang>/*.ttf and OFL.txt.

    python -I build_fonts.py [--cache <folder>] [--out <folder>] [--only ja,th | --chinese]

Without --only it builds the shipped languages; the Chinese fonts are not shipped (docs/ADDING-CHINESE-FONTS.md).
Downloads the pinned sources of sources.json into the cache folder (outside git), checks their SHA-256, then per font:
instance the variable source at a static weight, drop the tables the game's text path never reads, merge the characters
of merge/<lang>.txt from the Noto fonts, set the shared line metrics and rename the family. See README.md.
"""
import argparse
import hashlib
import json
import os
import urllib.request

from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.subset import Options, Subsetter
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
FAMILY = "BetterUIX Sans "

# Donor: (source, wght, scale). The weights match the stem width of the base font (Zen Regular 67 units = Noto CJK 338, Zen Bold
# 129 = 692, Gowun 78 = 375), so merged characters do not stand out. The scale of the Latin donor is the geometric mean of the
# cap-height and x-height ratios. The first donor that has a character wins.
CJK_ZEN_R, CJK_ZEN_B, CJK_GOWUN = 338, 692, 375
FONTS = {
    "ja": {
        "suffix": "JP", "ofl": "zen-ofl", "ascent": 1160, "descent": 288,
        "styles": {
            "Regular": ("zen-regular", None, [("noto-jp", CJK_ZEN_R, 1), ("noto-sans", 335, 0.935), ("noto-sc", CJK_ZEN_R, 1), ("noto-tc", CJK_ZEN_R, 1)]),
            "Bold": ("zen-bold", None, [("noto-jp", CJK_ZEN_B, 1), ("noto-sans", 575, 0.935), ("noto-sc", CJK_ZEN_B, 1), ("noto-tc", CJK_ZEN_B, 1)]),
        },
    },
    "ko": {
        "suffix": "KR", "ofl": "gowun-ofl", "ascent": 1160, "descent": 288,
        "styles": {
            "Regular": ("gowun-regular", None, [("noto-kr", CJK_GOWUN, 1), ("noto-sans", 320, 1.045), ("noto-tc", CJK_GOWUN, 1), ("noto-sc", CJK_GOWUN, 1), ("noto-jp", CJK_GOWUN, 1)]),
        },
    },
    "zh-cn": {
        "suffix": "SC", "ofl": "noto-cjk-ofl", "ascent": 1160, "descent": 288,
        "styles": {
            "Regular": ("noto-sc", 400, [("noto-tc", 400, 1), ("noto-sans", 400, 1), ("noto-jp", 400, 1)]),
            "Bold": ("noto-sc", 700, [("noto-tc", 700, 1), ("noto-sans", 700, 1), ("noto-jp", 700, 1)]),
        },
    },
    "zh-tw": {
        "suffix": "TC", "ofl": "noto-cjk-ofl", "ascent": 1160, "descent": 288,
        "styles": {
            "Regular": ("noto-tc", 400, [("noto-sc", 400, 1), ("noto-sans", 400, 1), ("noto-jp", 400, 1), ("noto-kr", 400, 1)]),
            "Bold": ("noto-tc", 700, [("noto-sc", 700, 1), ("noto-sans", 700, 1), ("noto-jp", 700, 1), ("noto-kr", 700, 1)]),
        },
    },
    "th": {
        "suffix": "Thai", "ofl": "thai-ofl", "ascent": 1090, "descent": 360, "raise_tones": 185,
        "styles": {
            "Regular": ("thai-regular", None, [("noto-sans", 400, 1), ("noto-sc", 400, 1)]),
            "Bold": ("thai-bold", None, [("noto-sans", 700, 1), ("noto-sc", 700, 1)]),
        },
    },
}
CHINESE = ("zh-cn", "zh-tw")
SHIPPED = tuple(language for language in FONTS if language not in CHINESE)
ZERO_WIDTH = (0x200B, 0x200C)
# Layout and vertical tables: Cairo's toy text API maps one character to one glyph and never reads them.
DROP = ["GSUB", "GPOS", "GDEF", "BASE", "vhea", "vmtx", "VORG", "STAT", "DSIG", "meta", "MVAR", "HVAR", "avar", "FFTM"]


def fetch(cache, sources, key):
    source = sources[key]
    path = os.path.join(cache, key, source["file"])
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with urllib.request.urlopen(source["url"]) as response:
            data = response.read()
        with open(path, "wb") as handle:
            handle.write(data)
    with open(path, "rb") as handle:
        digest = hashlib.sha256(handle.read()).hexdigest()
    if digest != source["sha256"]:
        raise SystemExit("%s: SHA-256 is %s, sources.json says %s" % (path, digest, source["sha256"]))
    return path


def subset(font, unicodes):
    options = Options()
    options.layout_features = []
    options.hinting = True
    options.notdef_outline = True
    options.glyph_names = False
    options.legacy_cmap = False
    options.name_IDs = ["*"]
    options.name_languages = ["*"]
    options.drop_tables += DROP
    options.recalc_timestamp = False
    subsetter = Subsetter(options)
    subsetter.populate(unicodes=unicodes)
    subsetter.subset(font)


def instance(font, weight):
    axes = {axis.axisTag: axis.defaultValue for axis in font["fvar"].axes}
    axes["wght"] = weight
    if "wdth" in axes:
        axes["wdth"] = 100
    return instancer.instantiateVariableFont(font, axes)


def read_merge_list(language):
    out = set()
    with open(os.path.join(HERE, "merge", language + ".txt"), encoding="ascii") as handle:
        for item in handle.read().split():
            first, _, last = item.partition("-")
            out.update(range(int(first, 16), int(last or first, 16) + 1))
    return out


def merge(font, wanted, donors, open_source):
    """Copies the wanted characters from the donors. Returns ({donor: count}, characters no donor has)."""
    upm = font["head"].unitsPerEm
    left = set(wanted) - set(font.getBestCmap())
    glyphs, metrics, mapping, counts = {}, {}, {}, {}
    for cp in ZERO_WIDTH:
        if cp in left:
            glyphs["zw%04X" % cp], metrics["zw%04X" % cp], mapping[cp] = TTGlyphPen(None).glyph(), (0, 0), "zw%04X" % cp
            left.discard(cp)
    for key, weight, scale in donors:
        donor = open_source(key)
        take = sorted(left & set(donor.getBestCmap()))
        if not take:
            continue
        subset(donor, take)
        donor = instance(donor, weight)
        factor = scale * upm / donor["head"].unitsPerEm
        cmap, glyph_set = donor.getBestCmap(), donor.getGlyphSet()
        for cp in take:
            recording = DecomposingRecordingPen(glyph_set)
            glyph_set[cmap[cp]].draw(recording)
            pen = TTGlyphPen(None)
            recording.replay(TransformPen(pen, (factor, 0, 0, factor, 0, 0)))
            name = "m%04X" % cp
            glyphs[name] = pen.glyph()
            glyphs[name].recalcBounds(None)
            metrics[name] = (round(donor["hmtx"][cmap[cp]][0] * factor), getattr(glyphs[name], "xMin", 0))
            mapping[cp] = name
        left -= set(take)
        counts[key] = len(take)
    order = font.getGlyphOrder() + list(glyphs)
    for name, glyph in glyphs.items():
        font["glyf"].glyphs[name] = glyph
        font["hmtx"].metrics[name] = metrics[name]
    font.setGlyphOrder(order)
    font["glyf"].setGlyphOrder(order)
    font["maxp"].numGlyphs = len(order)
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap.update(mapping)
    return counts, left


def set_metrics(font, ascent, descent):
    """The line height of the game's text (GDI: usWinAscent + usWinDescent) = Alegreya Sans' 1.448 em."""
    scale = font["head"].unitsPerEm / 1000
    ascent, descent = round(ascent * scale), round(descent * scale)
    os2, hhea = font["OS/2"], font["hhea"]
    os2.usWinAscent = os2.sTypoAscender = hhea.ascent = ascent
    os2.usWinDescent = descent
    os2.sTypoDescender = hhea.descent = -descent
    os2.sTypoLineGap = hhea.lineGap = 0


def raise_tones(font, units):
    """The game never applies the font's mark positioning, so a tone mark lands on an upper vowel. Draw it above, always.
    The hints of these five glyphs snap to the old height and push them past the ascent, where GDI cuts them off, so they go."""
    cmap, glyf = font.getBestCmap(), font["glyf"]
    for cp in range(0x0E48, 0x0E4D):
        glyph = glyf[cmap[cp]]
        if glyph.isComposite():
            raise SystemExit("tone mark %04X is a composite glyph" % cp)
        glyph.coordinates.translate((0, round(units * font["head"].unitsPerEm / 1000)))
        glyph.removeHinting()
        glyph.recalcBounds(glyf)


def rename(font, family, style, copyrights, note):
    name = font["name"]
    version = name.getDebugName(5) or ""
    replaced = {0, 1, 2, 3, 4, 5, 6, 10, 16, 17, 18, 21, 22, 25}
    name.names = [r for r in name.names if r.nameID not in replaced and r.nameID < 256 and r.platformID == 3 and r.langID == 0x409]
    postscript = family.replace(" ", "") + "-" + style
    values = {0: "\n".join(copyrights), 1: family, 2: style, 3: "1.000;BetterUIX;" + postscript, 4: family + " " + style,
              5: "Version 1.000; based on " + version, 6: postscript, 10: note}
    for name_id, value in values.items():
        name.setName(value, name_id, 3, 1, 0x409)
    bold = style == "Bold"
    font["OS/2"].usWeightClass = 700 if bold else 400
    font["OS/2"].fsSelection = (font["OS/2"].fsSelection & ~0x61) | (0x20 if bold else 0x40)
    font["head"].macStyle = 1 if bold else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--cache", default=os.path.join(HERE, "cache"))
    parser.add_argument("--out", default=os.path.join(REPO, "BetterUIX", "assets", "betteruix", "fonts-lang"))
    which = parser.add_mutually_exclusive_group()
    which.add_argument("--only", default=",".join(SHIPPED), help="languages, comma-separated (default: %(default)s)")
    which.add_argument("--chinese", action="store_const", dest="only", const=",".join(CHINESE), help="the two fonts that are not shipped")
    args = parser.parse_args()
    with open(os.path.join(HERE, "sources.json"), encoding="utf-8") as handle:
        sources = json.load(handle)

    def open_source(key):
        return TTFont(fetch(args.cache, sources, key), recalcTimestamp=False)

    def licence(key):
        with open(fetch(args.cache, sources, key), encoding="utf-8") as handle:
            first, _, rest = handle.read().replace("\r\n", "\n").partition("\n")
        return first.strip(), rest

    donor_licence = {"noto-sans": "noto-sans-ofl", "noto-sc": "noto-cjk-ofl", "noto-tc": "noto-cjk-ofl", "noto-jp": "noto-cjk-ofl", "noto-kr": "noto-cjk-ofl"}
    for language in args.only.split(","):
        spec = FONTS[language]
        family = FAMILY + spec["suffix"]
        wanted = read_merge_list(language)
        copyright_line, licence_body = licence(spec["ofl"])
        copyrights = [copyright_line]
        folder = os.path.join(args.out, language)
        os.makedirs(folder, exist_ok=True)
        for style, (base, weight, donors) in spec["styles"].items():
            font = open_source(base)
            original = font["name"].getDebugName(16) or font["name"].getDebugName(1)
            if weight is not None:
                original = "Noto Sans " + spec["suffix"]
                font = instance(font, weight)
            subset(font, list(font.getBestCmap()))
            counts, left = merge(font, wanted, donors, open_source)
            if spec.get("raise_tones"):
                raise_tones(font, spec["raise_tones"])
            set_metrics(font, spec["ascent"], spec["descent"])
            for key in counts:
                line = licence(donor_licence[key])[0]
                if line not in copyrights:
                    copyrights.append(line)
            rename(font, family, style, copyrights, "Modified version of %s for the Vintage Story mod BetterUIX: renamed, trimmed, "
                   "with characters merged from the Noto fonts." % original)
            path = os.path.join(folder, family.replace(" ", "") + "-" + style + ".ttf")
            font["OS/2"].recalcUnicodeRanges(font)
            font.save(path)
            print("%s %s: %d bytes, %d glyphs, merged %s%s" % (language, os.path.basename(path), os.path.getsize(path), len(font.getGlyphOrder()), counts,
                  ", NOT FOUND " + " ".join("%04X" % c for c in sorted(left)) if left else ""), flush=True)
        with open(os.path.join(folder, "OFL.txt"), "w", encoding="utf-8", newline="\r\n") as handle:
            handle.write("\n".join(copyrights) + "\n" + licence_body)


if __name__ == "__main__":
    main()
