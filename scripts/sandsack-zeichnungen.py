"""Draw the Sandsack helper's Deichverteidigung pictures (#83) and write them as XAML.

Usage: sandsack-zeichnungen.py src/Helpers/Sandsack/FwAssist.Helpers.Sandsack.Ui/Drawings/Deichzeichnungen.axaml [<svg-dir>]

Every shape is constructed here in code from the facts of the Taschenkarte Deichverteidigung
(THW OV Emden, Stand 12/2007). Nothing is copied or traced from the card's drawings or photos:
the card's drawings are (c) Thomas Tjaden, and the photos are replaced by drawn views.

Each picture is first written as a small SVG (into <svg-dir>, if given, to look at it in a
browser), then that SVG is turned into an Avalonia ControlTemplate: shapes become Paths, labels
become TextBlocks, so the XAML needs no SVG library at run time and the labels stay text. Only
the SVG subset this script writes is understood. A tool for whoever changes a picture, not a
build step; it needs nothing beyond the standard library.

The labels are larger than they would be on paper: a picture is shown as wide as the phone,
about 380 dp, so a label of size s in a picture W wide reads at s * 380 / W.
"""
import math
import os
import re
import sys
import xml.etree.ElementTree as ET
from xml.sax.saxutils import quoteattr

FONT = "sans-serif"
BAG, BAG_S = "#F2B33D", "#7A5216"          # Sandsack
BAG2 = "#E39B2B"
JUTE, JUTE_S = "#E8E2D0", "#8E8672"        # helle Säcke, in den Ansichten von oben
WATER, WATER_D = "#8EC5E8", "#2F7FB8"
EARTH = "#9A7744"
DIKE = "#D7C36E"
GRASS, GRASS_D = "#78A85A", "#557F3D"
FLEECE = "#4B4E57"
INK = "#1F2329"
RED = "#D23B2E"

PICTURES = []


def t(x, y, s, size=14, anchor="start", weight="normal", fill=INK):
    out = []
    for i, ln in enumerate(s.split("\n")):
        out.append(f'<text x="{x:.1f}" y="{y + i * size * 1.2:.1f}" font-size="{size}" text-anchor="{anchor}" '
                   f'font-weight="{weight}" fill="{fill}">{ln}</text>')
    return "\n".join(out)


def head(xa, ya, xb, yb, fill, size):
    """Arrow head at (xb, yb), pointing from a to b."""
    L = math.hypot(xb - xa, yb - ya) or 1
    ux, uy = (xb - xa) / L, (yb - ya) / L
    bx, by = xb - ux * size, yb - uy * size
    px, py = -uy * size * 0.45, ux * size * 0.45
    return f'<polygon points="{xb:.1f},{yb:.1f} {bx + px:.1f},{by + py:.1f} {bx - px:.1f},{by - py:.1f}" fill="{fill}"/>'


def line(x1, y1, x2, y2, stroke=INK, w=1.2, arrow="", dash=""):
    d = f' stroke-dasharray="{dash}"' if dash else ""
    out = f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{stroke}" stroke-width="{w}"{d}/>'
    size = 6 + w * 2.5
    if arrow in ("end", "both"):
        out += head(x1, y1, x2, y2, stroke, size)
    if arrow in ("start", "both"):
        out += head(x2, y2, x1, y1, stroke, size)
    return out


def poly(pts, fill, stroke="none", w=1):
    p = " ".join(f"{x:.1f},{y:.1f}" for x, y in pts)
    return f'<polygon points="{p}" fill="{fill}" stroke="{stroke}" stroke-width="{w}" stroke-linejoin="round"/>'


def bag(x, y, w, h, fill=BAG, stroke=BAG_S, sw=1.2):
    r = min(w, h) * (0.3 if abs(w - h) < 2 else 0.42)
    return (f'<rect x="{x + 0.6:.1f}" y="{y + 0.6:.1f}" width="{max(w - 1.2, 1):.1f}" height="{max(h - 1.2, 1):.1f}" '
            f'rx="{r:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')


def row(x1, x2, y, h, bw, stagger, fill=BAG, stroke=BAG_S):
    """One layer of sacks between x1 and x2, its top at y."""
    L = x2 - x1
    if L < 2:
        return []
    n = max(1, round(L / bw))
    w = L / n
    pieces = [w / 2] + [w] * (n - 1) + [w / 2] if (stagger and n >= 2) else [w] * n
    out, x = [], x1
    for p in pieces:
        out.append(bag(x, y, p, h, fill, stroke))
        x += p
    return out


def badge(x, y, n, r=13, fill=INK):
    return (f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}" stroke="#fff" stroke-width="2"/>'
            + t(x, y + r * 0.42, str(n), size=round(r * 1.2), anchor="middle", weight="bold", fill="#fff"))


def save(key, view, body, title):
    """view is (x, y, width, height): the part of the picture that is shown."""
    PICTURES.append((key, view, body, title))


