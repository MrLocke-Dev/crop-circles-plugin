# The Dealer PC's taskbar search and app menu (like Windows), at 2x. Solid surfaces, only rounded corners clear.
#   pc_search.png          160x28   the taskbar's search bar (with the magnifier)
#   pc_menu.png            420x440  the app menu: #201B29 with a #35303D edge, a darker strip at the bottom for your name
#   pc_menu_search.png     380x36   the menu's search box     pc_menu_search_on.png  the same while typing (green edge)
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
pill('pc_menu_search.png', 380, 36, 0x14111A, 0x35303D, 20)
pill('pc_menu_search_on.png', 380, 36, 0x14111A, 0x9BE33A, 20)

W, H = 840, 880
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, 24); rgb(c, 0x35303D); c.fill(); rr(c, 2, 2, W - 4, H - 4, 22); rgb(c, 0x201B29); c.fill()
c.save(); rr(c, 2, 2, W - 4, H - 4, 22); c.clip(); c.rectangle(0, 760, W, H - 760); rgb(c, 0x1A1622); c.fill(); c.restore()
c.rectangle(2, 760, W - 4, 2); rgb(c, 0x35303D); c.fill()
s.write_to_png(os.path.join(D, 'pc_menu.png'))

S = 64
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.set_line_width(5); c.set_line_cap(cairo.LINE_CAP_ROUND); rgb(c, 0xF3EFFA)
c.arc(32, 34, 17, -math.pi / 2 + 0.75, 3 * math.pi / 2 - 0.75); c.stroke()
c.move_to(32, 10); c.line_to(32, 32); c.stroke()
s.write_to_png(os.path.join(D, 'pc_power.png'))
print('ok')
