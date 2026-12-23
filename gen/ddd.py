# DuckDuckDank (Toke's search engine): its logo (our own duck: a yellow duck's head with a leaf sprouting on top, on a
# green badge) and the knowledge panel box (300x296, same rounded box as the theme's cards, at 2x).
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.arc(128, 128, 122, 0, 6.2832); c.set_source_rgb(*rgb('#F3EFFA')); c.fill()
c.arc(128, 128, 110, 0, 6.2832); c.set_source_rgb(*rgb('#3E8E3A')); c.fill()
c.save(); c.arc(128, 128, 110, 0, 6.2832); c.clip()
c.set_source_rgb(*rgb('#F2C94C'))
c.new_path(); c.move_to(60, 250); c.curve_to(56, 180, 70, 150, 96, 136); c.curve_to(80, 92, 104, 58, 140, 58)
c.curve_to(178, 58, 196, 88, 190, 120); c.curve_to(186, 140, 172, 150, 160, 156); c.curve_to(176, 180, 184, 220, 180, 250); c.close_path(); c.fill()
c.set_source_rgb(*rgb('#F08A24'))                                   # beak
c.new_path(); c.move_to(182, 104); c.curve_to(214, 100, 230, 110, 226, 122); c.curve_to(214, 132, 192, 132, 180, 126); c.close_path(); c.fill()
c.set_source_rgb(*rgb('#14111A')); c.new_path(); c.arc(156, 94, 10, 0, 6.2832); c.fill()
c.set_source_rgb(*rgb('#F3EFFA')); c.new_path(); c.arc(159, 91, 3.5, 0, 6.2832); c.fill()
c.restore()
c.set_source_rgb(*rgb('#2C6B28'))                                   # the leaf on top
for a in (-50, -25, 0, 25, 50):
    c.save(); c.translate(132, 62); c.rotate(math.radians(a))
    c.new_path(); c.move_to(0, 0); c.curve_to(10, -12, 8, -40, 0, -52 + abs(a) * 0.3); c.curve_to(-8, -40, -10, -12, 0, 0); c.close_path(); c.fill(); c.restore()
s.write_to_png(os.path.join(D, 'ddd_logo.png'))
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -1.5708, 0); c.arc(x + w - r, y + h - r, r, 0, 1.5708); c.arc(x + r, y + h - r, r, 1.5708, 3.1416); c.arc(x + r, y + r, r, 3.1416, 4.7124); c.close_path()
for name, (W, H, R, fill, edge, ew) in {'ddd_panel.png': (600, 592, 28, '#201B29', '#35303D', 2), 'scam_result.png': (912, 156, 20, '#201B29', '#D7262B', 4)}.items():
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
    rr(c, 0, 0, W, H, R); c.set_source_rgb(*rgb(edge)); c.fill()
    rr(c, ew, ew, W - 2 * ew, H - 2 * ew, R - ew); c.set_source_rgb(*rgb(fill)); c.fill()
    s.write_to_png(os.path.join(D, name))
