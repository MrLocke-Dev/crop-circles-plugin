# ScrapCoin's app icon: a gold coin with a pile of scrap stamped on it (a cog, a bent plate and a bolt, like
# Rust's scrap), all in gold. One picture, so the game and the canvas show exactly the same thing.
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
def grad(x0, y0, x1, y1, stops):
    g = cairo.LinearGradient(x0, y0, x1, y1)
    for t, col in stops: g.add_color_stop_rgb(t, *[v / 255 for v in col])
    return g
cx = cy = S / 2
# rim, face and inner ring
c.arc(cx, cy, 124, 0, 2 * math.pi); c.set_source(grad(0, 0, S, S, [(0, (255, 226, 120)), (0.5, (230, 168, 40)), (1, (150, 96, 10))])); c.fill()
c.arc(cx, cy, 108, 0, 2 * math.pi); c.set_source(grad(S, S, 0, 0, [(0, (255, 214, 92)), (0.55, (238, 178, 46)), (1, (196, 128, 18))])); c.fill()
c.arc(cx, cy, 100, 0, 2 * math.pi); c.set_line_width(4); c.set_source_rgba(1, 0.93, 0.6, 0.55); c.stroke()
dark = (120, 74, 6); mid = (176, 112, 14); light = (255, 236, 150)
def fill_shape(draw, col, edge=True):
    draw(); c.set_source_rgb(*[v / 255 for v in col]); c.fill_preserve()
    c.set_line_width(4); c.set_source_rgb(*[v / 255 for v in dark]); c.stroke()
# cog at the back
def cog():
    teeth = 9; r1, r2 = 46, 58; ox, oy = 104, 112
    c.new_path()
    for i in range(teeth * 2):
        a0 = i * math.pi / teeth; r = r2 if i % 2 == 0 else r1
        c.arc(ox, oy, r, a0, a0 + math.pi / teeth)
    c.close_path(); c.new_sub_path(); c.arc_negative(ox, oy, 16, 2 * math.pi, 0); c.close_path()
c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
fill_shape(cog, mid)
c.set_fill_rule(cairo.FILL_RULE_WINDING)
# a bolt under the plate
c.save(); c.translate(150, 96); c.rotate(0.15)
def shaft(): c.new_path(); c.rectangle(0, -9, 54, 18)
fill_shape(shaft, (226, 166, 40))
c.set_line_width(2.5); c.set_source_rgb(*[v / 255 for v in dark])
for x in range(12, 52, 9): c.move_to(x, -9); c.line_to(x + 5, 9); c.stroke()
def head():
    c.new_path()
    for i in range(6): a = i * math.pi / 3 + math.pi / 6; c.line_to(-8 + 18 * math.cos(a), 18 * math.sin(a))
    c.close_path()
fill_shape(head, mid)
c.restore()
# a bent sheet of metal in front
def plate():
    c.new_path(); c.move_to(112, 150); c.line_to(176, 118); c.line_to(196, 150); c.line_to(170, 158); c.line_to(186, 186); c.line_to(122, 196); c.close_path()
fill_shape(plate, (214, 150, 30))
c.move_to(176, 118); c.line_to(170, 158); c.set_line_width(3); c.set_source_rgb(*[v / 255 for v in dark]); c.stroke()
for x, y in ((132, 178), (168, 174)):
    c.arc(x, y, 5, 0, 2 * math.pi); c.set_source_rgb(*[v / 255 for v in dark]); c.fill()
# shine
c.arc(cx, cy, 108, math.pi * 1.05, math.pi * 1.45); c.set_line_width(6); c.set_source_rgba(1, 1, 0.9, 0.5); c.stroke()
s.write_to_png(os.path.join(D, 'app_wallet.png'))
