# GrowTube's line icons, white on clear (the plugin tints them), drawn like YouTube's own.
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def icon(name, draw, size=64):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, size, size); c = cairo.Context(s)
    c.set_source_rgb(1, 1, 1); c.set_line_width(5); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
    draw(c); s.write_to_png(os.path.join(D, name))
def rrect(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
def tri(c, x, y, h):
    c.move_to(x, y - h / 2); c.line_to(x + h * .87, y); c.line_to(x, y + h / 2); c.close_path()

def home(c):
    c.move_to(10, 30); c.line_to(32, 10); c.line_to(54, 30); c.stroke(); rrect(c, 16, 28, 32, 26, 2); c.stroke(); rrect(c, 27, 38, 10, 16, 1); c.fill()
def shorts(c):
    c.save(); c.translate(32, 32); c.rotate(-0.45); rrect(c, -13, -24, 26, 48, 12); c.restore(); c.stroke(); tri(c, 27, 32, 14); c.fill()
def you(c):
    c.arc(32, 32, 24, 0, 2 * math.pi); c.stroke(); c.arc(32, 26, 8, 0, 2 * math.pi); c.stroke()
    c.arc(32, 56, 16, math.pi * 1.15, math.pi * 1.85); c.stroke()
def subs(c):
    rrect(c, 8, 22, 48, 34, 4); c.stroke(); c.move_to(14, 14); c.line_to(50, 14); c.stroke(); c.move_to(20, 7); c.line_to(44, 7); c.stroke(); tri(c, 27, 39, 14); c.fill()
def clock(c):
    c.arc(32, 32, 24, 0, 2 * math.pi); c.stroke(); c.move_to(32, 18); c.line_to(32, 33); c.line_to(42, 39); c.stroke()
def history(c):
    c.arc(34, 32, 22, math.pi * 0.95, math.pi * 2.75); c.stroke(); c.move_to(4, 26); c.line_to(12, 34); c.line_to(20, 26); c.stroke()
    c.move_to(34, 20); c.line_to(34, 33); c.line_to(43, 38); c.stroke()
def thumb(c):
    c.move_to(22, 28); c.line_to(32, 8); c.curve_to(40, 8, 40, 16, 38, 22); c.line_to(36, 26); c.line_to(52, 26)
    c.curve_to(58, 26, 58, 32, 56, 36); c.line_to(50, 54); c.line_to(22, 54); c.close_path(); c.stroke(); rrect(c, 6, 28, 12, 26, 2); c.stroke()
def thumb_down(c):
    c.translate(64, 64); c.rotate(math.pi); thumb(c)
def mic(c):
    rrect(c, 24, 6, 16, 32, 8); c.fill(); c.arc_negative(32, 30, 16, math.pi, 0); c.stroke(); c.move_to(32, 46); c.line_to(32, 58); c.stroke()
def bell(c):
    c.move_to(12, 46); c.curve_to(18, 40, 16, 32, 18, 24); c.curve_to(20, 12, 44, 12, 46, 24); c.curve_to(48, 32, 46, 40, 52, 46); c.close_path(); c.stroke()
    c.arc(32, 52, 6, 0, math.pi); c.fill(); c.arc(32, 8, 3, 0, 2 * math.pi); c.fill()
def plus(c):
    c.move_to(32, 12); c.line_to(32, 52); c.move_to(12, 32); c.line_to(52, 32); c.stroke()
def more(c):
    for y in (14, 32, 50): c.arc(32, y, 5, 0, 2 * math.pi); c.fill()
def chev(c):
    c.set_line_width(6); c.move_to(24, 12); c.line_to(44, 32); c.line_to(24, 52); c.stroke()
def chev_l(c): c.translate(64, 0); c.scale(-1, 1); chev(c)
def chev_u(c): c.translate(0, 64); c.rotate(-math.pi / 2); chev(c)
def chev_d(c): c.translate(64, 0); c.rotate(math.pi / 2); chev(c)
def play(c): tri(c, 20, 32, 40); c.fill()
def share(c):
    c.move_to(36, 10); c.line_to(56, 30); c.line_to(36, 50); c.line_to(36, 40); c.curve_to(22, 40, 12, 44, 6, 54); c.curve_to(8, 34, 18, 22, 36, 20); c.close_path(); c.stroke()
def save(c):
    for y in (14, 28): c.move_to(8, y); c.line_to(44, y); c.stroke()
    c.move_to(8, 42); c.line_to(30, 42); c.stroke(); c.move_to(46, 34); c.line_to(46, 58); c.move_to(34, 46); c.line_to(58, 46); c.stroke()
def reload(c):
    c.arc(32, 34, 20, math.radians(-60), math.radians(250)); c.stroke()
    c.move_to(40, 6); c.line_to(48, 18); c.line_to(34, 22); c.close_path(); c.fill()
def dot(c): c.arc(32, 32, 32, 0, 2 * math.pi); c.fill()
def alert(c):
    c.arc(32, 32, 26, 0, 2 * math.pi); c.fill(); c.set_source_rgba(0, 0, 0, 0); c.set_operator(cairo.OPERATOR_CLEAR)
    rrect(c, 28, 14, 8, 24, 3); c.fill(); c.arc(32, 47, 4.5, 0, 2 * math.pi); c.fill()

for n, f in [('home', home), ('shorts', shorts), ('you', you), ('subs', subs), ('later', clock), ('history', history), ('like', thumb), ('dislike', thumb_down),
             ('mic', mic), ('bell', bell), ('plus', plus), ('more', more), ('next', chev), ('prev', chev_l), ('up', chev_u), ('down', chev_d), ('play', play),
             ('share', share), ('save', save), ('reload', reload), ('dot', dot), ('alert', alert)]:
    icon(f'tube_{n}.png', f)