# ---------------------------------------------------------------- Sandsack
def sandsack():
    b = []
    b.append('<path d="M95,150 C70,175 62,230 70,262 C76,284 110,292 150,292 C190,292 224,284 230,262 '
             'C238,230 230,175 205,150 Z" fill="#E7B54A" stroke="#7A5216" stroke-width="2.5"/>')
    b.append('<path d="M95,150 C108,132 128,112 136,96 L164,96 C172,112 192,132 205,150 Z" '
             'fill="#F3D88C" stroke="#7A5216" stroke-width="2.5"/>')
    b.append('<rect x="131" y="88" width="38" height="10" rx="4" fill="#5B3B12"/>')
    b.append('<path d="M136,90 C120,70 112,52 120,40 C130,52 140,48 150,36 C160,48 170,52 180,40 '
             'C188,52 180,70 164,90 Z" fill="#F3D88C" stroke="#7A5216" stroke-width="2.5"/>')
    b.append(line(80, 158, 220, 158, stroke="#5B3B12", w=2, dash="7 5"))
    b.append(t(150, 215, "max. 2/3", 18, "middle", "bold", "#4A3210"))
    b.append(t(150, 237, "gefüllt", 18, "middle", "bold", "#4A3210"))
    b.append(t(150, 264, "≤ 20 kg", 17, "middle", fill="#4A3210"))
    b.append(line(205, 50, 245, 40))
    b.append(t(249, 46, "Blume", 18, weight="bold"))
    b.append(line(224, 158, 245, 158))
    b.append(t(249, 156, "Füllgrenze", 15))
    b.append(t(249, 174, "(2/3)", 15))
    save("SandsackFuellgrad", (0, 20, 345, 285), b, "Sandsack: oben die Blume, die Füllgrenze bei zwei Dritteln")


# ----------------------------------------------------------- Sandsackdamm
def damm(key, title, elevated):
    b = []
    cx, base_y, bh, layers = 300, 250, 14, 10
    bw = 28
    full = layers * bw  # Basisbreite = 2 * Höhe
    b.append(f'<rect x="120" y="{base_y}" width="360" height="6" fill="{GRASS_D}"/>')
    for i in range(layers):
        y = base_y - (i + 1) * bh
        if not elevated:
            n = layers - i
            x0 = cx - n * bw / 2
            b += row(x0, x0 + n * bw, y, bh, bw, False)
        else:
            width = full - 2 * i * bh
            x0 = cx - width / 2
            if i % 2 == 0:   # quer verlegt: the end of each sack faces the viewer
                b += row(x0, x0 + width, y, bh, bh, False, fill=BAG2)
            else:            # längs verlegt, ends closed with a sack laid quer
                b.append(bag(x0, y, bh, bh, BAG2))
                b += row(x0 + bh, x0 + width - bh, y, bh, bw, False)
                b.append(bag(x0 + width - bh, y, bh, bh, BAG2))
    top = base_y - layers * bh
    xl = cx - full / 2 - 30
    b.append(line(xl, base_y, xl, top, arrow="both", w=1.6))
    b.append(t(xl - 10, (base_y + top) / 2 - 6, "10 Lagen", 20, "end", "bold"))
    b.append(t(xl - 10, (base_y + top) / 2 + 18, "h ≈ 1,0 m", 20, "end"))
    yb = base_y + 30
    b.append(line(cx - full / 2, yb, cx + full / 2, yb, arrow="both", w=1.6))
    b.append(t(cx, yb + 28, "b ≥ 2 · h", 21, "middle", "bold"))
    if elevated:
        b.append(bag(452, 120, bh, bh, BAG2))
        b.append(t(472, 133, "quer", 18))
        b.append(bag(452, 150, bw, bh))
        b.append(t(486, 163, "längs", 18))
    save(key, (20, 95, 525, 225), b, title)


# ------------------------------------------------- Quellkade im Schnitt
def quellkade_schnitt():
    W = 760
    g = 210
    b = []
    b.append(poly([(0, g), (W, g), (W, 320), (0, 320)], EARTH))
    b.append(poly([(0, 110), (229, 110), (130, g), (0, g)], WATER))
    bh, bw = 11, 26
    b += row(420, 540, g - bh, bh, bw, False)
    b.append(poly([(352, 132), (540, 132), (540, g - bh), (430, g - bh)], WATER))
    for i in range(8):                       # the ring of the Quellkade, 8 Lagen as on the card
        y = g - (i + 1) * bh
        b += row(540, 660 - i * 12, y, bh, bw, i % 2 == 1)
    b.append(poly([(492, 120), (508, 120), (500, 131)], INK))
    dike = [(130, g), (262, 86), (312, 86), (440, g)]
    b.append(poly(dike, DIKE, "#5E8F3A", 7))
    b.append(f'<path d="M338,112 L448,{g - 2} L548,{g - 2}" fill="none" stroke="#9A9A9A" stroke-width="5" stroke-linecap="round"/>')
    b.append(f'<path d="M205,122 C260,140 300,150 350,160 C380,166 398,176 418,{g - 18}" fill="none" '
             f'stroke="{WATER_D}" stroke-width="5" stroke-linecap="round"/>')
    b.append(f'<circle cx="420" cy="{g - 17}" r="15" fill="none" stroke="{RED}" stroke-width="4"/>')
    b.append(poly([(660, g), (720, g), (708, g + 22), (672, g + 22)], "#7E6236"))
    b.append(f'<circle cx="690" cy="{g + 12}" r="9" fill="#cfe6f5" stroke="{INK}" stroke-width="2"/>')
    b.append(t(12, 96, "Wasserseite", 23, weight="bold"))
    b.append(line(470, 176, 470, 244)); b.append(t(470, 268, "punktueller Wasseraustritt", 23, "middle", "bold", "#fff"))
    b.append(line(395, 158, 330, 72)); b.append(t(300, 34, "Geotextil /", 23, "middle", "bold"))
    b.append(t(300, 60, "wasserdurchlässiger Stoff", 23, "middle"))
    b.append(line(600, 150, 620, 104)); b.append(t(752, 72, "Quellkade", 23, "end", "bold"))
    b.append(t(752, 98, "mind. 8 Lagen", 23, "end"))
    b.append(line(690, 222, 700, 262)); b.append(t(752, 300, "Dränage", 23, "end", "bold", "#fff"))
    save("QuellkadeSchnitt", (0, 10, W, 310), b, "Schnitt: Wasser sickert durch den Deich und tritt auf der Landseite an einer Stelle aus. Dort steht die Quellkade.")


