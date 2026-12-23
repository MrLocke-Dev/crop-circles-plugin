# The FIB's seal for Toke's "this hidden service has been seized" page (our own design: a gold ring with the
# Federal Investigation Bureau's name around a star and a cannabis leaf), and a plain favicon for the seized sites
# (a grey padlock on a dark tile).
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
S = 512
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s); C = S / 2
gold, navy = rgb('#D8B45A'), rgb('#0E2244')
c.arc(C, C, 248, 0, 6.2832); c.set_source_rgb(*gold); c.fill()
c.arc(C, C, 236, 0, 6.2832); c.set_source_rgb(*navy); c.fill()
c.arc(C, C, 170, 0, 6.2832); c.set_source_rgb(*gold); c.set_line_width(8); c.stroke()
c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(30); c.set_source_rgb(*gold)
def arc_text(text, radius, start, top=True):
    total = sum(c.text_extents(ch)[4] for ch in text)
    ang = start - (total / radius) / 2 if top else start + (total / radius) / 2
    for ch in text:
        w = c.text_extents(ch)[4]
        a = ang + (w / radius) / 2 * (1 if top else -1)
        c.save(); c.translate(C + radius * math.cos(a), C + radius * math.sin(a)); c.rotate(a + (math.pi / 2 if top else -math.pi / 2))
        c.move_to(-w / 2, 10 if top else 10); c.show_text(ch); c.restore()
        ang += (w / radius) * (1 if top else -1)
arc_text('FEDERAL INVESTIGATION', 200, -math.pi / 2)
arc_text('BUREAU', 200, math.pi / 2, top=False)
for a in (math.pi, 0):   # two stars between the words
    x, y = C + 200 * math.cos(a), C + 200 * math.sin(a)
    c.save(); c.translate(x, y); c.new_path()
    for k in range(10):
        r = 14 if k % 2 == 0 else 6; t = -math.pi / 2 + k * math.pi / 5
        c.line_to(r * math.cos(t), r * math.sin(t))
    c.close_path(); c.fill(); c.restore()
c.save(); c.translate(C, C - 20); c.new_path()   # big star
for k in range(10):
    r = 96 if k % 2 == 0 else 40; t = -math.pi / 2 + k * math.pi / 5
    c.line_to(r * math.cos(t), r * math.sin(t))
c.close_path(); c.set_source_rgb(*gold); c.fill(); c.restore()
c.set_source_rgb(*rgb('#3E8E3A'))                # a little leaf under it
for a in (-60, -30, 0, 30, 60):
    c.save(); c.translate(C, C + 150); c.rotate(math.radians(a))
    c.new_path(); c.move_to(0, 0); c.curve_to(9, -10, 7, -34, 0, -46 + abs(a) * 0.25); c.curve_to(-7, -34, -9, -10, 0, 0); c.close_path(); c.fill(); c.restore()
c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(44); c.set_source_rgb(*rgb('#F3EFFA'))
w = c.text_extents('FIB')[4]; c.move_to(C - w / 2, C + 100); c.show_text("FIB")
s.write_to_png(os.path.join(D, 'fib_seal.png'))
# the seized sites' favicon: a grey padlock on a dark tile
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
r, m = 44, 6
c.new_path(); c.arc(S - m - r, m + r, r, -math.pi / 2, 0); c.arc(S - m - r, S - m - r, r, 0, math.pi / 2)
c.arc(m + r, S - m - r, r, math.pi / 2, math.pi); c.arc(m + r, m + r, r, math.pi, 1.5 * math.pi); c.close_path()
c.set_source_rgb(*rgb('#2A2433')); c.fill_preserve(); c.set_source_rgb(*rgb('#45405A')); c.set_line_width(6); c.stroke()
c.set_source_rgb(*rgb('#B9B4C4')); c.set_line_width(22); c.new_path(); c.arc(128, 112, 40, math.pi, 0); c.stroke()
c.new_path(); c.rectangle(70, 112, 116, 92); c.fill()
c.set_source_rgb(*rgb('#2A2433')); c.new_path(); c.arc(128, 148, 14, 0, 6.3); c.fill(); c.rectangle(122, 150, 12, 30); c.fill()
s.write_to_png(os.path.join(D, 'site_seized.png'))

# the seizure page's card: the theme's rounded box (solid #201B29 with a #35303D edge), the size of a site page (784x395) at 2x
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -1.5708, 0); c.arc(x + w - r, y + h - r, r, 0, 1.5708); c.arc(x + r, y + h - r, r, 1.5708, 3.1416); c.arc(x + r, y + r, r, 3.1416, 4.7124); c.close_path()
W, H = 1568, 790
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, 28); c.set_source_rgb(*rgb('#35303D')); c.fill()
rr(c, 2, 2, W - 4, H - 4, 26); c.set_source_rgb(*rgb('#201B29')); c.fill()
s.write_to_png(os.path.join(D, 'fib_card.png'))
