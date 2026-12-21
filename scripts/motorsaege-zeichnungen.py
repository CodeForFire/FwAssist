"""Draw the Motorsäge helper's pictures (#122) and write them as XAML.

Usage: motorsaege-zeichnungen.py src/Helpers/Motorsaege/FwAssist.Helpers.Motorsaege.Ui/Drawings/Motorsaegezeichnungen.axaml [<svg-dir>]

Every shape is constructed here in code from the values the helper states, with the Bavarian
measures throughout (Fallkerb 1/5 bis 1/3 Ø at 45° bis 60°, Bruchleiste at least 1/10 Ø,
Bruchstufe 1/10 Ø). Nothing is traced or copied from a source's pictures.

Each picture is written as a small SVG (into <svg-dir>, if given, to look at it in a browser
with Barlow installed), then turned into an Avalonia ControlTemplate by the converter of
sandsack-zeichnungen.py: shapes become Paths, labels become TextBlocks. Before that, this script
replaces its arrowhead markers with drawn heads and folds fill-opacity into the colour, the two
things that converter does not know. A tool for whoever changes a picture, not a build step; it
needs nothing beyond the standard library.

Style as the Seilwinde's Umlenkzeichnungen: white ground, ink, cuts in red, wood in brown, a
Bruchleiste in amber, labels 13 to 14 px on a picture 360 px wide.
"""
import importlib.util
import math
import os
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.dont_write_bytecode = True  # no __pycache__ beside the scripts
_spec = importlib.util.spec_from_file_location("sandsack_zeichnungen", Path(__file__).with_name("sandsack-zeichnungen.py"))
conv = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(conv)

INK = "#1F2329"
RED = "#C9372C"
# Red for a label on wood: RED reaches only 2.8:1 there, this 5:1 (DrawingContrastTests).
RED_ON_WOOD = "#86211A"
WOOD = "#D9B98A"
WOOD_DARK = "#4A3210"
BAND = "#FFB23E"
GREY = "#8A94A6"
MUTED = "#5B6472"

# The arrowhead of each marker: its colour. Sized as an SVG marker 7 stroke widths long.
MARKERS = {"a": INK, "r": RED}

PICTURES = []


def text(x, y, s, size=13, anchor="start", weight="normal", fill=INK):
    return f'<text x="{x}" y="{y}" font-size="{size}" text-anchor="{anchor}" font-weight="{weight}" fill="{fill}">{s}</text>'


def line(x1, y1, x2, y2, stroke=INK, width=2, extra=""):
    return f'<path d="M{x1},{y1} L{x2},{y2}" stroke="{stroke}" stroke-width="{width}" fill="none" {extra}/>'


def dim(x1, y1, x2, y2):
    """A dimension line with arrows at both ends."""
    return line(x1, y1, x2, y2, INK, 1.2, 'marker-start="url(#a)" marker-end="url(#a)"')


def badge(x, y, n, fill=INK):
    return f'<circle cx="{x}" cy="{y}" r="10" fill="{fill}"/>' + text(x, y + 4.5, str(n), 13, "middle", "bold", "#FFFFFF")


# The file names the pictures were drawn under, their keys in the XAML and what each shows: the
# title is the comment above the template and the same words as its AutomationProperties.Name.
NAMES = {
    "01-musterstock": ("Musterstock", "Musterstock: Fallkerb 1/5 bis 1/3 Ø tief mit Dach 45° bis 60°, Bruchleiste mindestens 1/10 Ø, Bruchstufe 1/10 Ø"),
    "02-stuetzbandtechnik": ("Stuetzband", "Stützbandtechnik, Stock von oben: Fallkerb, Stechschnitt hinter der Bruchleiste, Keil, zuletzt das Stützband"),
    "03-haltebandtechnik": ("Halteband", "Haltebandtechnik beim Vorhänger, Stock von oben: Fallkerb, Stechschnitt, zuletzt das Halteband schräg von oben"),
    "04-schraegschnitt": ("Schraegschnitt", "Schrägschnitt im Schwachholz: ein Schnitt mit 20° bis 45°"),
    "05-druckseite-zugseite": ("Spannung", "Druckseite und Zugseite: zuerst die Druckseite, dann vorsichtig die Zugseite"),
    "06-wurzelteller": ("Wurzelteller", "Wurzelteller: das Sicherungsstück mindestens so lang wie der Wurzelteller hoch ist"),
    "07-fallbereich-rueckweiche": ("Fallbereich", "Gefahrenbereich mit doppelter Baumlänge, Rückweichen schräg nach hinten"),
    "08-faellheberschnitt": ("Faellheberschnitt", "Fällheberschnitt: Fallkerb, Fällschnitt 2/3 Ø, Fällheber, Rest des Fällschnitts"),
    "09-baumhoehe-meterstab": ("Baumhoehe", "Baumhöhe mit dem Meterstab schätzen"),
    "10-seilunterstuetzt-negative-bruchstufe": ("Seilunterstuetzt", "Seilunterstützte Fällung: Fällschnitt unter der Fallkerbsohle, die negative Bruchstufe"),
    "11-faecherschnitt": ("Faecherschnitt", "Fächerschnitt mit Kontrollschnitt, Stock von oben"),
    "12-herzstechschnitt": ("Herzstechschnitt", "Herzstechschnitt, Stock von oben: das Herz, dann eine Seite, Keile, dann die andere Seite"),
    "13-seithaenger": ("Seithaenger", "Seithänger nach rechts, Stock von oben: Fällschnitt von der Druckseite, Bruchleiste auf der Zugseite breiter"),
    "14-stufenschnitt": ("Stufenschnitt", "Stufenschnitt: von unten anschneiden, von oben trennen, Stummel am Astring entfernen"),
    "15-kerbschnitt": ("Kerbschnitt", "Kerbschnitt am kopflastigen Ast: Fallkerb, Trennschnitt mit Bruchleiste, Stummel entfernen"),
    "16-gegenschnitt": ("Gegenschnitt", "Gegenschnitt: zwei Schnitte gegeneinander versetzt, dann das Stück abbrechen und werfen"),
    "17-rigging": ("Rigging", "Einfaches Rigging: Umlenkpunkt über dem Stück, Ablassseil, Bremse am Stammfuß mit Halbmastwurf"),
}


def save(name, w, h, body):
    key, title = NAMES[name]
    PICTURES.append((key, (0, 0, w, h), body, title))


