# LED grow light: the picture on the small neon sign (seen from below) and its inventory icon
import cairocffi as cairo, math, random, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'images'
RED, BLUE, WHITE = (1.0, 0.16, 0.22), (0.30, 0.36, 1.0), (1.0, 0.92, 0.98)

def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x+w-r, y+r, r, -math.pi/2, 0); c.arc(x+w-r, y+h-r, r, 0, math.pi/2)
    c.arc(x+r, y+h-r, r, math.pi/2, math.pi); c.arc(x+r, y+r, r, math.pi, 3*math.pi/2); c.close_path()

def led_face(c, S, glow=True):
    # board: dark aluminium frame, black board, 2 x 2 modules of LEDs (red, blue, a few white), like a real quantum board
    rr(c, 0, 0, S, S, S*.06); g = cairo.LinearGradient(0, 0, S, S); g.add_color_stop_rgb(0, .32, .33, .36); g.add_color_stop_rgb(1, .16, .16, .18); c.set_source(g); c.fill()
    m = S*.07; rr(c, m, m, S-2*m, S-2*m, S*.03); c.set_source_rgb(.04, .04, .05); c.fill()
    random.seed(4)
    cells = 2; gap = S*.04; inner = S-2*m-gap*(cells+1); cw = inner/cells
    for i in range(cells):
        for j in range(cells):
            x0 = m+gap+i*(cw+gap); y0 = m+gap+j*(cw+gap)
            rr(c, x0, y0, cw, cw, S*.015); c.set_source_rgb(.10, .10, .12); c.fill()
            n = 6; p = cw/n
            for a in range(n):
                for b in range(n):
                    cx, cy = x0+p*(a+.5), y0+p*(b+.5)
                    k = (a+b*3+i+j) % 7
                    col = WHITE if k == 0 else (BLUE if k in (2, 5) else RED)
                    r = p*.26
                    if glow:
                        gl = cairo.RadialGradient(cx, cy, 0, cx, cy, r*2.4); gl.add_color_stop_rgba(0, *col, .55); gl.add_color_stop_rgba(1, *col, 0)
                        c.set_source(gl); c.arc(cx, cy, r*2.4, 0, 2*math.pi); c.fill()
                    c.set_source_rgb(*col); c.arc(cx, cy, r, 0, 2*math.pi); c.fill()
                    c.set_source_rgba(1, 1, 1, .7); c.arc(cx-r*.3, cy-r*.3, r*.32, 0, 2*math.pi); c.fill()

# 1. the sign's picture (the neon sign shows it lit)
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
led_face(c, S); s.write_to_png(f'{OUT}/led_panel.png')

# 2. inventory icon: the board hanging from two wires, its lit face tilted towards the viewer, a pink glow below it
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
gl = cairo.RadialGradient(128, 200, 10, 128, 200, 110); gl.add_color_stop_rgba(0, 1, .25, .6, .5); gl.add_color_stop_rgba(1, 1, .25, .6, 0)
c.set_source(gl); c.paint()
face = cairo.ImageSurface(cairo.FORMAT_ARGB32, 512, 512); fc = cairo.Context(face); led_face(fc, 512)
M = cairo.Matrix(0.40, 0.07, -0.07, 0.30, 128, 132)   # tilted and turned a little
# wires from the top corners up out of the picture
c.set_source_rgba(.80, .80, .86, .9); c.set_line_width(2.2)
for fx in (-200, 200):
    x, y = M.transform_point(fx, -256); c.move_to(x, y); c.line_to(x + (fx > 0) * 14 - 7, 4); c.stroke()
# the board's thickness, then its face
c.save(); c.transform(M)
for k in range(18, 0, -1):
    c.save(); c.translate(0, k * 1.6); rr(c, -256, -256, 512, 512, 30); c.set_source_rgb(.10 + k * .004, .10 + k * .004, .12 + k * .004); c.fill(); c.restore()
c.set_source_surface(face, -256, -256); c.paint()
c.restore()
s.write_to_png(f'{OUT}/icon_ledlight.png')
