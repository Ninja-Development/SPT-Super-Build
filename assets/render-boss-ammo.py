"""Draws concept images for the BOSS ammo: dark body, silver edges, orange to purple gradient.

Run from the repo root:  python assets/render-boss-ammo.py
Needs Pillow and numpy. Writes the PNGs into assets/ (next to this script).
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = os.path.dirname(os.path.abspath(__file__))
ORANGE = np.array([255, 112, 18], float)
PURPLE = np.array([150, 40, 214], float)
SILVER = np.array([214, 220, 230], float)
DARK = np.array([30, 31, 42], float)
S = 1024  # canvas size for the big images
SS = 3    # supersampling factor


def gradient(t):
    """Orange (t=0) to purple (t=1), brightest in the middle so it reads as a glow."""
    t = np.clip(t, 0, 1)[..., None]
    return ORANGE * (1 - t) + PURPLE * t


def smooth(edge_dist, width=1.5):
    """1 inside, 0 outside, with a soft edge `width` pixels wide."""
    return np.clip(edge_dist / width + 0.5, 0, 1)


def to_image(rgb, alpha):
    arr = np.dstack([np.clip(rgb, 0, 255), np.clip(alpha, 0, 1) * 255]).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def glow(img, radius, strength):
    """Soft halo of the image's own colours behind it."""
    halo = img.filter(ImageFilter.GaussianBlur(radius))
    a = np.asarray(halo, float)
    a[..., 3] *= strength
    return Image.alpha_composite(Image.fromarray(a.astype(np.uint8), "RGBA"), img)


# ---------------------------------------------------------------- one cartridge ----

