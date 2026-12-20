import sys
from pathlib import Path

from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

OUTPUT = Path(__file__).resolve().parents[2] / "Assets/TextMesh Pro/Fonts/Piazzolla"
WORD_SPACES = {"Medium": (500, 210), "Bold": (700, 215), "Black": (900, 220)}

for style, (weight, word_space) in WORD_SPACES.items():
    font = instancer.instantiateVariableFont(TTFont(sys.argv[1]), {"wght": weight, "opsz": 30})
    names = font["name"]
    family = "Piazzolla" if style == "Bold" else f"Piazzolla {style}"
    labels = {1: family, 2: "Bold" if style == "Bold" else "Regular", 3: f"Piazzolla-{style}", 4: f"Piazzolla {style}", 6: f"Piazzolla-{style}", 16: "Piazzolla", 17: style}
    for name_id, label in labels.items():
        names.removeNames(nameID=name_id)
        names.setName(label, name_id, 3, 1, 0x409)
    names.removeNames(nameID=25)
    font["OS/2"].usWeightClass = weight
    if "STAT" in font:
        del font["STAT"]
    header, metrics = font["hhea"], font["OS/2"]
    header.ascent = metrics.sTypoAscender = 900
    header.descent = metrics.sTypoDescender = -260
    header.lineGap = metrics.sTypoLineGap = 40
    for character in (0x20, 0xA0):
        glyph = font.getBestCmap()[character]
        font["hmtx"][glyph] = (word_space, font["hmtx"][glyph][1])
    font.save(OUTPUT / f"Piazzolla-{style}.ttf")
