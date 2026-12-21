"""Draw the Elektro helper's pictures (#245) and write them as XAML.

Usage: elektro-zeichnungen.py src/Helpers/Elektro/FwAssist.Helpers.Elektro.Ui/Drawings/Elektrozeichnungen.axaml [<svg-dir>]

Every shape is constructed here in code from the values the helper states: the Isolatorlängen of
DGUV 203-052, the Strahlrohrabstände of DIN VDE 0132 Tabelle 4 and the 20 m Spannungstrichter of
the brandwacht. Nothing is traced or copied from a source's pictures. The car is no real model.

Each picture is written as a small SVG (into <svg-dir>, if given) and turned into an Avalonia
ControlTemplate by the same code as the Motorsäge's pictures, which this script loads from
motorsaege-zeichnungen.py. A tool for whoever changes a picture, not a build step.

Style as the Motorsäge's: white ground, ink, what is live in red, labels 13 px on a picture
360 px wide.
"""
import importlib.util
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True  # no __pycache__ beside the scripts
_spec = importlib.util.spec_from_file_location("motorsaege_zeichnungen", Path(__file__).with_name("motorsaege-zeichnungen.py"))
ms = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ms)

INK, RED, GREY, MUTED = ms.INK, ms.RED, ms.GREY, ms.MUTED
text, line, dim = ms.text, ms.line, ms.dim
PANEL = "#1D3D6B"
FOAM = "#E6ECF2"
ORANGE = "#E8730C"
GROUND = "#B9C0CB"

PICTURES = []


def save(key, title, w, h, body):
    PICTURES.append((key, (0, 0, w, h), body, title))


def bolt(x, y, s=1.0):
    """A lightning bolt, the sign for what is live, its tip at (x, y + 22 s)."""
    pts = [(4, 0), (12, 0), (8, 9), (14, 9), (2, 22), (5, 12), (0, 12)]
    return '<polygon points="' + " ".join(f"{x + a * s - 7 * s:.1f},{y + b * s:.1f}" for a, b in pts) + f'" fill="{RED}"/>'


def person(x, y, colour=INK):
    """A standing figure, feet at (x, y), 44 px tall."""
    return (f'<circle cx="{x}" cy="{y - 38}" r="6" fill="{colour}"/>'
            + line(x, y - 31, x, y - 14, colour, 3)
            + line(x, y - 14, x - 6, y, colour, 3) + line(x, y - 14, x + 6, y, colour, 3)
            + line(x, y - 27, x - 8, y - 18, colour, 3) + line(x, y - 27, x + 8, y - 18, colour, 3))


