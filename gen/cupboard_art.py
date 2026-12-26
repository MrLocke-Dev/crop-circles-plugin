# The cupboard panel (Auto Upgrade + Raid Protection) at 2x: solid rounded surfaces in the plugin's theme, only the
# rounded corners see-through. Sizes are on Rust's 1920x1080 inventory layout (the panel is 574 wide).
#   au_card.png      134x170  a grade card (#201B29, #35303D edge)
#   au_row.png       554x40   the upkeep row
#   au_prot.png      554x98   the raid protection card
#   au_btn.png       114x30   green button          au_btn_off.png  grey (busy / not enough / done)
#   au_btn_stop.png  114x30   dark red (STOP)
#   au_buy.png       170x34   the green BUY button  au_buy_off.png  grey
#   au_sq.png        28x28    the - and + buttons   au_days.png     106x28 the days box
#   au_chip_ok.png   144x28   PROTECTED / ON        au_chip_bad.png DECAYING / OFF
#   au_shield.png    40x40    green shield with a leaf
import cairocffi as cairo, os, math
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2); c.close_path()
def rgb(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
def surface(name, w, h, r, fill, edge=None):
    W, H, R = w * 2, h * 2, r * 2
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
    if edge is not None:
        rr(c, 0, 0, W, H, R); rgb(c, edge); c.fill(); rr(c, 2, 2, W - 4, H - 4, R - 2); rgb(c, fill); c.fill()
    else:
        rr(c, 0, 0, W, H, R); rgb(c, fill); c.fill()
    s.write_to_png(os.path.join(D, name))
surface('au_card.png', 134, 170, 10, 0x201B29, 0x35303D)
surface('au_row.png', 554, 40, 10, 0x201B29, 0x35303D)
surface('au_prot.png', 554, 98, 10, 0x201B29, 0x35303D)
surface('au_btn.png', 114, 30, 8, 0x9BE33A)
surface('au_btn_off.png', 114, 30, 8, 0x2A2433, 0x35303D)
surface('au_btn_stop.png', 114, 30, 8, 0x4A2230, 0x6A3040)
surface('au_buy.png', 170, 34, 8, 0x9BE33A)
surface('au_buy_off.png', 170, 34, 8, 0x2A2433, 0x35303D)
surface('au_sq.png', 28, 28, 7, 0x2A2433, 0x35303D)
surface('au_days.png', 106, 28, 7, 0x14111A, 0x35303D)
surface('au_chip_ok.png', 144, 28, 14, 0x22331A)
surface('au_chip_bad.png', 144, 28, 14, 0x3A1C26)
# the base skins panel's wide buttons (PAPER, REMOVE, STOP)
surface('sk_card.png', 134, 164, 10, 0x201B29, 0x35303D)     # a skin in the base skins list
surface('sk_pop.png', 470, 430, 14, 0x1A1622, 0x4A4255)      # the smaller panel a skin opens (solid, a lighter edge)
surface('sk_place_w.png', 211, 40, 8, 0x2A2433, 0x35303D)    # its WHERE toggles: off
surface('sk_place_w_on.png', 211, 40, 8, 0x22331A, 0x9BE33A) # and on
surface('au_btn_w.png', 160, 30, 8, 0x9BE33A)
surface('au_btn_w_off.png', 160, 30, 8, 0x2A2433, 0x35303D)
surface('au_btn_w_stop.png', 160, 30, 8, 0x4A2230, 0x6A3040)
# the shield: green outline, a leaf inside
S = 80; s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(6); rgb(c, 0x9BE33A)
c.move_to(40, 6); c.curve_to(52, 13, 62, 15, 70, 15); c.curve_to(70, 46, 60, 64, 40, 74); c.curve_to(20, 64, 10, 46, 10, 15)
c.curve_to(18, 15, 28, 13, 40, 6); c.close_path(); c.stroke()
c.move_to(40, 24); c.curve_to(54, 34, 54, 50, 40, 58); c.curve_to(26, 50, 26, 34, 40, 24); c.close_path(); c.fill()
c.set_line_width(3); rgb(c, 0x201B29); c.move_to(40, 30); c.line_to(40, 56); c.stroke()
s.write_to_png(os.path.join(D, 'au_shield.png'))
print('ok')
# The panel's frame: one rounded panel (586x828, 6 bigger than the panel all round, 16 corners, 2 #35303D edge, #14111A
# fill), cut into four pieces round Rust's cupboard slots so none of them lies over a slot (pictures block dragging):
#   au_frame_top.png 586x445, au_frame_bot.png 586x17, au_frame_l.png / au_frame_r.png 17x366
from PIL import Image, ImageDraw
W, H = 586 * 2, 828 * 2
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, 32); rgb(c, 0x35303D); c.fill(); rr(c, 4, 4, W - 8, H - 8, 28); rgb(c, 0x14111A); c.fill()
s.write_to_png('/tmp/au_frame.png'); f = Image.open('/tmp/au_frame.png').convert('RGBA')
# faint weed leaves on the panel, like the welcome panel: a few scattered, brighter clusters in the corners. They're
# blended onto the solid fill (still no see-through), then the rounded edge is drawn again over them.
leaf_src = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')
LEAVES = [   # x, y, size, turn, strength (1x, on the 586x828 frame): just a few, in three corners
    (522, -18, 92, 200, .20), (296, 6, 60, 20, .08),
    (-18, 752, 96, 15, .22), (510, 752, 96, -15, .22)]
glow = Image.new('RGBA', f.size, (0, 0, 0, 0))
for x, y, sz, rot, a in LEAVES:
    m = leaf_src.split()[3].resize((sz * 2, sz * 2), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    m = m.point(lambda v: int(v * a))
    t = Image.new('RGBA', m.size, (155, 227, 58, 255)); t.putalpha(m)
    glow.alpha_composite(t, (x * 2 - (m.size[0] - sz * 2) // 2, y * 2 - (m.size[1] - sz * 2) // 2))
inner = Image.new('L', f.size, 0); ImageDraw.Draw(inner).rounded_rectangle([4, 4, W - 5, H - 5], radius=28, fill=255)
glow.putalpha(Image.fromarray(__import__('numpy').minimum(__import__('numpy').array(glow.split()[3]), __import__('numpy').array(inner))))
f.alpha_composite(glow)
for name, box in {'au_frame_top.png': (0, 0, 586, 445), 'au_frame_bot.png': (0, 811, 586, 828),
                  'au_frame_l.png': (0, 445, 17, 811), 'au_frame_r.png': (569, 445, 586, 811)}.items():
    f.crop(tuple(v * 2 for v in box)).save(os.path.join(D, name))
print('frame ok')
# The skin box (/skin) uses the same panel whole (it isn't over Rust's slots, so nothing is cut out of it), and slot tiles:
#   sb_frame.png 586x828   sb_tile.png 87x87 (#201B29, #35303D edge)   sb_tile_on.png 87x87 (the picked one: green edge)
f.save(os.path.join(D, 'sb_frame.png'))
surface('sb_tile.png', 87, 87, 8, 0x201B29, 0x35303D)
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, 87 * 2, 87 * 2); c = cairo.Context(s)
rr(c, 0, 0, 174, 174, 16); rgb(c, 0x9BE33A); c.fill(); rr(c, 5, 5, 164, 164, 12); rgb(c, 0x22331A); c.fill()
s.write_to_png('/tmp/sb_on.png'); Image.open('/tmp/sb_on.png').resize((87, 87), Image.LANCZOS).save(os.path.join(D, 'sb_tile_on.png'))
print('skin box ok')
