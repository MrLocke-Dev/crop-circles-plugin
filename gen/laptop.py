# Draws images/laptop.png (dealer laptop frame, 1000x600 UI units at 1.5x) and images/stock_row.png (784x38 at 2x).
# Every surface is solid; only the outside of the rounded shapes is transparent.
from PIL import Image, ImageDraw
import os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 1.5; SS = 4  # output scale, supersample

def rr(draw, box, r, fill, k):
    draw.rounded_rectangle([v * k for v in box], radius=r * k, fill=fill)

W, H = 1000, 600
k = S * SS
im = Image.new('RGBA', (int(W * k), int(H * k)), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
# base (keyboard deck seen edge-on) with a thumb notch
# (everything stays 4 units in from the edges: Rust repeats a picture's edge pixels, so an opaque bottom row
#  showed up as a thin line along the top)
rr(d, (4, 566, 996, 596), 14, (70, 64, 80, 255), k)
rr(d, (6, 568, 994, 594), 12, (44, 39, 51, 255), k)
rr(d, (420, 566, 580, 578), 6, (30, 26, 36, 255), k)
# lid: outline then body
rr(d, (40, 4, 960, 572), 26, (70, 64, 80, 255), k)
rr(d, (42, 6, 958, 570), 24, (24, 21, 29, 255), k)
# camera dot
d.ellipse([v * k for v in (496, 9, 504, 17)], fill=(52, 47, 60, 255))
im = im.resize((int(W * S), int(H * S)), Image.LANCZOS)
# screen: the welcome panel's own background, inside its green border
fr = Image.open(os.path.join(D, 'frame.png')).convert('RGBA')
u = fr.width / 1040  # pixels per UI unit in frame.png
# the part between its header line and footer line, so the laptop screen has no stray lines or green edge
fr = fr.crop((int(20 * u), int(92 * u), int(1020 * u), int(540 * u))).resize((int(880 * S), int(520 * S)), Image.LANCZOS)
mask = Image.new('L', (int(880 * S * SS), int(520 * S * SS)), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, mask.width - 1, mask.height - 1], radius=int(10 * S * SS), fill=255)
mask = mask.resize(fr.size, Image.LANCZOS)
im.paste(fr.convert('RGB'), (int(60 * S), int(20 * S)), mask)
# title bar strip at the top of the screen
bar = Image.new('RGB', (int(880 * S), int(32 * S)), (20, 17, 25))
bm = mask.crop((0, 0, bar.width, bar.height))
im.paste(bar, (int(60 * S), int(20 * S)), bm)
line = Image.new('RGB', (int(880 * S), max(1, int(S))), (53, 48, 61))
im.paste(line, (int(60 * S), int(52 * S)))
im.save(os.path.join(D, 'laptop.png'))

# stock row: 9-slice of the sell bar so the corners stay round
src = Image.open(os.path.join(D, 'sell_bar.png')).convert('RGBA')
c = 24
w, h = 1568, 76
row = Image.new('RGBA', (w, h))
sw, sh = src.size
parts = [((0, 0, c, c), (0, 0, c, c)), ((sw - c, 0, sw, c), (w - c, 0, w, c)), ((0, sh - c, c, sh), (0, h - c, c, h)), ((sw - c, sh - c, sw, sh), (w - c, h - c, w, h)),
         ((c, 0, sw - c, c), (c, 0, w - c, c)), ((c, sh - c, sw - c, sh), (c, h - c, w - c, h)), ((0, c, c, sh - c), (0, c, c, h - c)), ((sw - c, c, sw, sh - c), (w - c, c, w, h - c)),
         ((c, c, sw - c, sh - c), (c, c, w - c, h - c))]
for s_, t in parts:
    row.paste(src.crop(s_).resize((t[2] - t[0], t[3] - t[1]), Image.NEAREST), (t[0], t[1]))
row.save(os.path.join(D, 'stock_row.png'))
