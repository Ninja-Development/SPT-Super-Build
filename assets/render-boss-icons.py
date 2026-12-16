"""Draws one BOSS icon per caliber, in the style chosen for BOSS (assets/boss-round.png): a dark case with
silver edges and an orange to purple gradient, shaped like the real cartridge.

Run from the repo root:  python assets/render-boss-icons.py
Needs Pillow and numpy. Writes assets/boss/boss-<name>.png (transparent, 512 px) and assets/boss/_sheet.png.

The shapes use real cartridge sizes in millimetres. A caliber that is not listed in ROUNDS still gets a BOSS
round in the game; it just has no icon of its own yet.
"""
import importlib.util
import os

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "boss")
os.makedirs(OUT, exist_ok=True)

# Reuse the colours and helpers of the concept renderer.
_spec = importlib.util.spec_from_file_location("concept", os.path.join(HERE, "render-boss-ammo.py"))
concept = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(concept)
gradient, to_image, glow, smooth = concept.gradient, concept.to_image, concept.glow, concept.smooth
DARK, SILVER, font = concept.DARK, concept.SILVER, concept.font

SIZE = 512
SS = 3

# name (matches BossAmmo.SlugFor of the label, so the game plugin can find the file), label, kind, case length, case diameter, rim diameter, bullet diameter, overall length (all mm)
# kind: bottle = necked rifle case, straight = pistol case, shell = shotgun shell
ROUNDS = [
    ("545x39",   "5.45x39",    "bottle",   39.0, 10.0, 10.0,  5.6, 57.0),
    ("556x45",   "5.56x45",    "bottle",   44.7,  9.5,  9.6,  5.7, 57.4),
    ("762x39",   "7.62x39",    "bottle",   38.7, 11.3, 11.4,  7.9, 56.0),
    ("762x51",   "7.62x51",    "bottle",   51.0, 11.9, 12.0,  7.8, 70.0),
    ("762x54r",  "7.62x54R",   "bottle",   53.7, 12.4, 14.5,  7.9, 77.0),
    ("300blk",   ".300 BLK",   "bottle",   35.0,  9.5,  9.6,  7.8, 57.0),
    ("9x39",     "9x39",       "bottle",   38.8, 11.3, 12.5,  9.3, 60.0),
    ("366tkm",   ".366 TKM",   "bottle",   38.7, 11.3, 11.4,  9.3, 56.0),
    ("68x51",    "6.8x51",     "bottle",   51.5, 11.9, 12.0,  7.0, 71.0),
    ("127x55",   "12.7x55",    "bottle",   55.0, 13.2, 13.5, 12.7, 83.0),
    ("338lm",    ".338 LM",    "bottle",   69.2, 14.9, 14.9,  8.6, 93.5),
    ("57x28",    "5.7x28",     "bottle",   28.9,  7.9,  7.8,  5.7, 40.5, 0.18),
    ("46x30",    "4.6x30",     "bottle",   30.3,  8.0,  8.0,  4.7, 38.5, 0.18),
    ("762x25tt",   "7.62x25 TT", "bottle",   25.0,  9.9,  9.9,  7.9, 35.0, 0.16),
    ("9x19",     "9x19",       "straight", 19.2,  9.9,  9.9,  9.0, 29.7),
    ("9x18pm",     "9x18 PM",    "straight", 18.0,  9.9, 10.0,  9.3, 25.0),
    ("9x21",     "9x21",       "straight", 21.0,  9.9,  9.9,  9.0, 30.0),
    ("45acp",    ".45 ACP",    "straight", 22.8, 12.0, 12.1, 11.5, 32.4),
    ("357magnum",   ".357 Magnum", "straight", 33.0, 10.9, 11.9,  9.1, 40.0),
    ("1270",    "12/70",      "shell",    70.0, 20.5, 20.5, 20.5, 70.0),
    ("2070",    "20/70",      "shell",    70.0, 18.5, 18.5, 18.5, 70.0),
    ("23x75",    "23x75",      "shell",    75.0, 26.0, 26.0, 26.0, 75.0),
    ("127x108",  "12.7x108",   "bottle",  108.0, 21.8, 21.8, 13.0, 147.0, 0.12),
    ("50ae",     ".50 AE",     "straight", 32.6, 13.9, 13.4, 12.7, 40.0),
    ("50bmg",    ".50 BMG",    "bottle",   99.0, 20.4, 20.4, 13.0, 138.0, 0.12),
    ("40x46",    "40x46",      "shell",    46.0, 40.0, 43.0, 40.0, 80.0),
]
LONGEST = 93.5


