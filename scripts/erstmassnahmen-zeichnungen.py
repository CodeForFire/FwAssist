"""Draw the Erstmaßnahmen helper's picture (#281) and write it as XAML.

Usage: erstmassnahmen-zeichnungen.py src/Helpers/Erstmassnahmen/FwAssist.Helpers.Erstmassnahmen.Ui/Drawings/Erstmassnahmenzeichnungen.axaml [<svg-dir>]

Every shape is constructed here in code from the distances the helper states, FwDV 500 (2022)
1.5.3.5 and 4.4.2.1. Nothing is traced or copied from its figure. All distances count from the
Schadenobjekt. The Übergangsbereich is no ring: it is an area beside the Gefahrenbereich, on the
side the wind comes from, inside the Absperrbereich.

The picture is written as a small SVG (into <svg-dir>, if given) and turned into an Avalonia
ControlTemplate by the same code as the Motorsäge's pictures, which this script loads from
motorsaege-zeichnungen.py. A tool for whoever changes the picture, not a build step.

Style as the Motorsäge's: white ground, ink, labels 13 px on a picture 360 px wide. The zones have
the colours of the Dekon-Platz (Zone…Brush in Theme/Tokens.axaml).
"""
import importlib.util
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True  # no __pycache__ beside the scripts
_spec = importlib.util.spec_from_file_location("motorsaege_zeichnungen", Path(__file__).with_name("motorsaege-zeichnungen.py"))
ms = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ms)

INK, MUTED = ms.INK, ms.MUTED
text, line, dim = ms.text, ms.line, ms.dim
ROT, GELB, GRUEN, PAPER = "#C71E12", "#FFB23E", "#37D17C", "#FFFFFF"


def disc(x, y, r, fill, stroke=INK, width=1.2):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}" stroke="{stroke}" stroke-width="{width}"/>'


def light_dim(x1, y1, x2, y2):
    """A white dimension line on red, a tick at its end."""
    return line(x1, y1, x2, y2, PAPER, 1.6) + line(x2 - 1, y2 - 5, x2 - 1, y2 + 5, PAPER, 1.6)


def sector(cx, cy, r, a1, a2):
    """The points of a circle's sector, in degrees."""
    steps = 16
    arc = [math.radians(a1 + (a2 - a1) * k / steps) for k in range(steps + 1)]
    return f"{cx},{cy} " + " ".join(f"{cx + r * math.cos(a):.1f},{cy + r * math.sin(a):.1f}" for a in arc)


def star(cx, cy, r):
    """A burst, the sign for an explosion."""
    pts = []
    for k in range(20):
        a, q = k * math.pi / 10, r if k % 2 == 0 else r * 0.55
        pts.append(f"{cx + q * math.cos(a):.1f},{cy + q * math.sin(a):.1f}")
    return f'<polygon points="{" ".join(pts)}" fill="{GELB}" stroke="{INK}" stroke-width="1"/>'