# 1 Regelfälltechnik, side view. Ø 110 px; Fallkerb 0.27 Ø deep, Dach at 50°; Bruchleiste and
# Bruchstufe 1/10 Ø each. Falls to the left.
def regelfaelltechnik():
    left, right = 122, 232
    d = right - left
    sohle_y = 214
    depth = 0.27 * d
    sehne_x = left + depth
    dach_top = sohle_y - depth * math.tan(math.radians(50))
    stufe = max(d / 10, 11)
    leiste = max(d / 10, 11)
    faell_y = sohle_y - stufe
    b = ""
    b += line(0, 250, 360, 250, MUTED, 2)
    b += (
        f'<path d="M{left},40 L{right},40 L{right},250 L{left},250 L{left},{sohle_y} L{sehne_x},{sohle_y} '
        f'L{left},{dach_top} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    )
    b += f'<path d="M{left},40 q27.5,-9 55,0 t55,0" fill="none" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="M{left},{dach_top} L{sehne_x},{sohle_y} L{left},{sohle_y}" fill="none" stroke="{INK}" stroke-width="2.5"/>'
    b += f'<rect x="{sehne_x}" y="{faell_y}" width="{leiste}" height="{stufe}" fill="{BAND}" stroke="{INK}" stroke-width="1"/>'
    b += line(sehne_x + leiste, faell_y, right, faell_y, RED, 3.5)
    b += line(108, 80, 20, 80, INK, 3, 'marker-end="url(#a)"')
    b += text(20, 70, "Fällrichtung", 14, weight="bold")
    b += text(8, dach_top - 10, "Fallkerbdach", 14)
    b += text(8, dach_top + 7, "45° bis 60°", 14, weight="bold")
    b += text(8, sohle_y - 2, "Fallkerbsohle", 14)
    b += dim(left, 232, sehne_x, 232)
    b += line(sehne_x - 10, 238, 70, 258, INK, 1.2)
    b += text(8, 272, "Fallkerbtiefe 1/5 bis 1/3 Ø", 14, weight="bold")
    b += line(sehne_x + leiste / 2, faell_y, 177, 130, INK, 1.2)
    b += text(177, 108, "Bruchleiste", 14, "middle", weight="bold")
    b += text(177, 124, "mind. 1/10 Ø", 14, "middle", weight="bold")
    b += text(240, faell_y - 6, "Fällschnitt", 14, fill=RED, weight="bold")
    # Bruchstufe: the Sohle's level carried across, and a bracket between it and the Fällschnitt
    b += line(sehne_x, sohle_y, 252, sohle_y, INK, 1, 'stroke-dasharray="3,3"')
    b += line(244, faell_y, 252, faell_y, INK, 1.5)
    b += line(244, sohle_y, 252, sohle_y, INK, 1.5)
    b += line(248, faell_y, 248, sohle_y, INK, 1.5)
    b += text(254, sohle_y + 14, "Bruchstufe", 14)
    b += text(254, sohle_y + 30, "1/10 Ø", 14, weight="bold")
    b += dim(left, 290, right, 290)
    b += text(177, 310, "Ø Stammdurchmesser", 14, "middle")
    save("01-musterstock", 360, 320, b)


def segment(cx, cy, r, y1, y2):
    """The part of the circle between the horizontal lines y1 < y2, as one path."""
    def half(y):
        return math.sqrt(max(r * r - (y - cy) ** 2, 0.0))
    a, c = half(y1), half(y2)
    return (f"M{cx - a},{y1} L{cx + a},{y1} A{r},{r} 0 0 1 {cx + c},{y2} "
            f"L{cx - c},{y2} A{r},{r} 0 0 1 {cx - a},{y1} Z")


# 2/3 Stütz- and Haltebandtechnik, the stump seen from above. Fällrichtung up.
def stumpf(name, band_name, legend, extra, note, keil):
    cx, cy, r = 180, 175, 100
    d = 2 * r
    top = cy - r
    sehne = top + 0.27 * d
    leiste = sehne + d / 10
    band_top = cy + r - 0.2 * d
    b = ""
    b += f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#FFFFFF" stroke="{WOOD_DARK}" stroke-width="2" stroke-dasharray="6,5"/>'
    b += f'<path d="{segment(cx, cy, r, sehne, leiste)}" fill="{BAND}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="{segment(cx, cy, r, leiste, band_top)}" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="{segment(cx, cy, r, band_top, cy + r - 0.001)}" fill="#BFC6D1" stroke="{WOOD_DARK}" stroke-width="2"/>'
    hw = math.sqrt(r * r - (leiste - cy) ** 2)
    hb = math.sqrt(r * r - (band_top - cy) ** 2)
    # the Stechschnitt: one kerf from the Bruchleiste back to the band, drawn as a red outline
    b += f'<path d="M{cx - hw},{leiste} L{cx + hw},{leiste}" stroke="{RED}" stroke-width="3"/>'
    b += f'<path d="M{cx - hb},{band_top} L{cx + hb},{band_top}" stroke="{RED}" stroke-width="3" stroke-dasharray="7,4"/>'
    b += line(cx, 60, cx, 14, INK, 3, 'marker-end="url(#a)"')
    b += text(cx + 10, 30, "Fällrichtung", 14, weight="bold")
    b += text(cx, sehne - 16, "Fallkerb", 14, "middle", fill=MUTED)
    b += text(8, sehne + 6, "Bruchleiste", 14, weight="bold")
    b += text(8, sehne + 22, "1/10 Ø", 14, weight="bold")
    b += line(78, sehne + 12, cx - 76, (sehne + leiste) / 2, INK, 1.2)
    b += text(cx, (leiste + band_top) / 2 - 4, "Fällschnitt als", 14, "middle", fill=RED_ON_WOOD, weight="bold")
    b += text(cx, (leiste + band_top) / 2 + 13, "Stechschnitt", 14, "middle", fill=RED_ON_WOOD, weight="bold")
    b += text(cx, band_top + 24, band_name, 14, "middle", weight="bold")
    b += badge(cx + 62, sehne - 20, 1)
    b += badge(cx + 108, (leiste + band_top) / 2, 2)
    if keil:
        # wedge driven into the kerf from the back, beside the band
        kx, ky = cx + 70, band_top - 4
        b += f'<path d="M{kx + 40},{ky - 9} L{kx + 40},{ky + 9} L{kx - 4},{ky} Z" fill="{GREY}" stroke="{INK}" stroke-width="1.5"/>'
        b += text(kx + 46, ky + 5, "Keil", 14, weight="bold")
        b += badge(kx + 92, ky, 3)
    n_last = 4 if keil else 3
    b += line(cx, cy + r + 34, cx, cy + r + 6, RED, 3.5, 'marker-end="url(#r)"')
    b += badge(cx + 22, cy + r + 22, n_last)
    b += extra
    y = cy + r + 70
    for n, s in enumerate(legend, start=1):
        b += badge(18, y - 5, n)
        b += text(36, y, s, 14)
        y += 26
    b += text(8, y + 4, note, 14, fill=MUTED)
    save(name, 360, y + 16, b)


def stuetzband():
    stumpf(
        "02-stuetzbandtechnik",
        "Stützband",
        [
            "Fallkerb anlegen",
            "Stechschnitt, Bruchleiste stehen lassen",
            "Keil setzen",
            "Warnruf, Stützband von hinten durchtrennen",
        ],
        "",
        "Normalbaum und leichter Rückhänger",
        keil=True,
    )


def halteband():
    stumpf(
        "03-haltebandtechnik",
        "Halteband",
        [
            "Fallkerb anlegen",
            "Stechschnitt, Bruchleiste stehen lassen",
            "Warnruf, Halteband schräg von oben durchtrennen",
        ],
        "",
        "Vorhänger: Der Baum fällt sofort. Gleich weg.",
        keil=False,
    )


# 4 Schrägschnitt im Schwachholz: one cut at 30°, rising to the right.
def schraegschnitt():
    t = math.tan(math.radians(30))
    x0, x1, base = 165, 195, 200

    def y(x):
        return base - (x - x0) * t

    b = ""
    b += line(0, 240, 360, 240, MUTED, 2)
    gap = 5
    b += f'<path d="M{x0},30 L{x1},30 L{x1},{y(x1) - gap} L{x0},{y(x0) - gap} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="M{x0},{y(x0)} L{x1},{y(x1)} L{x1},240 L{x0},240 Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += line(120, y(120), 270, y(270), RED, 3.5)
    vx = 205
    b += line(vx, y(vx), 290, y(vx), INK, 1.2, 'stroke-dasharray="4,3"')
    r = 46
    b += (f'<path d="M{vx + r},{y(vx)} A{r},{r} 0 0 0 {vx + r * math.cos(math.radians(30))},{y(vx) - r * math.sin(math.radians(30))}" '
          f'fill="none" stroke="{INK}" stroke-width="1.5"/>')
    b += text(258, y(vx) - 8, "20° bis 45°", 14, weight="bold")
    b += text(8, y(120) + 6, "Fällschnitt", 14, fill=RED, weight="bold")
    b += line(150, 70, 100, 120, INK, 3, 'marker-end="url(#a)"')
    b += text(8, 52, "Stamm gleitet von", 14)
    b += text(8, 69, "der Schiene ab", 14)
    b += text(8, 268, "Schwachholz bis etwa 12 cm BHD", 14, weight="bold")
    b += text(8, 286, "Nach dem Schnitt zur Seite treten.", 14)
    b += text(8, 304, "BHD: Durchmesser in 1,30 m Höhe", 14, fill=MUTED)
    save("04-schraegschnitt", 360, 314, b)


# 5 Druckseite und Zugseite, two stems lying under tension.
def spannung():
    b = ""

    def panel(y0, title, sag, cuts, danger):
        p = text(8, y0 + 16, title, 14, weight="bold")
        if sag:
            # lies on both ends, sags in the middle
            p += f'<path d="M20,{y0 + 60} Q180,{y0 + 110} 340,{y0 + 60} L340,{y0 + 90} Q180,{y0 + 140} 20,{y0 + 90} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
            p += f'<path d="M30,{y0 + 91} L46,{y0 + 124} L14,{y0 + 124} Z" fill="{GREY}" stroke="{INK}"/>'
            p += f'<path d="M330,{y0 + 91} L346,{y0 + 124} L314,{y0 + 124} Z" fill="{GREY}" stroke="{INK}"/>'
            p += line(0, y0 + 124, 360, y0 + 124, MUTED, 2)
            top, bottom = "Druckseite", "Zugseite"
            ty, by = y0 + 66, y0 + 142
        else:
            # lies on one support in the middle, the free end hangs down
            p += f'<path d="M20,{y0 + 96} Q150,{y0 + 52} 340,{y0 + 104} L340,{y0 + 134} Q150,{y0 + 82} 20,{y0 + 126} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
            p += f'<path d="M150,{y0 + 105} L166,{y0 + 138} L134,{y0 + 138} Z" fill="{GREY}" stroke="{INK}"/>' + line(0, y0 + 138, 360, y0 + 138, MUTED, 2)
            top, bottom = "Zugseite", "Druckseite"
            ty, by = y0 + 58, y0 + 150
        p += text(180, ty, top, 13, "middle", "bold")
        p += text(180, by, bottom, 13, "middle", "bold")
        for n, (x, ya, yb) in enumerate(cuts, start=1):
            p += line(x, ya, x, yb, RED, 3)
            p += badge(x + (16 if n == 1 else -16), (ya + yb) / 2, n, RED)
        p += text(8, y0 + 172, danger, 13, fill=RED)
        return p

    b += panel(0, "Liegt an beiden Enden auf", True, [(250, 77, 94), (262, 113, 97)], "Gefahr: Stamm schlägt nach unten")
    b += panel(190, "Liegt in der Mitte auf, Ende frei", False, [(250, 190 + 117, 190 + 101), (262, 190 + 81, 190 + 97)], "Gefahr: Stamm schlägt hoch")
    b += text(8, 400, "Immer zuerst in die Druckseite sägen (Klemmgefahr),", 13)
    b += text(8, 417, "dann gefühlvoll in die Zugseite. Bei Spannung zur", 13)
    b += text(8, 434, "Seite: auf der Druckseite stehen.", 13)
    save("05-druckseite-zugseite", 360, 446, b)


# 6 Wurzelteller: Sicherungsstück at least as long as the Wurzelteller is high.
def wurzelteller():
    g = 240
    top = 110
    b = ""
    b += line(0, g, 360, g, MUTED, 2)
    b += f'<path d="M98,{g} L98,{g + 18} L158,{g + 18} L158,{g}" fill="#E9E2D6" stroke="{MUTED}" stroke-width="1"/>'
    b += f'<path d="M112,{top} C92,{top + 30} 90,{g - 40} 106,{g} L150,{g} C164,{g - 40} 162,{top + 30} 144,{top} Z" fill="#8C6A3F" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<rect x="150" y="160" width="210" height="34" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    cut = 300
    b += line(cut, 154, cut, 200, RED, 3.5)
    b += text(cut, 146, "Trennschnitt", 14, "middle", fill=RED, weight="bold")
    b += dim(160, 216, cut, 216)
    b += text((160 + cut) / 2, 234, "l", 15, "middle", weight="bold")
    b += line(56, top, 112, top, INK, 1, 'stroke-dasharray="3,3"')
    b += dim(64, top, 64, g)
    b += text(72, 180, "h", 15, weight="bold")
    b += line(128, top + 12, 300, 40, INK, 2)
    b += f'<circle cx="306" cy="38" r="7" fill="{GREY}" stroke="{INK}"/>'
    b += text(214, 104, "Seil, gespannt", 14)
    b += f'<rect x="4" y="{top}" width="44" height="{g - top}" fill="{RED}" fill-opacity="0.18"/>'
    b += text(8, 76, "Niemand hinter", 14, fill=RED, weight="bold")
    b += text(8, 93, "dem Wurzelteller", 14, fill=RED, weight="bold")
    b += text(8, 284, "Sicherungsstück l mindestens so lang,", 14, weight="bold")
    b += text(8, 301, "wie der Wurzelteller hoch ist (h).", 14, weight="bold")
    b += text(8, 321, "Wurzelteller vor dem Trennschnitt sichern:", 14)
    b += text(8, 338, "Er kann in die Grube zurückklappen.", 14)
    save("06-wurzelteller", 360, 350, b)


# 7 Fallbereich and Rückweiche, from above.
def fallbereich():
    cx, cy = 180, 200
    b = ""
    b += f'<circle cx="{cx}" cy="{cy}" r="160" fill="{RED}" fill-opacity="0.06" stroke="{RED}" stroke-width="2" stroke-dasharray="8,6"/>'
    b += f'<circle cx="{cx}" cy="{cy}" r="34" fill="#DCE8D2" stroke="#5B7A46" stroke-width="1.5"/>'
    b += f'<circle cx="{cx}" cy="{cy}" r="7" fill="{WOOD_DARK}"/>'
    b += text(cx - 40, cy - 30, "Krone", 12, "end", fill="#3F5A2E", weight="bold")
    b += line(cx, cy - 10, cx, cy - 80, INK, 3, 'marker-end="url(#a)"')
    b += text(cx + 8, cy - 64, "Fällrichtung", 13)
    b += dim(cx, cy, cx + 155, cy)
    b += text(cx + 50, cy - 6, "2 × Baumlänge", 13, weight="bold")
    for sx in (-1, 1):
        x2, y2 = cx + sx * 62, cy + 62
        b += line(cx + sx * 8, cy + 8, x2, y2, INK, 3, 'marker-end="url(#a)"')
    b += text(cx, cy + 96, "Rückweichen", 14, "middle", weight="bold")
    b += text(cx, cy + 113, "schräg rückwärts,", 14, "middle")
    b += text(cx, cy + 130, "bis außerhalb der Krone", 14, "middle")
    b += f'<rect x="{cx - 9}" y="{cy + 30}" width="18" height="10" fill="{GREY}" stroke="{INK}"/>'
    b += text(cx, cy + 58, "Werkzeug", 12, "middle", fill=MUTED)
    b += text(8, 22, "Fallbereich: doppelte Baumlänge rundum.", 13, weight="bold")
    b += text(8, 380, "Nur wer fällt, steht darin. Warnruf:", 13)
    b += text(8, 397, "„Achtung, Baum fällt!“", 13, weight="bold")
    save("07-fallbereich-rueckweiche", 360, 408, b)


# 8 Fällheberschnitt (BaySF „Holz machen, aber sicher“, S. 24–25), side view, falls to the left.
def faellheberschnitt():
    left, right = 122, 232
    d = right - left
    sohle_y = 214
    depth = 0.27 * d
    sehne_x = left + depth
    dach_top = sohle_y - depth * math.tan(math.radians(50))
    leiste = d / 10
    cut1_y = sohle_y - 11
    # About 2/3 Ø, but never into the Bruchleiste: behind a deep Fallkerb 2/3 would reach it.
    cut1_end = max(right - 2 / 3 * d, sehne_x + leiste)
    b = ""
    b += line(0, 250, 360, 250, MUTED, 2)
    b += (f'<path d="M{left},40 L{right},40 L{right},250 L{left},250 L{left},{sohle_y} L{sehne_x},{sohle_y} '
          f'L{left},{dach_top} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>')
    b += f'<path d="M{left},40 q27.5,-9 55,0 t55,0" fill="none" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="M{left},{dach_top} L{sehne_x},{sohle_y} L{left},{sohle_y}" fill="none" stroke="{INK}" stroke-width="2.5"/>'
    # 2: the 2/3 Fällschnitt from the back
    b += line(cut1_end, cut1_y, right, cut1_y, RED, 3.5)
    # 4: the Fällheber in the 2/3 cut, its handle sticking out at the back
    b += f'<path d="M{right - 30},{cut1_y - 2} L{right + 6},{cut1_y - 2} L{right + 60},{cut1_y - 70}" fill="none" stroke="{GREY}" stroke-width="6" stroke-linecap="round"/>'
    # 3: the rest, from the back, slanting below the first cut, up to the Bruchleiste
    b += line(sehne_x + leiste, cut1_y + 2, right, cut1_y + 18, RED, 3.5, 'stroke-dasharray="7,4"')
    b += line(108, 80, 20, 80, INK, 3, 'marker-end="url(#a)"')
    b += text(20, 70, "Fällrichtung", 14, weight="bold")
    b += badge(left - 16, dach_top + 22, 1)
    b += badge((cut1_end + right) / 2, cut1_y - 18, 2)
    b += badge(196, cut1_y + 30, 3)
    b += text(right + 52, cut1_y - 76, "Fällheber", 14, "end", weight="bold")
    b += badge(right + 70, cut1_y - 70, 4)
    b += text(8, sohle_y + 2, "Bruchleiste", 14)
    b += text(8, sohle_y + 18, "bleibt stehen", 14)
    y = 278
    for n, t in enumerate([
        "Fallkerb, Fällrichtung prüfen",
        "Fällschnitt ca. 2/3 Ø, auslaufende Kette",
        "Fällheber einstecken, Rest schräg darunter",
        "Mit Fällheber umdrücken oder umkeilen",
    ], start=1):
        b += badge(18, y - 5, n)
        b += text(36, y, t, 14)
        y += 26
    b += text(8, y + 2, "Bäume bis ca. 20 cm BHD. Dann zügig zur Rückweiche.", 13, fill=MUTED)
    save("08-faellheberschnitt", 360, y + 14, b)


# 9 Baumhöhe mit dem Meterstab schätzen (Bayerische Waldbauernschule, AFZ 8/2020).
def baumhoehe():
    g = 250
    tx = 300
    top = 40
    ex, ey = 60, g - 62   # the eye
    b = ""
    b += line(0, g, 360, g, MUTED, 2)
    b += f'<rect x="{tx - 7}" y="{top + 40}" width="14" height="{g - top - 40}" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="M{tx},{top} L{tx + 34},{top + 90} L{tx - 34},{top + 90} Z" fill="#DCE8D2" stroke="#5B7A46" stroke-width="1.5"/>'
    # person
    b += f'<circle cx="{ex - 6}" cy="{ey - 4}" r="9" fill="{GREY}" stroke="{INK}"/>'
    b += line(ex - 6, ey + 5, ex - 6, g - 30, INK, 3)
    b += line(ex - 6, g - 30, ex - 14, g, INK, 3)
    b += line(ex - 6, g - 30, ex + 2, g, INK, 3)
    b += line(ex - 6, ey + 14, ex + 34, ey + 8, INK, 3)
    # stick held upright at arm's length
    b += line(ex + 34, ey + 8, ex + 34, ey - 32, RED, 4)
    # sight lines
    b += line(ex, ey, tx, top, INK, 1.2, 'stroke-dasharray="5,4"')
    b += line(ex, ey, tx, ey, INK, 1.2, 'stroke-dasharray="5,4"')
    b += dim(ex, g + 16, tx, g + 16)
    b += text((ex + tx) / 2, g + 34, "A Abstand zum Baum", 14, "middle", weight="bold")
    b += dim(16, ey, 16, g)
    b += text(22, ey + 36, "K", 15, weight="bold")
    b += text(ex + 42, ey - 30, "Meterstab,", 14)
    b += text(ex + 42, ey - 14, "so lang wie der Arm", 14)
    b += text(8, 22, "So weit zurückgehen, bis die Spitze", 14)
    b += text(8, 40, "des Meterstabs die Baumspitze deckt.", 14)
    b += text(8, g + 62, "Baumhöhe H ≈ A + K", 15, weight="bold")
    b += text(8, g + 80, "Fallbereich: 2 × H rundum.", 14)
    save("09-baumhoehe-meterstab", 360, g + 92, b)


# 10 Seilunterstützte Fällung mit negativer Bruchstufe (LWF Merkblatt 53).
def seilunterstuetzt():
    left, right = 122, 232
    d = right - left
    g = 300
    sohle_y = 222
    depth = 0.27 * d
    sehne_x = left + depth
    dach_top = sohle_y - depth * math.tan(math.radians(50))
    leiste = d / 10
    faell_y = sohle_y + 14
    band = 0.2 * d
    b = ""
    b += line(0, g, 360, g, MUTED, 2)
    b += (f'<path d="M{left},40 L{right},40 L{right},{g} L{left},{g} L{left},{sohle_y} L{sehne_x},{sohle_y} '
          f'L{left},{dach_top} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>')
    b += f'<path d="M{left},{dach_top} L{sehne_x},{sohle_y} L{left},{sohle_y}" fill="none" stroke="{INK}" stroke-width="2.5"/>'
    b += line(left, 56, 12, 126, INK, 3, 'marker-end="url(#a)"')
    b += f'<circle cx="{left}" cy="56" r="4" fill="{INK}"/>'
    b += text(14, 26, "Seil, hoch", 14, weight="bold")
    b += text(14, 42, "angeschlagen", 14, weight="bold")
    b += text(12, 150, "Winde zieht", 14)
    # Fällschnitt below the Sohle: negative Bruchstufe
    b += line(sehne_x + leiste, faell_y, right - band, faell_y, RED, 3.5)
    b += line(sehne_x, sohle_y, 252, sohle_y, INK, 1, 'stroke-dasharray="3,3"')
    b += line(240, sohle_y, 252, sohle_y, INK, 1.5)
    b += line(240, faell_y, 252, faell_y, INK, 1.5)
    b += line(246, sohle_y, 246, faell_y, INK, 1.5)
    b += text(256, sohle_y + 2, "negative", 14, weight="bold")
    b += text(256, sohle_y + 18, "Bruchstufe", 14, weight="bold")
    # Sicherheitsband at the back, cut lower down
    b += f'<rect x="{right - band}" y="{faell_y - 6}" width="{band}" height="12" fill="#BFC6D1" stroke="{INK}" stroke-width="1"/>'
    b += line(right - band, faell_y + 22, right, faell_y + 22, RED, 3.5, 'stroke-dasharray="6,3"')
    b += text(256, faell_y + 28, "Band versetzt", 14)
    b += text(256, faell_y + 44, "darunter trennen", 14)
    # Sicherungskeil in the kerf
    kx = sehne_x + leiste + 20
    b += f'<path d="M{kx + 30},{faell_y - 6} L{kx + 30},{faell_y + 6} L{kx},{faell_y} Z" fill="{GREY}" stroke="{INK}" stroke-width="1.5"/>'
    b += line(kx + 10, faell_y + 6, 90, 270, INK, 1.2)
    b += text(8, 286, "Sicherungskeil", 14)
    b += text(8, 330, "Fällschnitt unter der Fallkerbsohle. Die letzten", 14)
    b += text(8, 347, "Fasern reißt die Winde ab, wenn alle den", 14)
    b += text(8, 364, "Gefahrenbereich verlassen haben.", 14)
    b += text(8, 386, "Innenwinkel eines umgelenkten Seils: Gefahr", 14, fill=RED, weight="bold")
    b += text(8, 403, "auch über die doppelte Baumlänge hinaus.", 14, fill=RED, weight="bold")
    save("10-seilunterstuetzt-negative-bruchstufe", 360, 414, b)

KERF = "#F3C9C4"


def stump_base(cx, cy, r, sehne, leiste):
    b = f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="{segment(cx, cy, r, cy - r + 0.001, sehne)}" fill="#FFFFFF" stroke="{WOOD_DARK}" stroke-width="2" stroke-dasharray="6,5"/>'
    b += f'<path d="{segment(cx, cy, r, sehne, leiste)}" fill="{BAND}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += line(cx, 60, cx, 14, INK, 3, 'marker-end="url(#a)"')
    b += text(cx + 10, 30, "Fällrichtung", 14, weight="bold")
    b += text(cx, sehne - 14, "Fallkerb", 14, "middle", fill=MUTED)
    return b


def bar(x1, y1, x2, y2, dashed=False):
    extra = 'stroke-dasharray="2,8"' if dashed else ""
    return (f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{GREY}" stroke-width="12" stroke-linecap="round" opacity="0.85" {extra}/>')


def keil(x, y, label=True, n=None):
    b = f'<path d="M{x - 9},{y + 40} L{x + 9},{y + 40} L{x},{y} Z" fill="{GREY}" stroke="{INK}" stroke-width="1.5"/>'
    if n:
        b += badge(x + 22, y + 28, n)
    return b


def legend_block(b, y, items, notes):
    for n, t in enumerate(items, start=1):
        b += badge(18, y - 5, n)
        b += text(36, y, t, 14)
        y += 26
    for t, f in notes:
        b += text(8, y + 4, t, 14, fill=f)
        y += 19
    return b, y


# 11 Fächerschnitt mit Kontrollschnitt (FBZ Königsbronn / FAZ Mattenhof, Technik 2 und 3), from above.
def faecherschnitt():
    cx, cy, r = 180, 180, 100
    d = 2 * r
    sehne = cy - r + 0.22 * d
    leiste = sehne + d / 10
    b = stump_base(cx, cy, r, sehne, leiste)
    hw = math.sqrt(r * r - (leiste - cy) ** 2)
    # the fan: everything behind the Bruchleiste is cut, pivoting about a point at the side
    b += f'<path d="{segment(cx, cy, r, leiste, cy + r - 0.001)}" fill="{KERF}" stroke="{RED}" stroke-width="2.5"/>'
    px, py = cx + r - 4, leiste + 34      # Kralle of the fan, right side
    qx, qy = cx - r + 4, cy + 56          # Kralle of the Kontrollschnitt, left side
    for ang, ln in ((183, 150), (205, 150), (228, 130)):
        t = math.radians(ang)
        b += line(px, py, px + ln * math.cos(t), py - ln * math.sin(t), GREY, 4, 'stroke-linecap="round"')
    t1, t2 = math.radians(186), math.radians(224)
    b += (f'<path d="M{px + 112 * math.cos(t1)},{py - 112 * math.sin(t1)} A112,112 0 0 0 '
          f'{px + 112 * math.cos(t2)},{py - 112 * math.sin(t2)}" fill="none" stroke="{INK}" stroke-width="2" marker-end="url(#a)"/>')
    b += line(qx, qy, qx + 130, qy - 6, GREY, 4, 'stroke-linecap="round" stroke-dasharray="8,5"')
    b += f'<circle cx="{px}" cy="{py}" r="6" fill="{INK}"/>'
    b += f'<circle cx="{qx}" cy="{qy}" r="6" fill="{INK}"/>'
    b += badge(px + 24, py, 2)
    b += badge(qx - 24, qy, 3)
    b += keil(cx + 30, cy + r - 6, n=4)
    b += text(8, sehne - 10, "Bruchleiste", 14, weight="bold")
    b += line(70, sehne - 4, cx - 70, (sehne + leiste) / 2, INK, 1.2)
    b += text(cx + r + 4, py + 40, "Kralle", 13, fill=MUTED)
    b += badge(cx + 76, sehne - 22, 1)
    b, y = legend_block(b, cy + r + 66, [
        "Fallkerb, gern klein (1/5 Ø): Platz für den Keil",
        "Fächern um die Kralle an der einen Seite",
        "Kontrollschnitt von der anderen Seite",
        "Keil setzen, erst dann fertig schneiden",
    ], [("Einfacher Fächerschnitt: Ø kleiner als die Schiene,", MUTED),
        ("ohne Kontrollschnitt. Mit Kontrollschnitt: bis 2× Schiene.", MUTED)])
    save("11-faecherschnitt", 360, y + 8, b)


# 12 Herzstechschnitt (Technik 5): Ø zwei- bis dreifache Schienenlänge, from above.
def herzstechschnitt():
    cx, cy, r = 180, 182, 104
    d = 2 * r
    sehne = cy - r + d / 3
    leiste = sehne + d / 10
    b = stump_base(cx, cy, r, sehne, leiste)
    hw = math.sqrt(r * r - (leiste - cy) ** 2)
    # 2: the heart, plunged in the middle behind the Bruchleiste
    bk = cy + r - 2
    heart = f"M{cx - 34},{leiste} L{cx + 34},{leiste} L{cx + 22},{bk} L{cx - 22},{bk} Z"
    b += f'<path d="{heart}" fill="{KERF}" stroke="{RED}" stroke-width="2.5"/>'
    # 3, 4: the two sides, cut from the heart outwards and back
    left = (f"M{cx - 34},{leiste} L{cx - hw},{leiste} A{r},{r} 0 0 0 {cx - 22},{bk} "
            f"L{cx - 22},{bk} Z")
    right = (f"M{cx + 34},{leiste} L{cx + hw},{leiste} A{r},{r} 0 0 1 {cx + 22},{bk} "
             f"L{cx + 22},{bk} Z")
    b += f'<path d="{left}" fill="{KERF}" stroke="{RED}" stroke-width="2.5"/>'
    b += f'<path d="{right}" fill="{KERF}" stroke="{RED}" stroke-width="2.5" stroke-dasharray="7,4"/>'
    b += badge(cx, cy + 10, 2)
    b += badge(cx - 62, cy + 10, 3)
    b += badge(cx + 62, cy + 10, 5)
    b += keil(cx - 50, cy + r - 10, n=4)
    b += keil(cx + 50, cy + r - 10)
    b += badge(cx + 76, sehne - 20, 1)
    b += text(8, leiste - 2, "Bruchleiste", 14, weight="bold")
    b, y = legend_block(b, cy + r + 66, [
        "Fallkerb 1/3 Ø tief",
        "Herz: Stechschnitt in der Mitte",
        "Eine Seite nach hinten aufschneiden",
        "Keil setzen",
        "Zweiten Keil setzen, andere Seite schneiden",
    ], [("Für Ø bis 3× Schiene, und für Buche oder Esche,", MUTED),
        ("die beim Fällen aufreißen. Rückschlag beim Stechen!", MUTED)])
    save("12-herzstechschnitt", 360, y + 8, b)


# 13 Seithänger nach rechts (Technik 7), from above.
def seithaenger():
    cx, cy, r = 180, 182, 100
    d = 2 * r
    sehne = cy - r + 0.25 * d
    b = ""
    b += f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    b += f'<path d="{segment(cx, cy, r, cy - r + 0.001, sehne)}" fill="#FFFFFF" stroke="{WOOD_DARK}" stroke-width="2" stroke-dasharray="6,5"/>'
    b += line(cx, 60, cx, 14, INK, 3, 'marker-end="url(#a)"')
    b += text(cx + 10, 30, "Fällrichtung", 14, weight="bold")
    # the Bruchleiste: wider on the left (Zugseite), narrow on the right (Druckseite)
    hw = math.sqrt(r * r - (sehne - cy) ** 2)
    # at least 1/10 Ø (20) everywhere, and on the Zugseite at most twice that
    wl, wr = 36, 20
    ly = lambda x: sehne + wl + (wr - wl) * (x - (cx - hw)) / (2 * hw)
    b += (f'<path d="M{cx - hw},{sehne} L{cx + hw},{sehne} L{cx + hw},{ly(cx + hw)} L{cx - hw},{ly(cx - hw)} Z" '
          f'fill="{BAND}" stroke="{WOOD_DARK}" stroke-width="2"/>')
    # Fällschnitt: right half first, then the left
    b += f'<path d="M{cx},{ly(cx)} L{cx + hw},{ly(cx + hw)} A{r},{r} 0 0 1 {cx + 10},{cy + r - 1} L{cx},{cy + r} Z" fill="{KERF}" stroke="{RED}" stroke-width="2.5"/>'
    b += f'<path d="M{cx},{ly(cx)} L{cx - hw},{ly(cx - hw)} A{r},{r} 0 0 0 {cx - 10},{cy + r - 1} L{cx},{cy + r} Z" fill="{KERF}" stroke="{RED}" stroke-width="2.5" stroke-dasharray="7,4"/>'
    b += badge(cx + 50, cy + 6, 2)
    b += badge(cx - 50, cy + 6, 4)
    b += keil(cx + 30, cy + r - 6, n=3)
    b += keil(cx - 10, cy + r + 4)
    b += badge(cx + 76, sehne - 20, 1)
    # the lean
    b += line(cx + r + 14, cy - 20, cx + r + 56, cy - 20, INK, 3, 'marker-end="url(#a)"')
    b += text(cx + r + 14, cy - 34, "Hang", 14, weight="bold")
    b += text(cx + r + 6, cy + 24, "Druck-", 14, weight="bold")
    b += text(cx + r + 6, cy + 40, "seite", 14, weight="bold")
    b += text(8, cy + 24, "Zugseite", 14, weight="bold")
    b += text(8, sehne + 4, "Bruchleiste", 14, weight="bold")
    b += text(8, sehne + 20, "hier breiter", 14, weight="bold")
    b, y = legend_block(b, cy + r + 66, [
        "Fallkerb; Wurzelanläufe der Zugseite bleiben",
        "Fällschnitt zuerst auf der Druckseite",
        "Keil setzen",
        "Zweiten Keil, dann die Zugseite schneiden",
    ], [("Keine Splintschnitte. Fallkerb 45° bis 60°.", MUTED),
        ("Seithänger nach links: alles spiegelbildlich.", MUTED)])
    save("13-seithaenger", 360, y + 8, b)



def trunk(x=40, top=20, bottom=250, w=46):
    return f'<rect x="{x}" y="{top}" width="{w}" height="{bottom - top}" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'


# 14 Stufenschnitt (SVLFG B08 S. 32): a level branch that is not head-heavy.
def stufenschnitt():
    x0, x1, yt, yb = 86, 320, 92, 128   # branch from the trunk to the right
    b = trunk()
    b += f'<path d="M{x0},{yt} L{x1},{yt + 4} L{x1},{yb - 4} L{x0},{yb} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    c1, c2, ring = 230, 214, 104
    d = yb - yt
    b += line(c1, yb, c1, yb - d * 0.35, RED, 3.5)            # 1 from below
    b += line(c2, yt, c2, yb, RED, 3.5)                        # 2 from above, nearer the trunk
    b += line(ring, yt - 2, ring, yb + 2, RED, 3, 'stroke-dasharray="6,4"')  # 3 the stub
    b += badge(c1 + 2, yb + 22, 1)
    b += badge(c2 - 2, yt - 22, 2)
    b += badge(ring, yb + 22, 3)
    b += line(272, 140, 272, 196, INK, 3, 'marker-end="url(#a)"')
    b += text(282, 186, "fällt", 14)
    b += text(282, 202, "gerade", 14)
    b += text(110, 30, "Schnitt 2 auf gleicher Höhe oder", 14)
    b += text(110, 46, "näher am Stamm als Schnitt 1", 14)
    b, y = legend_block(b, 278, [
        "Von unten anschneiden",
        "Von oben trennen, gleich hoch oder innen",
        "Aststummel am Astring entfernen",
    ], [("Für waagerechte Äste, die nicht kopflastig sind.", MUTED)])
    b += text(8, y + 6, "Falsch: Schnitt 2 weiter außen und überschnitten.", 14, fill=RED, weight="bold")
    b += text(8, y + 23, "Der Ast kann die Säge mitreißen.", 14, fill=RED, weight="bold")
    save("14-stufenschnitt", 360, y + 34, b)


# 15 Kerbschnitt (SVLFG B08 S. 33): a head-heavy branch tips over in a guided way.
def kerbschnitt():
    b = trunk(bottom=225)
    # the branch rises at 35° from the trunk; local coordinates along it
    ang = -35
    ox, oy = 86, 170
    L, w = 260, 40
    g = f'<g transform="translate({ox},{oy}) rotate({ang})">'
    g += f'<path d="M0,{-w/2} L{L},{-w/2 + 6} L{L},{w/2 - 6} L0,{w/2} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    k = 120          # where the Kerb sits along the branch
    depth = 0.3 * w
    # Fallkerb on the lower side, open towards the tip
    g += f'<path d="M{k},{w/2} L{k},{w/2 - depth} L{k + 22},{w/2} Z" fill="#FFFFFF" stroke="{INK}" stroke-width="2.5"/>'
    # Trennschnitt from above, leaving a Bruchleiste
    g += line(k, -w/2, k, w/2 - depth - 5, RED, 3.5)
    g += line(16, -w/2 - 2, 16, w/2 + 2, RED, 3, 'stroke-dasharray="6,4"')
    g += "</g>"
    b += g
    import math as m
    def at(t, n):
        a = m.radians(ang)
        return ox + t * m.cos(a) - n * m.sin(a), oy + t * m.sin(a) + n * m.cos(a)
    x, y = at(k + 12, w / 2 + 22); b += badge(x, y, 1)
    x, y = at(k, -w / 2 - 22); b += badge(x, y, 2)
    x, y = at(16, w / 2 + 24); b += badge(x, y, 3)
    x, y = at(k - 4, -5); b += f'<rect x="{x - 4}" y="{y - 4}" width="8" height="8" fill="{BAND}" stroke="{INK}"/>'
    tx, ty = at(L - 10, 0)
    b += f'<path d="M{tx + 10},{ty - 10} A70,70 0 0 1 {tx + 18},{ty + 70}" fill="none" stroke="{INK}" stroke-width="2.5" marker-end="url(#a)"/>'
    b += text(244, 160, "kippt geführt", 14)
    b += text(244, 176, "ab", 14)
    b += text(8, 256, "Die Bruchleiste führt, bis der Kerb sich schließt.", 14)
    b, y = legend_block(b, 286, [
        "Fallkerb, zuerst das Dach",
        "Trennschnitt, Bruchleiste stehen lassen",
        "Aststummel am Astring entfernen",
    ], [("Für kopflastige Äste. Winkel nach dem Astwinkel,", MUTED),
        ("Tiefe nach dem Astgewicht. Seitlich kippen:", MUTED),
        ("Kerb und Bruchleiste höchstens 15° neigen.", MUTED)])
    save("15-kerbschnitt", 360, y + 8, b)


# 16 Gegenschnitt (SVLFG B08 S. 34): one person, both hands on the saw.
def gegenschnitt():
    b = trunk(bottom=225)
    ang = 30          # the branch hangs down at 30°
    ox, oy = 86, 70
    L, w = 250, 40
    g = f'<g transform="translate({ox},{oy}) rotate({ang})">'
    g += f'<path d="M0,{-w/2} L{L},{-w/2 + 6} L{L},{w/2 - 6} L0,{w/2} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    c1, c2 = 150, 130
    g += line(c1, w / 2, c1, -w / 2 + 12, RED, 3.5)     # 1 from the far side (below here)
    g += line(c2, -w / 2, c2, w / 2 - 12, RED, 3.5)     # 2 from the near side, overlapping
    g += f'<rect x="{c2}" y="{-w/2 + 12}" width="{c1 - c2}" height="{w - 24}" fill="{BAND}" opacity="0.8"/>'
    g += line(16, -w/2 - 2, 16, w/2 + 2, RED, 3, 'stroke-dasharray="6,4"')
    g += "</g>"
    b += g
    import math as m
    def at(t, n):
        a = m.radians(ang)
        return ox + t * m.cos(a) - n * m.sin(a), oy + t * m.sin(a) + n * m.cos(a)
    x, y = at(c1 + 6, w / 2 + 22); b += badge(x, y, 1)
    x, y = at(c2 - 6, -w / 2 - 22); b += badge(x, y, 2)
    x, y = at(16, w / 2 + 24); b += badge(x, y, 3)
    b += text(236, 40, "Sägenführer", 14, weight="bold")
    b += text(236, 56, "steht hier", 14, weight="bold")
    b += f'<text x="222" y="50" font-size="20" font-weight="700" fill="{INK}" text-anchor="middle">×</text>'
    x, y = at((c1 + c2) / 2, 0)
    b += line(x, y, 200, 240, INK, 1.2)
    b += text(8, 256, "Resthaltekraft: Tiefe und Abstand der Schnitte", 14)
    b, y = legend_block(b, 290, [
        "Auf der abgewandten Seite anschneiden",
        "Auf der eigenen Seite, überlappend",
        "Abbrechen, gezielt abwerfen, Astring",
    ], [("Beide Schnitte quer zur Hangrichtung des Astes.", MUTED),
        ("Niemand muss den Ast halten: eine Person reicht.", MUTED)])
    save("16-gegenschnitt", 360, y + 8, b)



# 17 Einfaches Rigging (Modul D): Umlenkpunkt über dem Stück, Ablassseil, Bremse am Stammfuß.
def rigging():
    g = 400                      # ground
    tx, tw = 60, 40              # trunk
    b = ""
    b += line(0, g, 360, g, MUTED, 2)
    b += f'<rect x="{tx}" y="20" width="{tw}" height="{g - 20}" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    # branch to be taken off, with the cut
    by = 170
    b += f'<path d="M{tx + tw},{by - 14} L250,{by - 6} L250,{by + 8} L{tx + tw},{by + 14} Z" fill="{WOOD}" stroke="{WOOD_DARK}" stroke-width="2"/>'
    cut = 150
    b += line(cut, by - 15, cut, by + 15, RED, 3.5, 'stroke-dasharray="6,4"')
    # 1 Umlenkpunkt above: Bandschlinge, Karabiner, Umlenkrolle
    uy = 70
    b += f'<rect x="{tx - 4}" y="{uy - 8}" width="{tw + 8}" height="12" rx="4" fill="{BAND}" stroke="{INK}" stroke-width="1.5"/>'
    b += line(tx + tw + 4, uy - 2, tx + tw + 20, uy + 6, INK, 3)
    b += f'<ellipse cx="{tx + tw + 24}" cy="{uy + 14}" rx="6" ry="11" fill="none" stroke="{INK}" stroke-width="3"/>'
    px, py, pr = tx + tw + 24, uy + 38, 13
    b += f'<circle cx="{px}" cy="{py}" r="{pr}" fill="#BFC6D1" stroke="{INK}" stroke-width="2.5"/>'
    b += f'<circle cx="{px}" cy="{py}" r="3" fill="{INK}"/>'
    # Ablassseil: from the piece up over the Rolle, down along the trunk to the brake
    rope = "#2F6FB0"
    ax = 205                     # where the rope holds the piece
    b += f'<path d="M{ax},{by - 46} L{px + pr},{py}" fill="none" stroke="{rope}" stroke-width="3"/>'
    b += f'<path d="M{px + pr},{py} A{pr},{pr} 0 0 0 {px - pr},{py}" fill="none" stroke="{rope}" stroke-width="3"/>'
    by2 = 330
    b += f'<path d="M{px - pr},{py} L{tx + tw + 6},{by2}" fill="none" stroke="{rope}" stroke-width="3"/>'
    # Bandschlinge round the piece, its two ends joined in a Karabiner, the rope tied into it
    b += f'<rect x="{ax - 7}" y="{by - 16}" width="14" height="30" rx="4" fill="{BAND}" stroke="{INK}" stroke-width="1.5"/>'
    b += f'<path d="M{ax - 5},{by - 15} L{ax},{by - 30} L{ax + 5},{by - 15}" fill="none" stroke="{BAND}" stroke-width="5" stroke-linejoin="round"/>'
    b += f'<path d="M{ax - 5},{by - 15} L{ax},{by - 30} L{ax + 5},{by - 15}" fill="none" stroke="{INK}" stroke-width="1" stroke-linejoin="round"/>'
    b += f'<ellipse cx="{ax}" cy="{by - 38}" rx="5" ry="9" fill="#FFFFFF" stroke="{INK}" stroke-width="2.5"/>'
    b += text(ax + 14, by + 34, "Bandschlinge", 13)
    b += text(ax + 14, by + 49, "am Stück", 13)
    # 3 brake at the foot of the trunk: Bandschlinge + HMS-Karabiner with Halbmastwurf
    b += f'<rect x="{tx - 4}" y="{by2 - 6}" width="{tw + 8}" height="12" rx="4" fill="{BAND}" stroke="{INK}" stroke-width="1.5"/>'
    b += f'<ellipse cx="{tx + tw + 12}" cy="{by2 + 10}" rx="7" ry="12" fill="none" stroke="{INK}" stroke-width="3"/>'
    b += f'<path d="M{tx + tw + 8},{by2 + 4} q8,6 0,12 q-8,6 4,10" fill="none" stroke="{rope}" stroke-width="3"/>'
    # brake hand line to the Bremser, outside the Fallbereich
    hx = 300
    b += f'<path d="M{tx + tw + 14},{by2 + 22} Q{190},{by2 + 56} {hx - 6},{by2 + 34}" fill="none" stroke="{rope}" stroke-width="3"/>'
    b += f'<circle cx="{hx + 4}" cy="{by2 + 6}" r="8" fill="{GREY}" stroke="{INK}"/>'
    b += line(hx + 4, by2 + 14, hx + 4, g - 26, INK, 3)
    b += line(hx + 4, g - 26, hx - 4, g, INK, 3)
    b += line(hx + 4, g - 26, hx + 12, g, INK, 3)
    b += line(hx + 4, by2 + 24, hx - 6, by2 + 34, INK, 3)
    b += text(352, by2 - 48, "Bremser", 14, "end", weight="bold")
    b += text(352, by2 - 32, "außerhalb des", 14, "end")
    b += text(352, by2 - 16, "Fallbereichs", 14, "end")
    # Korb next to the branch
    b += f'<rect x="126" y="{by + 34}" width="70" height="34" rx="3" fill="none" stroke="{INK}" stroke-width="2.5"/>'
    b += line(161, by + 68, 236, g, MUTED, 4)
    b += text(132, by + 56, "Korb", 14, weight="bold")
    # badges and labels
    b += badge(px + 32, py - 20, 1)
    b += text(px + 46, py - 32, "Bandschlinge,", 13)
    b += text(px + 46, py - 17, "Karabiner, Rolle", 13)
    b += badge(ax + 24, by - 40, 2)
    b += badge(cut - 22, by - 30, 4)
    b += badge(tx - 18, by2 + 10, 3)
    b, y = legend_block(b, g + 34, [
        "Umlenkpunkt über dem Stück",
        "Ablassseil am Stück anschlagen, straff",
        "Bremse am Stammfuß",
        "Schnitt auf Kommando, dann ablassen",
    ], [("1  Bandschlinge um den Stamm, Karabiner, Umlenkrolle", MUTED),
        ("2  Bandschlinge und Karabiner, oder das Seil selbst", MUTED),
        ("3  Bandschlinge und HMS-Karabiner mit Halbmastwurf,", MUTED),
        ("    oder das Seil mehrfach um den Stamm: Poller", MUTED),
        ("Karabiner verschlossen. Seil nie um Hand oder Körper.", RED)])
    save("17-rigging", 360, y + 8, b)


# ---------------------------------------------------------------- to XAML
def _num(s):
    return [float(v) for v in re.findall(r"-?\d*\.?\d+(?:e-?\d+)?", s)]


def _ends(d):
    """Start and end of a marked path, each with the direction the path runs there."""
    m = re.fullmatch(r"M\s*(\S+?),(\S+?)\s+L\s*(\S+?),(\S+)", d.strip())
    if m:
        x1, y1, x2, y2 = map(float, m.groups())
        u = (x2 - x1, y2 - y1)
        return (x1, y1, u), (x2, y2, u)
    m = re.fullmatch(r"M\s*(\S+?),(\S+?)\s+A\s*(.+)", d.strip())
    x1, y1 = float(m.group(1)), float(m.group(2))
    r, _, _, large, sweep, x2, y2 = _num(m.group(3))
    # The centre of a circular arc, as the SVG spec finds it for an unrotated arc.
    hx, hy = (x1 - x2) / 2, (y1 - y2) / 2
    k = math.sqrt(max(r * r - hx * hx - hy * hy, 0.0) / (hx * hx + hy * hy))
    k = -k if int(large) == int(sweep) else k
    cx, cy = k * hy + (x1 + x2) / 2, -k * hx + (y1 + y2) / 2
    s = 1 if int(sweep) else -1

    def tangent(x, y):
        return (-(y - cy) * s, (x - cx) * s)

    return (x1, y1, tangent(x1, y1)), (x2, y2, tangent(x2, y2))


def _head(x, y, u, colour, width):
    """An arrowhead at (x, y) pointing along u, shaped like the SVG marker it replaces."""
    n = math.hypot(*u) or 1
    ux, uy = u[0] / n, u[1] / n
    tip = (x + ux * 0.7 * width, y + uy * 0.7 * width)
    base = (x - ux * 6.3 * width, y - uy * 6.3 * width)
    px, py = -uy * 3.5 * width, ux * 3.5 * width
    pts = [tip, (base[0] + px, base[1] + py), (base[0] - px, base[1] - py)]
    return ET.Element("polygon", {"points": " ".join(f"{a:.2f},{b:.2f}" for a, b in pts), "fill": colour})


def _prepare(parent):
    """Replace markers with drawn heads and fill-opacity with an alpha colour, in place, and
    separate dashes by spaces, as the converter reads them."""
    for i, el in reversed(list(enumerate(parent))):
        _prepare(el)
        if "stroke-dasharray" in el.attrib:
            el.set("stroke-dasharray", el.get("stroke-dasharray").replace(",", " "))
        if "fill-opacity" in el.attrib:
            a = round(float(el.attrib.pop("fill-opacity")) * 255)
            el.set("fill", f"#{a:02X}{el.get('fill').lstrip('#').upper()}")
        heads = []
        start, end = el.attrib.pop("marker-start", None), el.attrib.pop("marker-end", None)
        if start or end:
            (x1, y1, u1), (x2, y2, u2) = _ends(el.get("d"))
            w = float(el.get("stroke-width", 1))
            if start:
                heads.append(_head(x1, y1, (-u1[0], -u1[1]), MARKERS[start[5:-1]], w))
            if end:
                heads.append(_head(x2, y2, u2, MARKERS[end[5:-1]], w))
        for j, h in enumerate(heads):
            parent.insert(i + 1 + j, h)


def svg_text(view, body, title):
    x, y, w, h = view
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x} {y} {w} {h}" width="{w}" height="{h}" '
            f'font-family="Barlow">\n<title>{title}</title>\n<defs>'
            + "".join(f'<marker id="{k}" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" '
                      f'orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="{c}"/></marker>'
                      for k, c in MARKERS.items())
            + f'</defs>\n<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#ffffff"/>\n{body}\n</svg>\n')