# --------------------------------------------- Quellkade, wie sie wirkt
def quellkade_funktion():
    W = 760
    g = 190
    b = []
    b.append(poly([(0, g), (W, g), (W, 290), (0, 290)], EARTH))
    bh, bw, layers = 12, 30, 9
    top = g - layers * bh
    b.append(poly([(330, g), (430, g), (430, top + 6), (330, top + 6)], WATER))
    for i in range(layers):
        y = g - (i + 1) * bh
        b += row(150 + i * 17, 330, y, bh, bw, i % 2 == 1)
        b += row(430, 610 - i * 17, y, bh, bw, i % 2 == 1)
    b.append(poly([(372, top - 6), (388, top - 6), (380, top + 5)], INK))
    for x in (345, 365, 395, 415):
        b.append(line(x, top + 16, x, g - 4, stroke=RED, w=3, arrow="end"))
    b.append(f'<path d="M20,262 C140,266 260,262 330,248 C365,240 380,222 380,{g + 2}" fill="none" '
             f'stroke="{WATER_D}" stroke-width="7" stroke-linecap="round"/>')
    b.append(f'<path d="M380,{g + 4} l-6,10 l12,0 z" fill="{WATER_D}"/>')
    b.append(t(400, top - 14, "Wasser in der Kade", 23, weight="bold"))
    b.append(line(425, 150, 640, 132, stroke=RED)); b.append(t(752, 126, "Gegendruck", 23, "end", "bold", RED))
    b.append(t(752, 152, "der Wassersäule", 23, "end", "bold", RED))
    b.append(line(250, 110, 210, 66)); b.append(t(12, 40, "Ring aus Sandsäcken", 23, weight="bold"))
    b.append(t(12, 284, "Sickerwasser unter dem Deich", 23, weight="bold", fill="#fff"))
    b.append(t(395, 232, "Quelle", 23, weight="bold", fill="#fff"))
    save("QuellkadeFunktion", (0, 10, W, 285), b, "Die Quellkade wirkt wie kommunizierende Röhren: Das Wasser in der Kade drückt gegen die Quelle.")


# ------------------------------------------------- Begriffe am Deich
# Shown wider than the page and scrolled sideways; the terms are also listed as text under it.
def begriffe():
    W, H = 960, 380
    g = 270
    b = []
    b.append(f'<rect width="{W}" height="{g}" fill="#EEF6FA"/>')
    bhw, mw = 170, 238
    terrain = [(0, H), (0, 300), (60, 312), (140, 300), (190, g), (330, g), (430, 225), (460, 225),
               (575, 140), (625, 140), (715, 210), (770, 210), (820, g), (865, g), (875, 280), (895, 280),
               (905, g), (W, g), (W, H)]
    xs = 460 + (225 - bhw) / (225 - 140) * (575 - 460)
    b.append(poly([(0, bhw), (xs, bhw), (460, 225), (430, 225), (330, g), (190, g), (140, 300), (60, 312), (0, 300)],
                  "#BFDDF0"))
    b.append(poly([(0, mw), (165, mw), (140, 300), (60, 312), (0, 300)], "#79B3DC"))
    b.append(poly(terrain, EARTH))
    dike = [(330, g), (430, 225), (460, 225), (575, 140), (625, 140), (715, 210), (770, 210), (820, g)]
    b.append(poly(dike, "#E3D54E", "#5E8F3A", 6))
    b.append('<rect x="725" y="203" width="38" height="7" fill="#6A6A6A"/>')
    b.append(poly([(873, 271), (897, 271), (893, 279), (877, 279)], WATER_D))
    for y, lbl in ((bhw, "Bemessungshochwasserstand (BHW)"), (mw, "Mittelwasserstand (MW)")):
        b.append(line(0, y, 165 if y == mw else xs, y, stroke=WATER_D, w=1.5))
        b.append(poly([(22, y - 12), (38, y - 12), (30, y - 1)], WATER_D))
        b.append(t(46, y - 4, lbl, 15))
    for x in (175, 330, 820):
        b.append(line(x, 290, x, 360, stroke="#3A2A12", w=1))
    for x, s in ((85, "Flussbett"), (252, "Deichvorland"), (575, "Deich"), (890, "Deichhinterland")):
        b.append(t(x, 340, s, 18, "middle", fill="#fff", weight="bold"))
    b.append(line(560, bhw - 2, 560, 142, arrow="both", w=1.3))
    b.append(line(520, 128, 556, 156)); b.append(t(512, 124, "Freibord", 15, "end"))
    b.append(line(588, 143, 588, g - 2, arrow="both", w=1.5))
    b.append(t(580, 215, "Deich-\nhöhe", 15, "end"))
    labels = [
        ((612, 140), (640, 70), "Deichkrone"),
        ((505, 190), (430, 92), "wasserseitige\nBöschung"),
        ((670, 175), (730, 95), "landseitige\nBöschung"),
        ((445, 225), (395, 195), "Berme"),
        ((330, g), (290, 215), "wasserseitiger\nDeichfuß"),
        ((820, g), (840, 165), "landseitiger\nDeichfuß"),
        ((744, 210), (744, 300), "Deichverteidigungsweg"),
        ((885, 276), (908, 220), "Deich-\nentwässerungs-\ngraben"),
        ((175, g + 6), (215, 225), "Ufer"),
    ]
    for (px, py), (lx, ly), s in labels:
        b.append(f'<circle cx="{px}" cy="{py}" r="2.8" fill="{INK}"/>')
        b.append(line(px, py, lx, ly - 15 if ly >= 290 else ly + 8, w=1))
        nlines = s.count("\n")
        b.append(t(lx, ly - nlines * 18, s, 15, "middle", fill="#fff" if ly >= 290 else INK))
    b.append(t(30, 40, "Wasserseite", 20, weight="bold", fill="#1E5E8C"))
    b.append(t(930, 40, "Landseite (Binnenseite)", 20, "end", "bold", fill="#3E6B26"))
    save("BegriffeAmDeich", (0, 0, W, H), b, "Begriffe am Deich, im Querschnitt von der Wasserseite zur Landseite")