def cartridge(length_px=900, thickness_px=240):
    """A rifle round lying horizontally, tip to the right. Returns an RGBA image."""
    w, h = length_px * SS, int(thickness_px * 1.4) * SS
    ys, xs = np.mgrid[0:h, 0:w].astype(float)
    u = xs / w * 2.3 - 1.0          # -1.0 (base) .. 1.3 (tip) in cartridge units
    v = (ys - h / 2) / (w / 2.3)    # same scale, 0 on the axis
    unit = w / 2.3                  # pixels per cartridge unit

    # Half-width profile: rim, case, shoulder, neck, bullet with a pointed ogive.
    r = np.zeros_like(u)
    r[(u >= -1.0) & (u < -0.93)] = 0.225                      # rim
    r[(u >= -0.93) & (u < -0.86)] = 0.17                      # extractor groove
    case = (u >= -0.86) & (u < 0.50)
    r[case] = 0.20 - 0.02 * (u[case] + 0.86) / 1.36           # slight taper
    sh = (u >= 0.50) & (u < 0.72)
    r[sh] = 0.18 - 0.07 * (u[sh] - 0.50) / 0.22               # shoulder
    bu = (u >= 0.72) & (u <= 1.30)
    t = (u[bu] - 0.72) / 0.58
    r[bu] = 0.11 * np.sqrt(np.clip(1 - t ** 1.7, 0, 1)) + 0.012  # ogive

    inside_dist = (r - np.abs(v)) * unit      # pixels inside the outline (negative outside)
    mask = smooth(inside_dist, 1.2 * SS)
    mask[(u < -1.0) | (u > 1.30)] = 0

    # Cylinder shading: n runs -1 (top edge) .. 1 (bottom edge) across the part.
    n = np.clip(v / np.maximum(r, 1e-6), -1, 1)
    shade = 0.55 + 0.45 * np.sqrt(np.clip(1 - n ** 2, 0, 1))
    rgb = DARK[None, None, :] * shade[..., None] * 1.0
    rgb = np.broadcast_to(rgb, (h, w, 3)).copy()

    # Gradient: a glowing band round the case, and the whole bullet.
    band = (u > -0.45) & (u < -0.05)
    grad_t = np.clip((u + 0.45) / 0.4, 0, 1)
    gcol = gradient(grad_t) * (0.45 + 0.55 * np.sqrt(np.clip(1 - n ** 2, 0, 1)))[..., None]
    rgb[band] = gcol[band]
    bullet = u >= 0.72
    bgrad = gradient((u - 0.72) / 0.58)
    rgb[bullet] = (bgrad * (0.55 + 0.45 * np.sqrt(np.clip(1 - n ** 2, 0, 1)))[..., None])[bullet]

    # Silver edges: outline, rim and groove edges, and a thin specular line along the top.
    edge = np.clip(1 - np.abs(inside_dist - 5 * SS) / (5.0 * SS), 0, 1)
    edge *= (inside_dist > 0)
    silver = SILVER[None, None, :] * (0.7 + 0.3 * (1 - np.abs(n)))[..., None]
    rgb = rgb * (1 - edge[..., None]) + silver * edge[..., None]
    for x0 in (-0.93, 0.50, 0.72):  # rings between the sections
        ring = np.clip(1 - np.abs(u - x0) * unit / (3.5 * SS), 0, 1) * (mask > 0)
        rgb = rgb * (1 - ring[..., None]) + SILVER * ring[..., None]
    spec = np.clip(1 - np.abs(n + 0.62) / 0.07, 0, 1) * (u > -0.9) * (u < 0.48) * mask
    rgb = rgb + 90 * spec[..., None]

    img = to_image(rgb, mask).resize((w // SS, h // SS), Image.LANCZOS)
    return img


def place(canvas, sprite, centre, angle_deg, scale=1.0):
    sprite = sprite.rotate(angle_deg, resample=Image.BICUBIC, expand=True)
    if scale != 1.0:
        sprite = sprite.resize((int(sprite.width * scale), int(sprite.height * scale)), Image.LANCZOS)
    x = int(centre[0] - sprite.width / 2)
    y = int(centre[1] - sprite.height / 2)
    canvas.alpha_composite(sprite, (x, y))


def backdrop(size, tint=True):
    """Dark inventory-style tile with a faint gradient corner and a silver frame."""
    ys, xs = np.mgrid[0:size, 0:size].astype(float)
    base = np.broadcast_to(np.array([30, 31, 36], float), (size, size, 3)).copy()
    if tint:
        d = np.sqrt((xs - size * 0.85) ** 2 + (ys - size * 0.9) ** 2) / size
        k = np.clip(1 - d * 1.5, 0, 1) ** 2 * 0.35
        base += (gradient(xs / size) * k[..., None]) * 0.6
    img = to_image(base, np.ones((size, size)))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, size - 1, size - 1], outline=(150, 156, 166, 255), width=max(2, size // 128))
    return img


# ---------------------------------------------------------------- variants ----

def variant_round():
    canvas = backdrop(S)
    place(canvas, glow(cartridge(), 22, 0.9), (S / 2, S / 2), 45)
    return canvas


def variant_stack():
    canvas = backdrop(S)
    c = glow(cartridge(760, 205), 18, 0.8)
    for angle, dx, dy in ((62, -90, 40), (45, 0, 0), (28, 90, -30)):
        place(canvas, c, (S / 2 + dx, S / 2 + dy), angle)
    return canvas


def font(size):
    for name in ("bahnschrift.ttf", "impact.ttf", "arialbd.ttf"):
        try:
            return ImageFont.truetype(os.path.join(r"C:\Windows\Fonts", name), size)
        except OSError:
            continue
    return ImageFont.load_default()


def gradient_text(text, size, width, height):
    mask = Image.new("L", (width, height), 0)
    ImageDraw.Draw(mask).text((width / 2, height / 2), text, font=font(size), fill=255, anchor="mm")
    m = np.asarray(mask, float) / 255
    xs = np.mgrid[0:height, 0:width][1] / width
    return to_image(gradient(xs), m)


def variant_box():
    canvas = backdrop(S, tint=False)
    # Box body: dark with a bevelled silver edge.
    box = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(box)
    x0, y0, x1, y1 = 120, 250, 904, 774
    d.rounded_rectangle([x0, y0, x1, y1], 44, fill=(16, 16, 22, 255), outline=(214, 220, 230, 255), width=10)
    d.rounded_rectangle([x0 + 22, y0 + 22, x1 - 22, y1 - 22], 30, outline=(92, 96, 108, 255), width=3)
    # Gradient band across the lower part of the face.
    ys, xs = np.mgrid[0:S, 0:S].astype(float)
    band = ((ys > 600) & (ys < 700) & (xs > x0 + 40) & (xs < x1 - 40)).astype(float)
    box.alpha_composite(to_image(gradient((xs - x0) / (x1 - x0)), band))
    d.rectangle([x0 + 40, 596, x1 - 40, 600], fill=(214, 220, 230, 255))
    d.rectangle([x0 + 40, 700, x1 - 40, 704], fill=(214, 220, 230, 255))
    box = glow(box, 16, 0.5)
    canvas.alpha_composite(box)
    canvas.alpha_composite(gradient_text("BOSS", 240, S, 360), (0, 195))
    d = ImageDraw.Draw(canvas)
    d.text((S / 2, 535), "7.62", font=font(100), fill=(214, 220, 230, 255), anchor="mm")
    return canvas


def variant_flat():
    """A simpler, high contrast look: dark round, silver outline, flat gradient band."""
    canvas = backdrop(S, tint=False)
    place(canvas, cartridge(940, 250), (S / 2, S / 2), 45)
    return canvas


def sheet(variants):
    """The images at the size they would really be in the inventory (63 px per cell), and enlarged."""
    cell = 63
    pad = 24
    names = list(variants)
    w = pad + len(names) * (cell * 4 + pad)
    img = Image.new("RGBA", (w, cell * 4 + cell + pad * 3), (12, 12, 15, 255))
    d = ImageDraw.Draw(img)
    for i, name in enumerate(names):
        x = pad + i * (cell * 4 + pad)
        small = variants[name].resize((cell, cell), Image.LANCZOS)
        img.alpha_composite(small, (x, pad))
        big = small.resize((cell * 4, cell * 4), Image.NEAREST)
        img.alpha_composite(big, (x, pad * 2 + cell))
        d.text((x + cell + 10, pad + 20), name, fill=(214, 220, 230, 255), font=font(14))
    return img


def main():
    variants = {
        "boss-round": variant_round(),
        "boss-stack": variant_stack(),
        "boss-box": variant_box(),
        "boss-flat": variant_flat(),
    }
    for name, img in variants.items():
        img.save(os.path.join(OUT, name + ".png"))
        print("wrote", name + ".png")
    sheet(variants).save(os.path.join(OUT, "boss-size-check.png"))
    print("wrote boss-size-check.png")


if __name__ == "__main__":
    main()
