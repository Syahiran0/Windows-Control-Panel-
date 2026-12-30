"""Draws the logo: three glowing faders on black. Needs Pillow."""
from pathlib import Path
import io, struct
from PIL import Image, ImageDraw, ImageChops
HERE = Path(__file__).resolve().parent
STOPS = [(0, (84, 118, 255)), (.38, (255, 112, 146)), (.72, (255, 190, 92)), (1, (214, 250, 232))]

def ramp(t):
    t = max(0, min(1, t))
    for (a, c), (b, d) in zip(STOPS, STOPS[1:]):
        if t <= b: return tuple(round(x + (y - x) * (t - a) / (b - a)) for x, y in zip(c, d))

def art(n, square=False):
    k = 4 if n > 64 else 8; N = n * k; u = N / 100
    im = Image.new("RGB", (N, N), (0, 0, 0)); d = ImageDraw.Draw(im)
    small = n <= 32; w, gap = (19, 6) if small else (16, 8); x = 50 - (3 * w + 2 * gap) / 2; top, bot = (17, 83) if small else (21, 79)
    grad = Image.new("RGB", (100, 100)); grad.putdata([ramp((78 - y) / 60 + (px - 35) * .003) for y in range(100) for px in range(100)]); grad = grad.resize((N, N), Image.BICUBIC)
    for level, glow in ((.80, 1), (.42, .8), (.62, .55)):
        box = [x * u, top * u, (x + w) * u, bot * u]; r = w * u * .5
        d.rounded_rectangle(box, r, fill=(38, 40, 45))
        track = Image.new("L", (N, N), 0); ImageDraw.Draw(track).rounded_rectangle(box, r, fill=round(255 * glow))
        y = bot - (bot - top) * level
        fill = Image.new("L", (N, N), 0); ImageDraw.Draw(fill).rounded_rectangle([box[0], y * u, box[2], (bot + 20) * u], r * .55, fill=255)
        im.paste(grad, (0, 0), ImageChops.multiply(track, fill)); d = ImageDraw.Draw(im)
        if not small: d.rounded_rectangle([(x + w * .28) * u, (y + 4.6) * u, (x + w * .72) * u, (y + 6.8) * u], 1.1 * u, fill=(20, 20, 24))
        x += w + gap
    im = im.convert("RGBA")
    if not square:
        m = Image.new("L", (N, N), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, N - 1, N - 1], 23 * u, fill=255); im.putalpha(m)
    return im.resize((n, n), Image.LANCZOS)

def frame(n):
    im = art(n)
    if n == 256:
        b = io.BytesIO(); im.save(b, "PNG"); return b.getvalue()
    f = im.transpose(Image.FLIP_TOP_BOTTOM); r, g, bl, a = f.split(); row = (n + 31) // 32 * 4
    mask = b"".join(bytes(sum((a.getpixel((x * 8 + k, y)) == 0) << (7 - k) for k in range(8) if x * 8 + k < n) for x in range(row)) for y in range(n))
    px = Image.merge("RGBA", (bl, g, r, a)).tobytes()
    return struct.pack("<IiiHHIIiiII", 40, n, n * 2, 1, 32, 0, len(px) + len(mask), 0, 0, 0, 0) + px + mask

if __name__ == "__main__":
    art(180, True).convert("RGB").save(HERE / "icon.png"); art(512).save(HERE / "logo.png")
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]; frames = [frame(n) for n in sizes]
    at = 6 + 16 * len(sizes); out = struct.pack("<3H", 0, 1, len(sizes))
    for n, f in zip(sizes, frames):
        out += struct.pack("<4B2H2I", n % 256, n % 256, 0, 0, 1, 32, len(f), at); at += len(f)
    (HERE / "app.ico").write_bytes(out + b"".join(frames))