# ------------------------------------------------- Idealaufbau
def idealaufbau():
    g = 190
    b = []
    b.append(poly([(20, g), (700, g), (700, 250), (20, 250)], "#8C7A3C"))
    core = [(110, g), (300, 66), (360, 66), (600, g)]
    b.append(poly(core, "#4E9A57", INK, 1.5))
    seal = [(100, 214), (60, g), (275, 66), (300, 66), (110, g), (118, 214)]
    b.append(poly(seal, "#3D4FA0", INK, 1.5))
    yl = lambda x: 66 + (x - 360) * (g - 66) / (600 - 360)
    filt = [(470, yl(470)), (528, yl(470)), (670, g), (600, g)]
    b.append(poly(filt, "#F2C230", INK, 1.5))
    b.append(badge(118, 150, 1, r=20, fill="#1B2338"))
    b.append(badge(330, 125, 2, r=20, fill="#1B2338"))
    b.append(badge(578, 160, 3, r=20, fill="#1B2338"))
    b.append(badge(360, 222, 4, r=20, fill="#1B2338"))
    b.append(t(24, 40, "Wasserseite", 24, weight="bold", fill="#1E5E8C"))
    b.append(t(700, 40, "Landseite", 24, "end", "bold", fill="#3E6B26"))
    save("Idealaufbau", (10, 10, 700, 250), b, "Idealaufbau eines Deiches: 1 Dichtkörper, 2 Stützkörper, 3 Filterkörper, 4 Anschluss an den dichten Untergrund")


