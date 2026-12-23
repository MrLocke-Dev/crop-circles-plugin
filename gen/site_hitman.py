# Rent-A-Hitman's logo: a sniper scope's crosshair in our green over a dark disc, with a red dot on the target.
import cairocffi as cairo, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
c.set_line_cap(cairo.LINE_CAP_ROUND)
c.arc(128, 128, 116, 0, 6.2832); c.set_source_rgb(*rgb('#14111A')); c.fill_preserve()
c.set_source_rgb(*rgb('#3E6B12')); c.set_line_width(8); c.stroke()
g = rgb('#9BE33A')
c.arc(128, 128, 84, 0, 6.2832); c.set_source_rgb(*g); c.set_line_width(12); c.stroke()
c.arc(128, 128, 42, 0, 6.2832); c.set_line_width(6); c.stroke()
for (x1, y1, x2, y2) in ((128, 26, 128, 92), (128, 164, 128, 230), (26, 128, 92, 128), (164, 128, 230, 128)):
    c.move_to(x1, y1); c.line_to(x2, y2)
c.set_line_width(10); c.stroke()
for t in (-1, 1):          # little ticks on the cross
    for k in (58, 72):
        c.move_to(128 + t * k, 120); c.line_to(128 + t * k, 136); c.move_to(120, 128 + t * k); c.line_to(136, 128 + t * k)
c.set_line_width(4); c.stroke()
c.arc(128, 128, 11, 0, 6.2832); c.set_source_rgb(*rgb('#FF4D4D')); c.fill()
s.write_to_png(os.path.join(D, 'site_hitman.png'))