# Freileitungen: the insulator of each level hangs from its cross-arm to scale, 3.50 m = 105 px.
# The masts are only named: 75 m beside 8 m would leave nothing to see.
def freileitungen():
    scale = 30
    levels = [("NS", 0.10, "0,10", "8–12 m"), ("MS", 0.25, "0,25", "10–16 m"), ("110 kV", 1.10, "1,10", "25–30 m"),
              ("220 kV", 2.30, "2,30", "35–75 m"), ("380 kV", 3.50, "3,50", "35–75 m")]
    b = [text(180, 20, "Isolatorlänge, maßstäblich", 13, "middle", "bold")]
    arm = 40
    for i, (name, m, label, mast) in enumerate(levels):
        x = 36 + i * 72
        b.append(line(x - 26, arm, x + 26, arm, INK, 4))
        length = max(m * scale, 4)
        discs = max(int(length // 7), 1)
        b.append(line(x, arm, x, arm + length, INK, 1.5))
        for k in range(discs):
            cy = arm + (k + 0.5) * length / discs
            b.append(f'<ellipse cx="{x}" cy="{cy:.1f}" rx="7" ry="2.6" fill="{GREY}"/>')
        b.append(f'<circle cx="{x}" cy="{arm + length + 4:.1f}" r="4" fill="{RED}"/>')
        b.append(text(x, arm + length + 24, label + " m", 13, "middle"))
        b.append(text(x, 196, name, 13, "middle", "bold"))
        b.append(text(x, 214, "Mast", 13, "middle", fill=MUTED))
        b.append(text(x, 230, mast, 13, "middle", fill=MUTED))
    save("Freileitungen", "Freileitungen von Niederspannung bis 380 kV: Masthöhe und Isolatorlänge im Vergleich",
         360, 240, "\n".join(b))


# Strahlrohrabstand: distances from the live part (left) to the Strahlrohr, 10 m = 290 px.
def strahlrohrabstand():
    px = 29
    x0 = 44
    b = [line(x0, 30, x0, 214, RED, 3), bolt(x0 - 18, 14), text(x0 - 6, 234, "unter Spannung", 13, "start", fill=RED)]
    rows = [("Niederspannung", 34, [("Sprühstrahl", 1), ("Vollstrahl", 5)]),
            ("Hochspannung", 124, [("Sprühstrahl", 5), ("Vollstrahl", 10)])]
    for title, y, items in rows:
        b.append(text(x0 + 10, y + 4, title, 13, "start", "bold"))
        for j, (art, m) in enumerate(items):
            yy = y + 30 + j * 34
            x1 = x0 + m * px
            b.append(dim(x0 + 2, yy, x1, yy))
            b.append(f'<rect x="{x1}" y="{yy - 4}" width="12" height="8" rx="2" fill="{INK}"/>')
            label = f"{art} {m} m"
            if m * px > 120:
                b.append(text((x0 + x1) / 2, yy - 6, label, 13, "middle"))
            else:
                b.append(text(x1 + 18, yy + 5, label, 13, "start"))
    save("Strahlrohrabstand", "Strahlrohrabstände mit CM-Strahlrohr: Niederspannung Sprühstrahl 1 m, Vollstrahl 5 m; Hochspannung 5 m und 10 m",
         360, 244, "\n".join(b))


# Spannungstrichter: a conductor on the ground, rings of falling voltage around it, a person
# leaving with small steps.
def spannungstrichter():
    cx, cy = 150, 140
    b = []
    for rx, ry, a in ((140, 44, 0.12), (95, 30, 0.22), (52, 17, 0.38)):
        b.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="{RED}" fill-opacity="{a}"/>')
    b.append(line(30, 20, 30, 96, INK, 4))
    b.append(line(18, 28, 42, 28, INK, 3))
    b.append(f'<path d="M42,28 Q120,40 {cx},{cy}" stroke="{INK}" stroke-width="2.5" fill="none"/>')
    b.append(bolt(cx + 4, cy - 34, 0.8))
    for k, (fx, fy) in enumerate(((246, 150), (258, 146), (270, 150), (282, 146))):
        b.append(f'<ellipse cx="{fx}" cy="{fy}" rx="4" ry="2" fill="{INK}"/>')
    b.append(person(316, 150))
    b.append(dim(cx, 200, cx + 140, 200))
    b.append(text(cx + 70, 220, "mindestens 20 m", 13, "middle", "bold"))
    b.append(text(176, 80, "Leitung am Boden", 13, "start"))
    b.append(text(236, 182, "kleine Schritte", 13, "start"))
    save("Spannungstrichter", "Herabgefallene Leitung: Spannungstrichter mit mindestens 20 m Radius, mit kleinen Schritten verlassen",
         360, 230, "\n".join(b))


# Schaumteppich: foam joins a live part and the Einsatzkraft standing in it.
def schaumteppich():
    b = [line(0, 150, 360, 150, GROUND, 2)]
    b.append(f'<rect x="24" y="70" width="60" height="80" rx="4" fill="{MUTED}"/>')
    b.append(bolt(54, 84))
    b.append(f'<path d="M14,150 Q20,118 60,124 Q120,112 180,122 Q250,110 320,124 Q346,126 350,150 Z" fill="{FOAM}" stroke="{GREY}" stroke-width="1.5"/>')
    b.append(person(300, 150))
    b.append(f'<path d="M90,134 L270,134" stroke="{RED}" stroke-width="2.5" fill="none" marker-end="url(#r)"/>')
    b.append(text(54, 56, "unter Spannung", 13, "middle", fill=RED))
    b.append(text(180, 172, "Schaumteppich leitet", 13, "middle", "bold"))
    b.append(text(300, 96, "Einsatzkraft", 13, "middle"))
    save("Schaumteppich", "Schaumteppich trägt die Spannung vom spannungsführenden Teil bis zur Einsatzkraft",
         360, 184, "\n".join(b))


# PV-Anlage: from the modules to the DC-Freischalter it is live in daylight, whatever is switched.
def pv_anlage():
    b = [f'<circle cx="320" cy="34" r="14" fill="#F2B300"/>']
    for k in range(8):
        a = k * math.pi / 4
        b.append(line(320 + 19 * math.cos(a), 34 + 19 * math.sin(a), 320 + 26 * math.cos(a), 34 + 26 * math.sin(a), "#B38300", 2))
    b.append(f'<path d="M14,96 L90,30 L166,96" stroke="{INK}" stroke-width="3" fill="none"/>')
    ux, uy = 76 / math.hypot(76, 66), -66 / math.hypot(76, 66)
    nx, ny = uy, -ux  # outward, up and to the left
    for k in range(3):
        a = 18 + k * 30
        x1, y1 = 14 + ux * a + nx * 3, 96 + uy * a + ny * 3
        x2, y2 = x1 + ux * 26, y1 + uy * 26
        pts = [(x1, y1), (x2, y2), (x2 + nx * 9, y2 + ny * 9), (x1 + nx * 9, y1 + ny * 9)]
        b.append('<polygon points="' + " ".join(f"{px:.1f},{py:.1f}" for px, py in pts) + f'" fill="{PANEL}"/>')
    b.append(f'<path d="M60,56 L110,56 L110,150 L156,150" stroke="{RED}" stroke-width="3" fill="none"/>')
    b.append(f'<rect x="156" y="136" width="40" height="28" rx="3" fill="#FFFFFF" stroke="{INK}" stroke-width="2"/>')
    b.append(line(166, 156, 186, 144, INK, 2))
    b.append(line(196, 150, 226, 150, RED, 3))
    b.append(f'<rect x="226" y="130" width="50" height="40" rx="3" fill="#FFFFFF" stroke="{INK}" stroke-width="2"/>')
    b.append(text(251, 155, "DC/AC", 13, "middle", "bold"))
    b.append(line(276, 150, 340, 150, INK, 3))
    b.append(text(118, 124, "DC", 13, "start", "bold", RED))
    b.append(text(308, 140, "AC", 13, "middle", "bold"))
    b.append(text(176, 186, "DC-Frei-", 13, "middle"))
    b.append(text(176, 202, "schalter", 13, "middle"))
    b.append(text(251, 186, "Wechsel-", 13, "middle"))
    b.append(text(251, 202, "richter", 13, "middle"))
    b.append(f'<path d="M40,214 L40,222 L196,222 L196,214" stroke="{RED}" stroke-width="2" fill="none"/>')
    b.append(text(118, 240, "bei Tageslicht unter Spannung", 13, "middle", "bold", RED))
    save("PvAnlage", "PV-Anlage: von den Modulen bis zum DC-Freischalter bei Tageslicht unter Spannung",
         360, 250, "\n".join(b))


# Elektrofahrzeug: a generic car from the side, the Hochvoltbatterie in the floor, orange cables
# to the drive, the 12-V-Batterie at the front and a Wartungsstecker on the battery.
def e_fahrzeug():
    b = [f'<path d="M20,120 L20,96 Q24,84 44,82 L90,78 L126,52 Q136,46 152,46 L238,46 Q252,46 262,56 L290,80 L330,86 Q342,90 342,104 L342,120 Z" fill="#FFFFFF" stroke="{INK}" stroke-width="3"/>']
    for wx in (76, 290):
        b.append(f'<circle cx="{wx}" cy="122" r="20" fill="{INK}"/>')
        b.append(f'<circle cx="{wx}" cy="122" r="8" fill="{GREY}"/>')
    b.append(f'<rect x="104" y="104" width="160" height="16" rx="3" fill="{MUTED}"/>')
    b.append(f'<path d="M110,104 L110,90 L40,90 L40,96" stroke="{ORANGE}" stroke-width="5" fill="none"/>')
    b.append(f'<rect x="26" y="96" width="26" height="18" rx="2" fill="#FFFFFF" stroke="{INK}" stroke-width="2"/>')
    b.append(f'<rect x="296" y="90" width="22" height="14" rx="2" fill="{INK}"/>')
    b.append(f'<rect x="182" y="96" width="16" height="10" rx="2" fill="{ORANGE}"/>')
    b.append(line(184, 155, 184, 120, INK, 1.2))
    b.append(text(184, 170, "Hochvoltbatterie", 13, "middle"))
    b.append(line(80, 90, 80, 32, INK, 1.2))
    b.append(text(80, 24, "orange HV-Kabel", 13, "middle"))
    b.append(line(190, 96, 190, 32, INK, 1.2))
    b.append(text(202, 24, "Wartungsstecker", 13, "start"))
    b.append(line(307, 90, 307, 32, INK, 1.2))
    b.append(text(340, 24, "12 V", 13, "end"))
    b.append(text(39, 170, "Antrieb", 13, "middle"))
    b.append(line(39, 155, 39, 114, INK, 1.2))
    save("EFahrzeug", "Elektrofahrzeug: orange Hochvoltkabel, Hochvoltbatterie, 12-Volt-Batterie und Wartungsstecker",
         360, 180, "\n".join(b))


def main():
    out = sys.argv[1]
    svg_dir = sys.argv[2] if len(sys.argv) > 2 else None
    for draw in (spannungstrichter, strahlrohrabstand, schaumteppich, freileitungen, pv_anlage, e_fahrzeug):
        draw()
    if svg_dir:
        Path(svg_dir).mkdir(parents=True, exist_ok=True)
        for key, view, body, title in PICTURES:
            Path(svg_dir, key + ".svg").write_text(ms.svg_text(view, body, title), encoding="utf-8")
    head = ("<!-- Generated by scripts/elektro-zeichnungen.py: the Elektro helper's pictures (#245),\n"
            "     drawn for this app from the values it states. Nothing is traced or copied from a\n"
            "     source. Regenerate rather than edit by hand. The pictures keep their own colours and\n"
            "     light ground in both themes. -->\n"
            '<ResourceDictionary xmlns="https://github.com/avaloniaui"\n'
            '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">\n')
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(head + "\n\n".join(ms.xaml(*p) for p in PICTURES) + "\n</ResourceDictionary>\n")
    print(f"{len(PICTURES)} pictures", file=sys.stderr)


if __name__ == "__main__":
    main()
