#!/usr/bin/env python3
"""Draws the app icon and writes it as a Windows .ico file. Uses only the Python standard library.

The icon: a green four-armed star with curved arms on a black rounded square,
with a blurred outline in repeating RGB colors.
The script also draws the two bitmaps of the installer dialogs.

Usage: make_icon.py OUTPUT.ico [PREVIEW.png] [DIALOG.bmp BANNER.bmp]
"""
import math
import os
import struct
import sys
import zlib

GREEN = (0x44, 0xD6, 0x2C)
SIZES = [16, 24, 32, 48, 64, 256]

# Geometry in units: the icon spans -1..1 on each axis.
SQUARE_HALF = 0.80
SQUARE_RADIUS = 0.28
GLOW_HALF = 0.84
GLOW_SIGMA = 0.055
HUE_REPEATS = 4
ARM_COUNT = 4
ARM_LENGTH = 0.66
ARM_WIDTH = 0.34
ARM_BEND = 1.15
HUB_RADIUS = 0.19
AXLE_RADIUS = 0.055


def rounded_rect_distance(x: float, y: float, half: float, radius: float) -> float:
    """Gives the signed distance to a rounded square: negative inside."""
    qx = abs(x) - (half - radius)
    qy = abs(y) - (half - radius)
    outside = math.hypot(max(qx, 0.0), max(qy, 0.0))
    inside = min(max(qx, qy), 0.0)
    return outside + inside - radius


def hue_to_rgb(hue: float) -> tuple[float, float, float]:
    h = (hue % 1.0) * 6.0
    x = 1.0 - abs(h % 2.0 - 1.0)
    return [(1, x, 0), (x, 1, 0), (0, 1, x), (0, x, 1), (x, 0, 1), (1, 0, x)][int(h) % 6]


def in_star(x: float, y: float) -> bool:
    r = math.hypot(x, y)
    if r < AXLE_RADIUS:
        return False
    if r < HUB_RADIUS:
        return True
    if r >= ARM_LENGTH:
        return False
    phi = math.atan2(y, x)
    t = r / ARM_LENGTH
    half_width = ARM_WIDTH * (1.0 - t) ** 0.85 * 0.5 + 0.004
    for k in range(ARM_COUNT):
        centre = k * 2.0 * math.pi / ARM_COUNT + ARM_BEND * t ** 1.4
        delta = (phi - centre + math.pi) % (2.0 * math.pi) - math.pi
        if abs(delta) * r < half_width:
            return True
    return False


def sample(x: float, y: float) -> tuple[float, float, float, float]:
    """Gives the premultiplied color (r, g, b, a) at one point, each 0..1."""
    # Glow: a blurred line on the outline, its hue repeats around the square.
    d = rounded_rect_distance(x, y, GLOW_HALF, SQUARE_RADIUS + GLOW_HALF - SQUARE_HALF)
    glow = math.exp(-((d / GLOW_SIGMA) ** 2))
    hr, hg, hb = hue_to_rgb(math.atan2(y, x) / (2.0 * math.pi) * HUE_REPEATS)
    r, g, b, a = hr * glow, hg * glow, hb * glow, glow
    if rounded_rect_distance(x, y, SQUARE_HALF, SQUARE_RADIUS) < 0.0:
        if in_star(x, y):
            r, g, b = (c / 255.0 for c in GREEN)
        else:
            r, g, b = 0.0, 0.0, 0.0
        a = 1.0
    return r, g, b, a


def render(size: int) -> bytes:
    """Gives the RGBA pixels, top row first."""
    sub = 4 if size >= 128 else 8
    out = bytearray()
    for py in range(size):
        for px in range(size):
            acc = [0.0, 0.0, 0.0, 0.0]
            for sy in range(sub):
                for sx in range(sub):
                    x = ((px + (sx + 0.5) / sub) / size) * 2.0 - 1.0
                    y = ((py + (sy + 0.5) / sub) / size) * 2.0 - 1.0
                    for i, v in enumerate(sample(x, y)):
                        acc[i] += v
            n = sub * sub
            a = acc[3] / n
            if a <= 0.0:
                out += b"\0\0\0\0"
                continue
            out += bytes(min(255, round(acc[i] / n / a * 255)) for i in range(3)) + bytes([min(255, round(a * 255))])
    return bytes(out)