# Above: 100 m = 112 px. Below: 1000 m = 118 px, and beside it the picture above to that scale.
def bereiche():
    cx, cy, r = 236, 120, 112
    b = [disc(cx, cy, r, GRUEN)]
    b.append(f'<polygon points="{sector(cx, cy, 98, 152, 208)}" fill="{GELB}" stroke="{INK}" stroke-width="1.2"/>')
    b.append(disc(cx, cy, r / 2, ROT))
    b.append(text(cx, cy - 86, "GRÜN", 13, "middle", "bold"))
    b.append(text(cx, cy - 69, "Absperrbereich", 13, "middle"))
    b.append(text(cx, cy - 31, "ROT", 13, "middle", "bold", PAPER))
    b.append(text(cx, cy - 13, "Gefahrenbereich", 13, "middle", fill=PAPER))
    b.append(text(cx - 76, cy + 5, "GELB", 13, "middle", "bold"))
    b.append(light_dim(cx, cy, cx + r / 2, cy))
    b.append(text(cx + 25, cy + 18, "50 m", 13, "middle", fill=PAPER))
    b.append(line(cx, cy, cx, cy + r / 2, PAPER, 1.6))
    b.append(line(cx, cy + r / 2, cx, cy + r, INK, 1.6) + line(cx - 5, cy + r - 1, cx + 5, cy + r - 1, INK, 1.6))
    b.append(text(cx + 8, cy + 84, "100 m", 13))
    b.append(disc(cx, cy, 5, INK, PAPER, 1.5))
    b.append(text(8, 24, "Wind", 13))
    b.append(f'<path d="M8,36 L84,36" stroke="{INK}" stroke-width="2.5" fill="none" marker-end="url(#a)"/>')
    b.append(text(8, cy - 13, "Übergangs-", 13))
    b.append(text(8, cy + 4, "bereich,", 13))
    b.append(text(8, cy + 21, "wenn nötig", 13))
    b.append(line(82, cy, cx - 97, cy, INK, 1.2))
    b.append(disc(14, 214, 5, INK))
    b.append(text(25, 219, "Schadenobjekt", 13))

    b.append(line(8, 244, 352, 244, ms.GREY, 1))
    b.append(text(180, 264, "Größere Mengen Explosivstoffe:", 13, "middle", "bold"))
    b.append(text(180, 281, "10-mal so weit, jede Deckung nutzen", 13, "middle"))
    cy, r = 412, 118
    b.append(disc(cx, cy, r, GRUEN))
    b.append(disc(cx, cy, r / 2, ROT))
    b.append(text(cx, cy - 88, "GRÜN", 13, "middle", "bold"))
    b.append(text(cx, cy - 71, "Absperrbereich", 13, "middle"))
    b.append(text(cx, cy - 34, "ROT", 13, "middle", "bold", PAPER))
    b.append(text(cx, cy - 17, "Gefahrenbereich", 13, "middle", fill=PAPER))
    b.append(light_dim(cx, cy, cx + r / 2, cy))
    b.append(text(cx + 32, cy + 18, "500 m", 13, "middle", fill=PAPER))
    b.append(line(cx, cy, cx, cy + r / 2, PAPER, 1.6))
    b.append(line(cx, cy + r / 2, cx, cy + r, INK, 1.6) + line(cx - 5, cy + r - 1, cx + 5, cy + r - 1, INK, 1.6))
    b.append(text(cx + 8, cy + 88, "1000 m", 13))
    b.append(star(cx, cy, 12))
    b.append(text(52, cy - 38, "zum Vergleich", 13, "middle"))
    b.append(text(52, cy - 21, "wie oben:", 13, "middle"))
    b.append(disc(52, cy, r / 10, GRUEN, INK, 1))
    b.append(disc(52, cy, r / 20, ROT, INK, 0.8))
    b.append(text(52, cy + 30, "100 m", 13, "middle"))
    return ("Bereiche", (0, 0, 360, 540), "\n".join(b),
            "Bereiche um das Schadenobjekt: rot Gefahrenbereich 50 m, grün Absperrbereich 100 m, "
            "gelb Übergangsbereich am roten Bereich auf der Seite, von der der Wind kommt. "
            "Größere Mengen Explosivstoffe: 500 m und 1000 m, 10-mal so weit")


def main():
    out = sys.argv[1]
    svg_dir = sys.argv[2] if len(sys.argv) > 2 else None
    key, view, body, title = bereiche()
    if svg_dir:
        Path(svg_dir).mkdir(parents=True, exist_ok=True)
        Path(svg_dir, key + ".svg").write_text(ms.svg_text(view, body, title), encoding="utf-8")
    head = ("<!-- Generated by scripts/erstmassnahmen-zeichnungen.py: the Erstmaßnahmen helper's picture\n"
            "     (#281), drawn for this app from the distances it states. Nothing is traced or copied\n"
            "     from a source. Regenerate rather than edit by hand. The picture keeps its own colours\n"
            "     and light ground in both themes. -->\n"
            '<ResourceDictionary xmlns="https://github.com/avaloniaui"\n'
            '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">\n')
    Path(out).parent.mkdir(parents=True, exist_ok=True)
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(head + ms.xaml(key, view, body, title) + "\n</ResourceDictionary>\n")


if __name__ == "__main__":
    main()
