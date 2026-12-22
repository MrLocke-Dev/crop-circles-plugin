# Toke Browser's icon (a Tor Browser parody): Tor's purple onion with a weed leaf growing out of the top.
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
def bulb(cx, cy, w, h):
    c.new_path(); c.move_to(cx, cy - h * 0.55)
    c.curve_to(cx + w * 0.15, cy - h * 0.35, cx + w * 0.55, cy - h * 0.15, cx + w * 0.55, cy + h * 0.15)
    c.curve_to(cx + w * 0.55, cy + h * 0.45, cx + w * 0.3, cy + h * 0.5, cx, cy + h * 0.5)
    c.curve_to(cx - w * 0.3, cy + h * 0.5, cx - w * 0.55, cy + h * 0.45, cx - w * 0.55, cy + h * 0.15)
    c.curve_to(cx - w * 0.55, cy - h * 0.15, cx - w * 0.15, cy - h * 0.35, cx, cy - h * 0.55); c.close_path()
# leaf (behind the onion's top): five leaflets
c.save(); c.translate(128, 70)
for ang, ln, wd in ((-90, 62, 15), (-50, 52, 13), (-130, 52, 13), (-15, 38, 10), (-165, 38, 10)):
    c.save(); c.rotate(math.radians(ang)); c.new_path(); c.move_to(0, 0)
    c.curve_to(ln * 0.35, -wd, ln * 0.8, -wd * 0.6, ln, 0); c.curve_to(ln * 0.8, wd * 0.6, ln * 0.35, wd, 0, 0)
    c.set_source_rgb(*rgb('#7CC52A')); c.fill_preserve(); c.set_source_rgb(*rgb('#3E6B12')); c.set_line_width(3); c.stroke()
    c.move_to(2, 0); c.line_to(ln - 6, 0); c.set_line_width(2); c.stroke(); c.restore()
c.restore()
c.move_to(128, 70); c.line_to(128, 96); c.set_source_rgb(*rgb('#3E6B12')); c.set_line_width(6); c.stroke()
# onion: outer bulb, then the inner layers
g = cairo.LinearGradient(40, 80, 216, 240); g.add_color_stop_rgb(0, *rgb('#B98BF0')); g.add_color_stop_rgb(1, *rgb('#5B2A9A'))
bulb(128, 162, 176, 170); c.set_source(g); c.fill_preserve(); c.set_source_rgb(*rgb('#3A1766')); c.set_line_width(5); c.stroke()
for w, h, col in ((128, 140, '#E6D4FF'), (82, 112, '#E6D4FF'), (40, 84, '#E6D4FF')):
    bulb(128, 162 + (170 - h) * 0.22, w, h); c.set_source_rgb(*rgb(col)); c.set_line_width(5); c.stroke()
c.arc(128, 196, 10, 0, 2 * math.pi); c.set_source_rgb(*rgb('#E6D4FF')); c.fill()
s.write_to_png(os.path.join(D, 'app_toke.png'))