# ======================================== drawn views in place of the card's photos
def topbag(x, y, w, h, ang=0, fill=JUTE, stroke=JUTE_S):
    """A sack seen from above, tied at the right."""
    cx, cy = x + w / 2, y + h / 2
    return (f'<g transform="rotate({ang:.1f} {cx:.1f} {cy:.1f})">'
            f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{h * 0.35:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="1.4"/>'
            f'<path d="M{x + w * 0.82:.1f},{y + h * 0.18:.1f} Q{x + w * 0.9:.1f},{cy:.1f} {x + w * 0.82:.1f},{y + h * 0.82:.1f}" '
            f'fill="none" stroke="{stroke}" stroke-width="1.2"/></g>')


def grass_bg(W, H, dike_h=90):
    return [f'<rect width="{W}" height="{H}" fill="{GRASS}"/>',
            f'<rect width="{W}" height="{dike_h}" fill="{GRASS_D}"/>',
            line(0, dike_h, W, dike_h, stroke="#3F6A2B", w=3),
            t(W / 2, 54, "Deich", 24, "middle", "bold", "#fff")]


def basis(step):
    W, H = 640, 470
    b = grass_bg(W, H)
    src = (320, 160)
    b.append(f'<ellipse cx="{src[0]}" cy="{src[1]}" rx="34" ry="20" fill="{WATER}" stroke="{WATER_D}" stroke-width="2"/>')
    b.append(topbag(src[0] - 32, src[1] - 15, 64, 30, -12))
    bw, bh = 74, 36
    x0, y0 = 320 - 2 * bw, 240
    for r in range(5):           # 4 sacks parallel to the Schadstelle, the base 5 sacks long
        for c in range(4):
            b.append(topbag(x0 + c * bw, y0 + r * (bh - 2), bw - 3, bh - 3))
    if step == 2:                # joined left and right to the Deich, rounded
        for side in (-1, 1):
            P0 = (320 + side * 155, 262); P1 = (320 + side * 230, 175); P2 = (320 + side * 175, 98)
            for k in range(5):
                u = k / 4
                x = (1 - u) ** 2 * P0[0] + 2 * (1 - u) * u * P1[0] + u * u * P2[0]
                y = (1 - u) ** 2 * P0[1] + 2 * (1 - u) * u * P1[1] + u * u * P2[1]
                dx = 2 * (1 - u) * (P1[0] - P0[0]) + 2 * u * (P2[0] - P1[0])
                dy = 2 * (1 - u) * (P1[1] - P0[1]) + 2 * u * (P2[1] - P1[1])
                ang = math.degrees(math.atan2(dy, dx))
                b.append(f'<g transform="translate({x:.1f} {y:.1f}) rotate({ang:.1f})">' + topbag(-24, -18, 48, 36) + '</g>')
    b.append(line(250, src[1] + 4, 250, y0 - 2, arrow="both", w=2, stroke="#fff"))
    b.append(t(240, (src[1] + y0) / 2 + 8, "≈ 1 m", 24, "end", "bold", "#fff"))
    b.append(line(src[0] + 30, src[1] + 14, 368, 196, stroke="#fff", w=1.5))
    b.append(t(372, 212, "Quelle", 24, weight="bold", fill="#fff"))
    if step == 1:
        b.append(t(320, 452, "4 Säcke breit, 4–5 Säcke lang", 24, "middle", "bold", "#fff"))
        save("QuellkadeBasis", (0, 0, W, H), b, "Quellkade, von oben: die Quelle mit einem Sack markiert, etwa 1 m davor die Basis, 4 Säcke breit und 4 bis 5 Säcke lang")
    else:
        save("QuellkadeAnschluss", (0, 0, W, H), b, "Quellkade, von oben: die Basis links und rechts rund an den Deich angeschlossen")


def ring_bags(cx, cy, rx, ry, n, bw, bh, part):
    out = []
    for i in range(n):
        a = 2 * math.pi * i / n
        s = math.sin(a)
        if (part == "back" and s >= 0) or (part == "front" and s < 0):
            continue
        x, y = cx + rx * math.cos(a), cy + ry * s
        tx, ty = -rx * math.sin(a), ry * math.cos(a)
        ang = math.degrees(math.atan2(ty, tx))
        shade = JUTE if s > 0 else "#D8D1BE"
        L = max(bh * 1.1, bw * math.hypot(tx, ty) / rx)
        out.append(f'<g transform="translate({x:.1f} {y:.1f}) rotate({ang:.1f})">'
                   f'<rect x="{-L / 2:.1f}" y="{-bh / 2:.1f}" width="{L:.1f}" height="{bh}" rx="{bh * 0.45:.1f}" '
                   f'fill="{shade}" stroke="{JUTE_S}" stroke-width="1.3"/></g>')
    return out


def ring_gefuellt():
    W, H = 640, 440
    b = [f'<rect width="{W}" height="{H}" fill="{GRASS}"/>',
         '<ellipse cx="320" cy="225" rx="270" ry="175" fill="#7C6A45" opacity="0.55"/>']
    b.append(f'<ellipse cx="320" cy="225" rx="150" ry="95" fill="{WATER}" stroke="{WATER_D}" stroke-width="2"/>')
    for k in range(3):
        b.append(f'<ellipse cx="320" cy="225" rx="{40 + k * 35}" ry="{25 + k * 22}" fill="none" stroke="#fff" stroke-width="1" opacity="0.6"/>')
    for ring, (rx, ry, n) in enumerate(((175, 118, 22), (215, 150, 26))):
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * ring) / n
            x, y = 320 + rx * math.cos(a), 225 + ry * math.sin(a)
            ang = math.degrees(math.atan2(ry * math.cos(a), -rx * math.sin(a)))
            b.append(topbag(x - 27, y - 13, 54, 26, ang))
    b.append(t(320, 234, "Wasser in der Kade", 24, "middle", "bold", "#123A5A"))
    save("QuellkadeGefuellt", (0, 0, W, H), b, "Quellkade, von oben: ein Ring aus Sandsäcken, darin steht das Wasser")


def ring_schraeg():
    W, H = 640, 440
    b = [f'<rect width="{W}" height="{H}" fill="{GRASS}"/>',
         f'<rect width="{W}" height="120" fill="#B9D3E3"/>',
         f'<path d="M0,120 C150,105 480,130 640,112 L640,160 L0,160 Z" fill="{GRASS_D}"/>',
         '<ellipse cx="320" cy="300" rx="260" ry="95" fill="#6E5F3D" opacity="0.5"/>']
    cx, cy, layers = 320, 290, 4
    for k in range(layers):
        b += ring_bags(cx, cy - k * 24, 190 - k * 8, 70 - k * 3, 20, 62, 26, "back")
    top = cy - (layers - 1) * 24
    b.append(f'<ellipse cx="{cx}" cy="{top}" rx="{150 - layers * 6}" ry="{46}" fill="{WATER}" stroke="{WATER_D}" stroke-width="1.5"/>')
    for k in range(layers):
        b += ring_bags(cx, cy - k * 24, 190 - k * 8, 70 - k * 3, 20, 62, 26, "front")
    save("QuellkadeVerbund", (0, 60, W, 340), b, "Quellkade, schräg von der Seite: die Säcke im dichten Verbund aufgesetzt")