def profile(kind, cl, bd, rd, pd, oal, shoulder, u):
    """Half width of the cartridge (mm) at each point u along it, and the places to draw a ring."""
    r = np.zeros_like(u)
    rim_t, groove_t = 1.3, 1.4

    if kind == "shell":
        d = bd / 2
        brass = 0.2 * oal
        crimp = 0.955 * oal
        r[(u >= 0) & (u < 1.5)] = d * 1.07
        r[(u >= 1.5) & (u < brass)] = d * 1.02
        r[(u >= brass) & (u < crimp)] = d
        m = (u >= crimp) & (u <= oal)
        r[m] = d * (1 - 0.16 * (u[m] - crimp) / (oal - crimp))
        return r, [brass, crimp]

    bd, rd, pd = bd / 2, rd / 2, pd / 2
    r[(u >= 0) & (u < rim_t)] = rd
    r[(u >= rim_t) & (u < rim_t + groove_t)] = min(bd, rd) * 0.86
    body0 = rim_t + groove_t

    if kind == "bottle":
        neck_r = pd * 1.08
        neck_len = 0.1 * cl
        sh_len = shoulder * cl
        s0, s1 = cl - neck_len - sh_len, cl - neck_len
        body_end = bd * 0.97
        m = (u >= body0) & (u < s0)
        r[m] = bd + (body_end - bd) * (u[m] - body0) / (s0 - body0)
        m = (u >= s0) & (u < s1)
        r[m] = body_end + (neck_r - body_end) * (u[m] - s0) / (s1 - s0)
        r[(u >= s1) & (u < cl)] = neck_r
        rings = [body0, s0, s1, cl]
        sharp = 1.7
    else:
        m = (u >= body0) & (u < cl)
        r[m] = bd * (1 - 0.03 * (u[m] - body0) / (cl - body0))
        rings = [body0, cl]
        sharp = 2.4

    m = (u >= cl) & (u <= oal)
    t = (u[m] - cl) / (oal - cl)
    r[m] = pd * (0.1 + 0.9 * np.sqrt(np.clip(1 - t ** sharp, 0, 1)))
    return r, rings


