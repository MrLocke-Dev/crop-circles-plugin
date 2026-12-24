# The shop layer: drawn over Rust's own shop screen (vending machines and the Outpost / Bandit Camp shops), like the
# cupboard panel. Rust's panel is 570x709 at 1249,206 on its 1920x1080 inventory screen; its rows are 80 tall, every 83,
# from y 123 in the panel; each row's - / amount / + / BUY start at x 292. Our pieces (at 2x), 6 wider than Rust's panel
# all round, cover everything that isn't a button:
#   shop_ov_top.png   582x123  the header (Rust's title and column names), rounded top, leaves top-right
#   shop_ov_l / _r    12x8     the edges beside the rows (stretched)
#   shop_ov_fill.png  582x8    the empty space under the last row (stretched)
#   shop_ov_foot.png  582x24   the bottom, rounded, a leaf in each corner
#   shop_ov_row.png   280x80   our card over the left of each row (the item and its price); its right side meets Rust's buttons
import cairocffi as cairo, os, math
from PIL import Image, ImageDraw
import numpy as np
D = os.path.join(os.path.dirname(__file__), '..', 'images')
for old in ['shop_top.png', 'shop_mid.png', 'shop_foot.png', 'shop_offer.png', 'shop_slot.png']:
    if os.path.exists(os.path.join(D, old)): os.remove(os.path.join(D, old))
def rgb(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2); c.close_path()
leaf_src = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')

# one tall panel (582 x 721 at 1x), then cut into pieces
W, H, R = 582 * 2, 721 * 2, 32
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, R); rgb(c, 0x35303D); c.fill(); rr(c, 4, 4, W - 8, H - 8, R - 4); rgb(c, 0x14111A); c.fill()
s.write_to_png('/tmp/shop_ov.png'); full = Image.open('/tmp/shop_ov.png').convert('RGBA')
glow = Image.new('RGBA', full.size, (0, 0, 0, 0))
for x, y, sz, rot, a in [(512, -16, 84, 200, .20), (300, 8, 50, 20, .07), (-20, 664, 76, 15, .20), (526, 664, 76, -15, .20)]:
    m = leaf_src.split()[3].resize((sz * 2, sz * 2), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True).point(lambda v: int(v * a))
    t = Image.new('RGBA', m.size, (155, 227, 58, 255)); t.putalpha(m)
    glow.alpha_composite(t, (x * 2 - (m.size[0] - sz * 2) // 2, y * 2 - (m.size[1] - sz * 2) // 2))
inner = Image.new('L', full.size, 0); ImageDraw.Draw(inner).rounded_rectangle([4, 4, W - 5, H - 5], radius=R - 4, fill=255)
glow.putalpha(Image.fromarray(np.minimum(np.array(glow.split()[3]), np.array(inner)))); full.alpha_composite(glow)
ImageDraw.Draw(full).rectangle([4, 122 * 2 - 2, W - 5, 122 * 2 - 1], fill=(0x35, 0x30, 0x3D, 255))   # a line under the header
crop = lambda box: full.crop(tuple(v * 2 for v in box))
crop((0, 0, 582, 123)).save(os.path.join(D, 'shop_ov_top.png'))
crop((0, 300, 12, 304)).save(os.path.join(D, 'shop_ov_l.png'))
crop((570, 300, 582, 304)).save(os.path.join(D, 'shop_ov_r.png'))
crop((0, 300, 582, 304)).save(os.path.join(D, 'shop_ov_fill.png'))
crop((0, 697, 582, 721)).save(os.path.join(D, 'shop_ov_foot.png'))

# the card over the left of a row: rounded on the left, square on the right where Rust's buttons begin
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, 560, 160); c = cairo.Context(s)
rr(c, 0, 0, 600, 160, 16); rgb(c, 0x35303D); c.fill(); rr(c, 2, 2, 600, 156, 14); rgb(c, 0x201B29); c.fill()
s.write_to_png(os.path.join(D, 'shop_ov_row.png'))
print('ok')