def slope_scene(b, W, H):
    b.append(f'<rect width="{W}" height="90" fill="#C9DCE8"/>')
    b.append(poly([(0, 90), (W, 90), (W, 300), (0, 330)], GRASS))
    b.append(poly([(0, 330), (W, 300), (W, H), (0, H)], "#8E9096"))
    b.append(line(0, 330, W, 300, stroke="#5D6A3C", w=3))


def vlies():
    W, H = 640, 440
    b = []
    slope_scene(b, W, H)
    b.append(poly([(240, 92), (410, 92), (540, 312), (95, 326)], FLEECE))
    for i in range(1, 6):
        f = i / 6
        xl = 240 + (95 - 240) * f
        xr = 410 + (540 - 410) * f
        b.append(line(xl + 2, 92 + 234 * f - 1, xr - 2, 92 + 220 * f - 1, stroke="#5E626D", w=1))
    b.append(line(470, 220, 520, 170, stroke="#fff", w=1.5))
    b.append(t(630, 130, "Vlies oder", 24, "end", "bold", "#fff"))
    b.append(t(630, 158, "Geotextil", 24, "end", "bold", "#fff"))
    b.append(t(20, 400, "Deichfuß", 24, weight="bold", fill="#fff"))
    save("DeichfussVlies", (0, 60, W, 380), b, "Deichfußsicherung: zuerst ein wasserdurchlässiger Stoff auf der Böschung")


def reihen():
    W, H = 640, 440
    b = [f'<rect width="{W}" height="{H}" fill="{FLEECE}"/>']
    for i in range(0, W, 32):
        b.append(line(i, 0, i, H, stroke="#555963", w=1))
    bw, bh, gap = 70, 38, 22
    pairs_x = [40, 40 + 2 * bw + gap, 40 + 4 * bw + 2 * gap]
    for pi, px in enumerate(pairs_x):
        rows = 8 if pi < 2 else 4
        for r in range(rows):
            for c in range(2):
                b.append(topbag(px + c * bw, 44 + r * (bh + 1), bw - 3, bh - 2))
    fx = pairs_x[0] + 2 * bw
    b.append(line(fx - 4, 372, fx + gap + 4, 372, stroke="#fff", w=2, arrow="both"))
    b.append(t(fx + gap / 2, 402, "Fuge ≈ 5 cm", 24, "middle", "bold", "#fff"))
    b.append(t(fx + gap / 2, 430, "oder eine Fußbreite", 22, "middle", fill="#fff"))
    b.append(t(pairs_x[0], 32, "2 Säcke nebeneinander", 24, weight="bold", fill="#fff"))
    save("DeichfussFuge", (0, 0, W, H), b, "Deichfußsicherung, von oben: je 2 Säcke nebeneinander, dazwischen eine Fuge von etwa 5 cm")


def fertig():
    W, H = 640, 440
    b = []
    slope_scene(b, W, H)
    b.append(poly([(200, 92), (450, 92), (600, 304), (40, 328)], FLEECE))
    y_front, y_back = 400, 215
    rows = 9
    for r in range(rows):
        f = r / rows
        y = y_front - (y_front - y_back) * (1 - (1 - f) ** 1.25)
        h = 34 * (1 - 0.55 * f)
        xl = 10 + 100 * f
        xr = 630 - 100 * f
        cols = 10
        w = (xr - xl) / cols
        for c in range(cols):
            b.append(f'<rect x="{xl + c * w + 1.5:.1f}" y="{y - h:.1f}" width="{w - 3 - (2 if c % 2 else 0):.1f}" '
                     f'height="{h - 2:.1f}" rx="{h * 0.35:.1f}" fill="{JUTE}" stroke="{JUTE_S}" stroke-width="1.2"/>')
    save("DeichfussBelegt", (0, 60, W, 380), b, "Deichfußsicherung: weitere Lagen Sandsäcke als Auflast auf dem Stoff")


# ======================================================== SVG -> XAML
def fmt(x):
    s = f"{x:.1f}".rstrip("0").rstrip(".")
    return "0" if s in ("-0", "") else s


def mul(m, n):
    a, b, c, d, e, f = m
    a2, b2, c2, d2, e2, f2 = n
    return (a * a2 + c * b2, b * a2 + d * b2, a * c2 + c * d2, b * c2 + d * d2, a * e2 + c * f2 + e, b * e2 + d * f2 + f)


def parse_transform(s):
    m = (1, 0, 0, 1, 0, 0)
    for name, args in re.findall(r"(\w+)\(([^)]*)\)", s or ""):
        v = [float(x) for x in re.split(r"[\s,]+", args.strip())]
        if name == "translate":
            m = mul(m, (1, 0, 0, 1, v[0], v[1] if len(v) > 1 else 0))
        elif name == "rotate":
            r = math.radians(v[0])
            rot = (math.cos(r), math.sin(r), -math.sin(r), math.cos(r), 0, 0)
            if len(v) == 3:
                m = mul(m, (1, 0, 0, 1, v[1], v[2]))
                m = mul(m, rot)
                m = mul(m, (1, 0, 0, 1, -v[1], -v[2]))
            else:
                m = mul(m, rot)
        else:
            raise ValueError(name)
    return m