def xaml(key, view, body, title):
    x, y, w, h = view
    root = ET.fromstring(svg_text(view, body, title))
    _prepare(root)
    out = []
    for child in root:
        if child.tag.split("}")[-1] in ("defs", "title"):
            continue
        # A centred or right-aligned label gets a box about as wide as its text, not the
        # converter's 600 px, so the box lies over the label: a finger on the label finds it.
        if child.tag.split("}")[-1] == "text":
            conv.BOX = math.ceil(len(child.text or "") * float(child.get("font-size")) * 0.65) + 8
        conv.shape(child, (1, 0, 0, 1, -x, -y), 1.0, out, "        ")
    return "\n".join([
        f"  <!-- {title} -->",
        f'  <ControlTemplate x:Key="{key}">',
        '    <Viewbox Stretch="Uniform">',
        f'      <Canvas Width="{conv.fmt(w)}" Height="{conv.fmt(h)}" ClipToBounds="True">',
        *out,
        "      </Canvas>",
        "    </Viewbox>",
        "  </ControlTemplate>",
    ])


def main():
    out = sys.argv[1]
    svg_dir = sys.argv[2] if len(sys.argv) > 2 else None
    for draw in (regelfaelltechnik, stuetzband, halteband, schraegschnitt, spannung, wurzelteller,
                 fallbereich, faellheberschnitt, baumhoehe, seilunterstuetzt, faecherschnitt,
                 herzstechschnitt, seithaenger, stufenschnitt, kerbschnitt, gegenschnitt, rigging):
        draw()
    if svg_dir:
        os.makedirs(svg_dir, exist_ok=True)
        for key, view, body, title in PICTURES:
            with open(os.path.join(svg_dir, key + ".svg"), "w", encoding="utf-8") as f:
                f.write(svg_text(view, body, title))
    head = ("<!-- Generated by scripts/motorsaege-zeichnungen.py: the Motorsäge helper's pictures (#122),\n"
            "     drawn for this app from the values it states. Nothing is traced or copied from a\n"
            "     source. Regenerate rather than edit by hand. The pictures keep their own colours and\n"
            "     light ground in both themes. -->\n"
            '<ResourceDictionary xmlns="https://github.com/avaloniaui"\n'
            '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">\n')
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(head + "\n\n".join(xaml(*p) for p in PICTURES) + "\n</ResourceDictionary>\n")
    print(f"{len(PICTURES)} pictures", file=sys.stderr)


if __name__ == "__main__":
    main()