def png(size: int, rgba: bytes) -> bytes:
    def chunk(kind: bytes, data: bytes) -> bytes:
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    rows = b"".join(b"\0" + rgba[y * size * 4:(y + 1) * size * 4] for y in range(size))
    header = struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b"")


def dib(size: int, rgba: bytes) -> bytes:
    """Gives a 32-bit BMP icon image: BGRA rows bottom-up, then an empty AND mask."""
    header = struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    pixels = bytearray()
    for y in reversed(range(size)):
        for x in range(size):
            r, g, b, a = rgba[(y * size + x) * 4:(y * size + x) * 4 + 4]
            pixels += bytes([b, g, r, a])
    mask_row = ((size + 31) // 32) * 4
    return header + bytes(pixels) + bytes(mask_row * size)


def bmp(width: int, height: int, rgb: bytearray) -> bytes:
    """Gives a 24-bit BMP file. rgb has the rows top first."""
    row = (width * 3 + 3) // 4 * 4
    pixels = bytearray()
    for y in reversed(range(height)):
        line = bytearray()
        for x in range(width):
            r, g, b = rgb[(y * width + x) * 3:(y * width + x) * 3 + 3]
            line += bytes([b, g, r])
        pixels += line + bytes(row - len(line))
    header = struct.pack("<2sIHHI", b"BM", 54 + len(pixels), 0, 0, 54)
    info = struct.pack("<IiiHHIIiiII", 40, width, height, 1, 24, 0, len(pixels), 2835, 2835, 0, 0)
    return header + info + bytes(pixels)


def canvas(width: int, height: int, color: tuple[int, int, int]) -> bytearray:
    return bytearray(bytes(color) * (width * height))


def paste(target: bytearray, width: int, left: int, top: int, size: int) -> None:
    """Draws the icon over the canvas, with its alpha."""
    rgba = render(size)
    for y in range(size):
        for x in range(size):
            r, g, b, a = rgba[(y * size + x) * 4:(y * size + x) * 4 + 4]
            i = ((top + y) * width + left + x) * 3
            for c, v in enumerate((r, g, b)):
                target[i + c] = (v * a + target[i + c] * (255 - a)) // 255


def installer_bitmaps() -> tuple[bytes, bytes]:
    """Gives the dialog bitmap (493 x 312) and the banner bitmap (493 x 58) of the WiX installer."""
    dialog = canvas(493, 312, (255, 255, 255))
    for y in range(312):
        for x in range(164):
            i = (y * 493 + x) * 3
            dialog[i:i + 3] = bytes((12, 12, 12))
    paste(dialog, 493, 18, 60, 128)
    banner = canvas(493, 58, (255, 255, 255))
    paste(banner, 493, 493 - 56, 3, 52)
    return bmp(493, 312, dialog), bmp(493, 58, banner)


def main() -> None:
    images = []
    preview = b""
    for size in SIZES:
        rgba = render(size)
        if size == 256:
            preview = png(size, rgba)
            images.append((size, preview))
        else:
            images.append((size, dib(size, rgba)))
    offset = 6 + 16 * len(images)
    directory = struct.pack("<HHH", 0, 1, len(images))
    data = b""
    for size, image in images:
        directory += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(image), offset + len(data))
        data += image
    os.makedirs(os.path.dirname(os.path.abspath(sys.argv[1])), exist_ok=True)
    with open(sys.argv[1], "wb") as f:
        f.write(directory + data)
    if len(sys.argv) > 2:
        with open(sys.argv[2], "wb") as f:
            f.write(preview)
    if len(sys.argv) > 4:
        dialog, banner = installer_bitmaps()
        with open(sys.argv[3], "wb") as f:
            f.write(dialog)
        with open(sys.argv[4], "wb") as f:
            f.write(banner)


if __name__ == "__main__":
    main()