def apply(m, x, y):
    a, b, c, d, e, f = m
    return a * x + c * y + e, b * x + d * y + f


def angle(m):
    return math.degrees(math.atan2(m[1], m[0]))


def pt(m, x, y):
    x, y = apply(m, x, y)
    return f"{fmt(x)},{fmt(y)}"


def arc(m, r, r2, x, y, large=0, sweep=1):
    # The pictures only translate and rotate, so a circle stays a circle and an ellipse turns
    # by the matrix's angle.
    return f"A{fmt(r)},{fmt(r2)} {fmt(angle(m))} {large} {sweep} {pt(m, x, y)}"


def rect_data(m, x, y, w, h, rx):
    r = min(rx, w / 2, h / 2)
    if r <= 0:
        return f"M{pt(m, x, y)} L{pt(m, x + w, y)} L{pt(m, x + w, y + h)} L{pt(m, x, y + h)} Z"
    return (f"M{pt(m, x + r, y)} L{pt(m, x + w - r, y)} {arc(m, r, r, x + w, y + r)} "
            f"L{pt(m, x + w, y + h - r)} {arc(m, r, r, x + w - r, y + h)} "
            f"L{pt(m, x + r, y + h)} {arc(m, r, r, x, y + h - r)} "
            f"L{pt(m, x, y + r)} {arc(m, r, r, x + r, y)} Z")


def ellipse_data(m, cx, cy, rx, ry):
    return (f"M{pt(m, cx - rx, cy)} {arc(m, rx, ry, cx + rx, cy, 1)} "
            f"{arc(m, rx, ry, cx - rx, cy, 1)} Z")


def path_data(m, d):
    tokens = re.findall(r"[MmLlCcQqTtAaHhVvZz]|-?\d*\.?\d+(?:e-?\d+)?", d)
    out, i, cmd = [], 0, None
    cx = cy = sx = sy = 0.0
    qx = qy = None  # the last Q control point, which a T reflects

    def num():
        nonlocal i
        v = float(tokens[i])
        i += 1
        return v

    while i < len(tokens):
        if re.match(r"[A-Za-z]", tokens[i]):
            cmd = tokens[i]
            i += 1
            if cmd in "Zz":
                out.append("Z")
                cx, cy = sx, sy
                continue
        rel = cmd.islower()
        ox, oy = (cx, cy) if rel else (0.0, 0.0)
        c = cmd.upper()
        if c not in "QT":
            qx = qy = None
        if c in "ML":
            x, y = num() + ox, num() + oy
            out.append(("M" if c == "M" else "L") + pt(m, x, y))
            cx, cy = x, y
            if c == "M":
                sx, sy = x, y
                cmd = "l" if rel else "L"
        elif c == "H":
            cx = num() + ox
            out.append("L" + pt(m, cx, cy))
        elif c == "V":
            cy = num() + oy
            out.append("L" + pt(m, cx, cy))
        elif c == "C":
            p = [(num() + ox, num() + oy) for _ in range(3)]
            out.append("C" + " ".join(pt(m, *q) for q in p))
            cx, cy = p[-1]
        elif c == "Q":
            p = [(num() + ox, num() + oy) for _ in range(2)]
            out.append("Q" + " ".join(pt(m, *q) for q in p))
            (qx, qy), (cx, cy) = p
        elif c == "T":
            # Written out as the Q it stands for: the control point mirrored through the start.
            q = (2 * cx - qx, 2 * cy - qy) if qx is not None else (cx, cy)
            x, y = num() + ox, num() + oy
            out.append("Q" + pt(m, *q) + " " + pt(m, x, y))
            (qx, qy), (cx, cy) = q, (x, y)
        elif c == "A":
            r, r2, rot, large, sweep = num(), num(), num(), int(num()), int(num())
            x, y = num() + ox, num() + oy
            out.append(f"A{fmt(r)},{fmt(r2)} {fmt(rot + angle(m))} {large} {sweep} {pt(m, x, y)}")
            cx, cy = x, y
        else:
            raise ValueError(cmd)
    return " ".join(out)


def colour(c):
    if c is None or c == "none":
        return None
    c = c.upper()
    if len(c) == 4:
        c = "#" + "".join(ch * 2 for ch in c[1:])
    return c


# How far below the top of its line Barlow, the app's body font, sets the baseline, per unit of
# font size: what turns an SVG text's baseline into a TextBlock's top.
ASCENT = 1.0
BOX = 600


