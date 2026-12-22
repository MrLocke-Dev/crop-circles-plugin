# Robbinhood's logo: a Robinhood-style feather in our green, wearing a little bandit mask.
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND)
c.translate(128, 128); c.rotate(math.radians(35))
c.new_path(); c.move_to(0, -112)
c.curve_to(52, -70, 54, 20, 10, 80); c.line_to(0, 92); c.line_to(-10, 80)
c.curve_to(-54, 20, -52, -70, 0, -112); c.close_path()
c.set_source_rgb(*rgb('#9BE33A')); c.fill_preserve(); c.set_source_rgb(*rgb('#3E6B12')); c.set_line_width(6); c.stroke()
c.move_to(0, -96); c.line_to(0, 116); c.set_line_width(6); c.stroke()                      # the quill
for y in (-60, -28, 4, 36):                                                                 # barbs
    c.move_to(0, y); c.line_to(30, y - 18); c.move_to(0, y); c.line_to(-30, y - 18)
c.set_line_width(4); c.stroke()
c.restore() if False else None
c.identity_matrix()
# bandit mask across the middle
c.new_path(); c.move_to(70, 112); c.curve_to(100, 96, 156, 96, 186, 112); c.curve_to(182, 140, 148, 146, 128, 130)
c.curve_to(108, 146, 74, 140, 70, 112); c.close_path()
c.set_source_rgb(*rgb('#14111A')); c.fill_preserve(); c.set_source_rgb(*rgb('#3A1766')); c.set_line_width(4); c.stroke()
for x in (100, 156):
    c.save(); c.translate(x, 118); c.scale(1.6, 1); c.arc(0, 0, 7, 0, 6.3); c.restore(); c.set_source_rgb(*rgb('#F3EFFA')); c.fill()
c.move_to(70, 112); c.line_to(48, 100); c.move_to(70, 114); c.line_to(52, 126); c.set_source_rgb(*rgb('#14111A')); c.set_line_width(6); c.stroke()
s.write_to_png(os.path.join(D, 'site_robbin.png'))
