# The Dealer PC's taskbar search and app menu (like Windows), at 2x. Solid surfaces, only rounded corners clear.
#   pc_search.png          160x28   the taskbar's search bar (with the magnifier)   pc_search_on.png  while typing
#   pc_menu_top / _mid / _foot  202 wide (logo + search bar): the pop-up's top cap (16), stretching middle (8) and foot (44)
#   pc_power.png           32x32    the power button (Shut down)
import cairocffi as cairo, os, math
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rgb(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2); c.close_path()
def glass(c, cx, cy, col):   # a magnifier, 2x units
    c.set_line_width(3.2); rgb(c, col); c.arc(cx - 3, cy - 3, 9, 0, 2 * math.pi); c.stroke()
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.move_to(cx + 4, cy + 4); c.line_to(cx + 11, cy + 11); c.stroke()
def pill(name, w, h, fill, edge, mag_x):
    W, H = w * 2, h * 2
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
    rr(c, 0, 0, W, H, H / 2); rgb(c, edge); c.fill(); rr(c, 2, 2, W - 4, H - 4, H / 2 - 2); rgb(c, fill); c.fill()
    glass(c, mag_x * 2, H / 2, 0xA99FB8)
    s.write_to_png(os.path.join(D, name))
pill('pc_search.png', 160, 28, 0x2A2433, 0x35303D, 16)
pill('pc_search_on.png', 160, 28, 0x2A2433, 0x9BE33A, 16)   # while typing

# the pop-up, in three pieces so it can be as tall as what's in it without stretching its corners:
# a top cap, a middle that stretches, and the foot (your name and the power button) under a line
W = 404   # 202 wide: the logo and the search bar together
def piece(name, h, top, bottom, fill):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, h); c = cairo.Context(s)
    R = 24; y0 = 0 if top else -R * 2; y1 = h if bottom else h + R * 2
    rr(c, 0, y0, W, y1 - y0, R); rgb(c, 0x35303D); c.fill()
    rr(c, 2, y0 + 2, W - 4, y1 - y0 - 4, R - 2); rgb(c, fill); c.fill()
    if not top and bottom: c.rectangle(2, 0, W - 4, 2); rgb(c, 0x35303D); c.fill()   # the line over the foot
    s.write_to_png(os.path.join(D, name))
piece('pc_menu_top.png', 32, True, False, 0x201B29)
piece('pc_menu_mid.png', 16, False, False, 0x201B29)
piece('pc_menu_foot.png', 88, False, True, 0x1A1622)

S = 64
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.set_line_width(5); c.set_line_cap(cairo.LINE_CAP_ROUND); rgb(c, 0xF3EFFA)
c.arc(32, 34, 17, -math.pi / 2 + 0.75, 3 * math.pi / 2 - 0.75); c.stroke()
c.move_to(32, 10); c.line_to(32, 32); c.stroke()
s.write_to_png(os.path.join(D, 'pc_power.png'))
print('ok')

# Small copies, shrunk smoothly here: Rust shrinks pictures without smoothing, so a big picture drawn small looks jagged.
#   pc_logo_small.png  48x48  the taskbar's logo (drawn 24)     pc_avatar_small.png  52x52  the pop-up's picture (drawn 26)
from PIL import Image
Image.open(os.path.join(D, 'logo.png')).convert('RGBA').resize((48, 48), Image.LANCZOS).save(os.path.join(D, 'pc_logo_small.png'))
Image.open(os.path.join(D, 'pc_avatar.png')).convert('RGBA').resize((52, 52), Image.LANCZOS).save(os.path.join(D, 'pc_avatar_small.png'))
