"""Adds the Turkish letters Fredoka Bold lacks: İ Ş ş Ğ ğ.

The font has I, S, s, G, g and the marks (dot above, cedilla, breve), and
already builds Ç ç Ü ü from them, so the missing five are built the same way:
composite glyphs, a base letter plus a mark, placed like the font places its
own (Ç's cedilla, Ü's raised dieresis). Without them TextMeshPro draws these
letters from the thin LiberationSans fallback, and "SEVİYE" shows a stray İ.

The font is under the SIL Open Font License with no reserved name, which
allows this change (Assets/Fonts/Fredoka/OFL.txt).

Needs fontTools (pip install fonttools). Safe to run again: letters the font
already has are left alone.

    python ArtSource/add_turkish_glyphs.py
"""
import sys
from pathlib import Path

from fontTools.pens.boundsPen import BoundsPen
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._g_l_y_f import Glyph, GlyphComponent

FONT = Path(__file__).resolve().parent.parent / "Assets/Fonts/Fredoka/Fredoka-Bold.ttf"

# Ü lifts the lower-case dieresis by this much over a capital; marks on the
# other capitals start where Ü's dieresis does.
CAP_LIFT = 200


def bounds(font, name):
    pen = BoundsPen(font.getGlyphSet())
    font.getGlyphSet()[name].draw(pen)
    return pen.bounds


def centre(font, name):
    x0, _, x1, _ = bounds(font, name)
    return (x0 + x1) / 2


def component(name, x, y):
    c = GlyphComponent()
    c.glyphName = name
    c.x, c.y = int(round(x)), int(round(y))
    c.flags = 0x4  # ROUND_XY_TO_GRID, like the font's own composites
    return c


def add(font, codepoint, name, base, mark, dx, dy):
    cmap = font.getBestCmap()
    if codepoint in cmap:
        return False
    glyf, hmtx = font["glyf"], font["hmtx"]

    g = Glyph()
    g.numberOfContours = -1
    g.components = [component(base, 0, 0), component(mark, dx, dy)]
    glyf[name] = g
    order = font.getGlyphOrder()
    if name not in order:
        font.setGlyphOrder(order + [name])
    g.recalcBounds(glyf)
    hmtx[name] = (hmtx[base][0], g.xMin)

    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap[codepoint] = name
    return True


def main():
    font = TTFont(FONT)
    cmap = font.getBestCmap()
    dot, cedilla, breve = cmap[0x307], cmap[0x327], cmap[0x306]
    cap_mark_bottom = bounds(font, cmap[0x308])[1] + CAP_LIFT

    def lift(mark):
        return cap_mark_bottom - bounds(font, mark)[1]

    # Ç sits its cedilla this far right of the letter's middle; ç likewise.
    cap_nudge = 200 - (centre(font, "C") - centre(font, cedilla))
    low_nudge = 120 - (centre(font, "c") - centre(font, cedilla))

    def over(base, mark):
        return centre(font, base) - centre(font, mark)

    added = [
        add(font, 0x130, "Idotaccent", "I", dot, over("I", dot), lift(dot)),
        add(font, 0x15E, "Scedilla", "S", cedilla, over("S", cedilla) + cap_nudge, 10),
        add(font, 0x15F, "scedilla", "s", cedilla, over("s", cedilla) + low_nudge, 0),
        add(font, 0x11E, "Gbreve", "G", breve, over("G", breve), lift(breve)),
        add(font, 0x11F, "gbreve", "g", breve, over("g", breve), 0),
    ]
    if not any(added):
        print("nothing to add")
        return 0
    font.save(FONT)
    print(f"added {sum(added)} glyphs to {FONT.name}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