def shape(el, m, opacity, out, pad):
    tag = el.tag.split("}")[-1]

    def g(k, dflt=0.0):
        return float(el.get(k, dflt))

    if tag == "g":
        m2 = mul(m, parse_transform(el.get("transform")))
        for child in el:
            shape(child, m2, opacity * float(el.get("opacity", 1)), out, pad)
        return
    if tag == "title":
        return
    op = opacity * float(el.get("opacity", 1))
    opa = "" if op >= 0.999 else f' Opacity="{fmt(op)}"'
    if tag == "text":
        x, y = apply(m, g("x"), g("y"))
        size = g("font-size")
        anchor = el.get("text-anchor", "start")
        top = y - size * ASCENT
        if anchor == "middle":
            left, extra = x - BOX / 2, f' Width="{BOX}" TextAlignment="Center"'
        elif anchor == "end":
            left, extra = x - BOX, f' Width="{BOX}" TextAlignment="Right"'
        else:
            left, extra = x, ""
        weight = ' FontWeight="Bold"' if el.get("font-weight") == "bold" else ""
        out.append(f'{pad}<TextBlock Canvas.Left="{fmt(left)}" Canvas.Top="{fmt(top)}" FontSize="{fmt(size)}"{weight} '
                   f'Foreground="{colour(el.get("fill", INK))}"{extra}{opa} Text={quoteattr(el.text or "")} />')
        return
    if tag == "rect":
        d = rect_data(m, g("x"), g("y"), g("width"), g("height"), g("rx"))
    elif tag == "polygon":
        pts = re.findall(r"(-?[\d.]+),(-?[\d.]+)", el.get("points"))
        d = "M" + " L".join(pt(m, float(a), float(b)) for a, b in pts) + " Z"
    elif tag == "line":
        d = f"M{pt(m, g('x1'), g('y1'))} L{pt(m, g('x2'), g('y2'))}"
    elif tag == "circle":
        d = ellipse_data(m, g("cx"), g("cy"), g("r"), g("r"))
    elif tag == "ellipse":
        d = ellipse_data(m, g("cx"), g("cy"), g("rx"), g("ry"))
    elif tag == "path":
        d = path_data(m, el.get("d"))
    else:
        raise ValueError(tag)
    fill = colour(el.get("fill", "none" if tag == "line" else "#000"))
    stroke = colour(el.get("stroke"))
    if not fill and not stroke:
        return
    attrs = f' Data="{d}"'
    if fill:
        attrs += f' Fill="{fill}"'
    if stroke:
        w = g("stroke-width", 1)
        attrs += f' Stroke="{stroke}" StrokeThickness="{fmt(w)}"'
        if el.get("stroke-dasharray"):
            # Avalonia counts a dash in stroke widths, SVG in user units.
            dash = [float(v) / w for v in el.get("stroke-dasharray").split()]
            attrs += f' StrokeDashArray="{",".join(fmt(v) for v in dash)}"'
        if el.get("stroke-linecap") == "round":
            attrs += ' StrokeLineCap="Round"'
        if el.get("stroke-linejoin") == "round":
            attrs += ' StrokeJoin="Round"'
    out.append(f"{pad}<Path{attrs}{opa} />")


def svg_text(view, body, title):
    x, y, w, h = view
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x} {y} {w} {h}" width="{w}" height="{h}" '
            f'font-family="{FONT}">\n<title>{title}</title>\n'
            f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#ffffff"/>\n' + "\n".join(body) + "\n</svg>\n")


def xaml(key, view, body, title):
    x, y, w, h = view
    root = ET.fromstring(svg_text(view, body, title))
    m = (1, 0, 0, 1, -x, -y)
    out = []
    for child in root:
        shape(child, m, 1.0, out, "        ")
    return "\n".join([
        f"  <!-- {title} -->",
        f'  <ControlTemplate x:Key="{key}">',
        '    <Viewbox Stretch="Uniform">',
        f'      <Canvas Width="{fmt(w)}" Height="{fmt(h)}" ClipToBounds="True">',
        *out,
        "      </Canvas>",
        "    </Viewbox>",
        "  </ControlTemplate>",
    ])


def main():
    out = sys.argv[1]
    svg_dir = sys.argv[2] if len(sys.argv) > 2 else None
    sandsack()
    damm("DammNormal", "Sandsackdamm, normale Stabilität: 10 Lagen, etwa 1,0 m hoch, die Basis mindestens doppelt so breit", False)
    damm("DammErhoeht", "Sandsackdamm, erhöhte Stabilität: 10 Lagen, etwa 1,0 m hoch, die Basis mindestens doppelt so breit", True)
    quellkade_schnitt()
    quellkade_funktion()
    basis(1)
    basis(2)
    ring_schraeg()
    ring_gefuellt()
    vlies()
    reihen()
    fertig()
    begriffe()
    idealaufbau()
    if svg_dir:
        os.makedirs(svg_dir, exist_ok=True)
        for key, view, body, title in PICTURES:
            with open(os.path.join(svg_dir, key + ".svg"), "w", encoding="utf-8") as f:
                f.write(svg_text(view, body, title))
    head = ("<!-- Generated by scripts/sandsack-zeichnungen.py: the Sandsack helper's Deichverteidigung\n"
            "     pictures (#83), drawn for this app from the facts of the Taschenkarte Deichverteidigung,\n"
            "     THW OV Emden, Stand 12/2007. Nothing is copied from the card. Regenerate rather than\n"
            "     edit by hand. The pictures keep their own colours in both themes. -->\n"
            '<ResourceDictionary xmlns="https://github.com/avaloniaui"\n'
            '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">\n')
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(head + "\n\n".join(xaml(*p) for p in PICTURES) + "\n</ResourceDictionary>\n")
    print(f"{len(PICTURES)} pictures", file=sys.stderr)


if __name__ == "__main__":
    main()