def cartridge(kind, cl, bd, rd, pd, oal, shoulder=0.14, length_px=700):
    """The round lying horizontally, base on the left. Returns an RGBA image."""
    pad = 1.5
    ppm = length_px * SS / (oal + 2 * pad)
    maxd = max(bd, rd, pd)
    w = int((oal + 2 * pad) * ppm)
    h = int((maxd + 2 * pad) * ppm)
    ys, xs = np.mgrid[0:h, 0:w].astype(float)
    u = xs / ppm - pad
    v = (ys - h / 2) / ppm

    r, rings = profile(kind, cl, bd, rd, pd, oal, shoulder, u)
    inside = np.minimum.reduce([(r - np.abs(v)) * ppm, (u - 0) * ppm, (oal - u) * ppm])
    inside[(u < 0) | (u > oal)] = -1e3
    mask = smooth(inside, 1.2 * SS)

    n = np.clip(v / np.maximum(r, 1e-6), -1, 1)
    lit = np.sqrt(np.clip(1 - n ** 2, 0, 1))
    rgb = np.broadcast_to(DARK[None, None, :] * (0.55 + 0.45 * lit)[..., None], (h, w, 3)).copy()

    if kind == "shell":
        brass, crimp = rings
        band = (u > 0.42 * oal) & (u < 0.82 * oal)
        gcol = gradient(np.clip((u - 0.42 * oal) / (0.4 * oal), 0, 1)) * (0.45 + 0.55 * lit)[..., None]
        rgb[band] = gcol[band]
        base = u < brass
        rgb[base] = (SILVER * 0.45 * (0.6 + 0.4 * lit)[..., None])[base]
    else:
        band = (u > 0.30 * cl) & (u < 0.62 * cl)
        gcol = gradient(np.clip((u - 0.30 * cl) / (0.32 * cl), 0, 1)) * (0.45 + 0.55 * lit)[..., None]
        rgb[band] = gcol[band]
        bullet = u >= cl
        bcol = gradient(np.clip((u - cl) / (oal - cl), 0, 1)) * (0.55 + 0.45 * lit)[..., None]
        rgb[bullet] = bcol[bullet]

    # Silver outline, silver rings between sections, and a thin highlight along the top.
    edge = np.clip(1 - np.abs(inside - 5 * SS) / (5.0 * SS), 0, 1) * (inside > 0)
    silver = SILVER[None, None, :] * (0.7 + 0.3 * (1 - np.abs(n)))[..., None]
    rgb = rgb * (1 - edge[..., None]) + silver * edge[..., None]
    for x0 in rings:
        ring = np.clip(1 - np.abs(u - x0) * ppm / (3.5 * SS), 0, 1) * (mask > 0)
        rgb = rgb * (1 - ring[..., None]) + SILVER * ring[..., None]
    top = np.clip(1 - np.abs(n + 0.62) / 0.07, 0, 1) * (u > 3) * (u < 0.9 * (cl if kind != "shell" else oal)) * mask
    rgb = rgb + 90 * top[..., None]

    return to_image(rgb, mask).resize((w // SS, h // SS), Image.LANCZOS)


def icon(spec):
    name, label, kind, cl, bd, rd, pd, oal, *rest = spec
    shoulder = rest[0] if rest else 0.14
    # Smaller rounds are drawn smaller, so the icons keep the real pecking order of sizes.
    length_px = 760 * (0.42 + 0.58 * min(1.0, oal / LONGEST))  # longer rounds are fitted to the icon anyway
    sprite = cartridge(kind, cl, bd, rd, pd, oal, shoulder, length_px)
    sprite = glow(sprite.rotate(45, resample=Image.BICUBIC, expand=True), 14, 0.85)

    box = sprite.getbbox()
    sprite = sprite.crop(box)
    fit = min(1.0, SIZE * 0.88 / max(sprite.size))
    sprite = sprite.resize((max(1, int(sprite.width * fit)), max(1, int(sprite.height * fit))), Image.LANCZOS)
    canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    canvas.alpha_composite(sprite, ((SIZE - sprite.width) // 2, (SIZE - sprite.height) // 2))
    return canvas


def sheet(icons):
    """Every icon on an inventory-style tile, large and at the real 63 px cell size."""
    cols = 6
    big, pad = 150, 14
    rows = (len(icons) + cols - 1) // cols
    img = Image.new("RGBA", (cols * (big + pad) + pad, rows * (big + 44 + pad) + pad + 24 + 2 * 67 + 20), (12, 12, 15, 255))
    d = ImageDraw.Draw(img)
    for i, (label, ic) in enumerate(icons):
        x = pad + (i % cols) * (big + pad)
        y = pad + (i // cols) * (big + 44 + pad)
        tile = Image.new("RGBA", (big, big), (34, 30, 48, 255))
        ImageDraw.Draw(tile).rectangle([0, 0, big - 1, big - 1], outline=(150, 156, 166, 255), width=2)
        tile.alpha_composite(ic.resize((big, big), Image.LANCZOS))
        img.alpha_composite(tile, (x, y))
        d.text((x, y + big + 6), label, fill=(214, 220, 230, 255), font=font(15))
    # Real size row.
    y = rows * (big + 44 + pad) + pad
    d.text((pad, y), "Real inventory size (63 px per cell):", fill=(214, 220, 230, 255), font=font(14))
    for i, (label, ic) in enumerate(icons):
        tile = Image.new("RGBA", (63, 63), (34, 30, 48, 255))
        tile.alpha_composite(ic.resize((63, 63), Image.LANCZOS))
        img.alpha_composite(tile, (pad + (i % 14) * 67, y + 24 + (i // 14) * 67))
    return img


def main():
    icons = []
    for spec in ROUNDS:
        ic = icon(spec)
        ic.save(os.path.join(OUT, f"boss-{spec[0]}.png"))
        icons.append((spec[1], ic))
        print("wrote", f"boss-{spec[0]}.png")
    sheet(icons).save(os.path.join(OUT, "_sheet.png"))
    print("wrote _sheet.png")


if __name__ == "__main__":
    main()
