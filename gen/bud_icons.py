exec(open('art2.py').read().split('# ---------- full panel frame')[0].replace("OUT = '/home/claude/cc/assets2'","OUT = '/tmp/bud_tmp'"))
import math, random
STR = {
 'og_kush':        (0.72,0.92,0.38),
 'blue_dream':     (0.25,0.36,0.92),
 'purple_haze':    (0.20,0.12,0.26),
 'northern_lights':(0.86,0.16,0.20),
 'sour_diesel':    (0.92,0.80,0.25),
 'white_widow':    (0.93,0.93,0.97),
 'home_grown':     None,
}
BRACT = [(0.30,0.52,0.15),(0.38,0.58,0.18),(0.47,0.60,0.25),(0.58,0.62,0.40),(0.62,0.46,0.18),(0.55,0.40,0.16),(0.42,0.50,0.20)]
BRACT_HG = [(0.30,0.52,0.15),(0.38,0.58,0.18),(0.47,0.60,0.25),(0.36,0.55,0.20),(0.44,0.62,0.22),(0.33,0.50,0.17),(0.42,0.50,0.20)]
SUGAR = [(0.30,0.52,0.15),(0.38,0.58,0.18),(0.58,0.62,0.40),(0.62,0.46,0.18),(0.55,0.40,0.16)]
SUGAR_HG = [(0.30,0.52,0.15),(0.38,0.58,0.18),(0.47,0.60,0.25),(0.36,0.55,0.20)]

def bract(c, x, y, sz, ang, col, shade):
    # pointed teardrop: round base, tip pointing along ang
    c.save(); c.translate(x, y); c.rotate(ang)
    c.move_to(0, -sz*1.35)
    c.curve_to(sz*0.75, -sz*0.6, sz*0.9, sz*0.55, 0, sz*0.8)
    c.curve_to(-sz*0.9, sz*0.55, -sz*0.75, -sz*0.6, 0, -sz*1.35)
    c.restore()
    g = cairo.RadialGradient(x - sz*.25, y - sz*.3, sz*.1, x, y, sz*1.4)
    g.add_color_stop_rgb(0, *[min(1, v*shade*1.3) for v in col]); g.add_color_stop_rgb(1, *[v*shade*0.72 for v in col])
    c.set_source(g); c.fill_preserve()
    c.set_source_rgba(0.08, 0.12, 0.04, .55); c.set_line_width(max(1, sz*.09)); c.stroke()

def bud(c, x0, y0, length, width, tilt, berry, seed, sugar):
    random.seed(seed)
    ax = (math.sin(tilt), -math.cos(tilt))          # axis direction (up, tilted)
    nx = (math.cos(tilt), math.sin(tilt))           # sideways
    # lumpy profile: lumps along the axis, fat in the lower-middle, tapering to a tip
    lumps = []
    n = 11
    for i in range(n):
        t = 0.08 + i/(n-1)*0.86
        r = width*(0.35 + 0.65*math.sin(min(1, t/0.45)*math.pi/2))*(1 - max(0, t-0.45)*1.1)
        off = random.uniform(-.07, .07)*width
        lumps.append((t, max(r, width*.22), off))
    items = []
    # stem stub
    items.append((-9, 'stem', x0, y0, 0, 0, None))
    # sugar leaves tucked round the edges
    for _ in range(9):
        t, r, off = random.choice(lumps[1:-1]); side = random.choice((-1, 1))
        cx = x0 + ax[0]*t*length + nx[0]*(off + side*r*0.8); cy = y0 + ax[1]*t*length + nx[1]*(off + side*r*0.8)
        items.append((-1, 'leaf', cx, cy, width*random.uniform(.55, .75), tilt + side*random.uniform(.9, 1.5), random.choice(sugar)))
    # bracts filling each lump
    for t, r, off in lumps:
        cx = x0 + ax[0]*t*length + nx[0]*off; cy = y0 + ax[1]*t*length + nx[1]*off
        for _ in range(int(46 * r/width) + 12):
            a = random.uniform(0, 2*math.pi); rr_ = r*math.sqrt(random.random())
            px = cx + math.cos(a)*rr_; py = cy + math.sin(a)*rr_*0.95
            z = 1 - (rr_/r)
            u = (px - cx)/r
            ang = tilt + u*0.9 + random.uniform(-.3, .3)      # tips point up and outward
            items.append((z + t*0.2, 'bract', px, py, width*random.uniform(.12, .17)*(1 - t*0.35), ang, random.choice(BRACT if berry else BRACT_HG)))
    # strain berries tucked in
    if berry:
        for t, r, off in lumps[2:-2:2]:
            cx = x0 + ax[0]*t*length + nx[0]*off; cy = y0 + ax[1]*t*length + nx[1]*off
            a = random.uniform(0, 6.28); rr_ = r*random.uniform(.1, .5)
            bx, by = cx + math.cos(a)*rr_, cy + math.sin(a)*rr_
            for _ in range(random.randint(4, 6)):          # a cluster, like on the plants
                items.append((2, 'berry', bx + random.uniform(-width*.2, width*.2), by + random.uniform(-width*.2, width*.2), width*random.uniform(.085, .115), 0, berry))
    # orange hairs
    for _ in range(40):
        t, r, off = random.choice(lumps)
        a = random.uniform(0, 6.28); rr_ = r*random.uniform(.2, .95)
        px = x0 + ax[0]*t*length + nx[0]*off + math.cos(a)*rr_; py = y0 + ax[1]*t*length + nx[1]*off + math.sin(a)*rr_
        items.append((3, 'hair', px, py, width*random.uniform(.12, .2), a, (0.88, 0.52, 0.18)))
    items.sort(key=lambda it: it[0])
    for z, kind, x, y, sz, ang, col in items:
        if kind == 'stem':
            c.move_to(x, y + width*0.15); c.line_to(x + ax[0]*length*0.12, y + ax[1]*length*0.12)
            c.set_source_rgb(.45, .40, .22); c.set_line_width(width*0.14); c.stroke()
        elif kind == 'leaf':
            leaf(c, x, y, sz, tuple(v*0.85 for v in col), 1.0, ang, True)
        elif kind == 'bract':
            bract(c, x, y, sz, ang, col, 0.72 + 0.28*min(1, z))
        elif kind == 'berry':
            c.arc(x, y, sz, 0, 6.3); c.set_source_rgb(*col); c.fill()
            c.arc(x - sz*.35, y - sz*.35, sz*.35, 0, 6.3); c.set_source_rgba(1, 1, 1, .55); c.fill()
            c.arc(x, y, sz, 0, 6.3); c.set_source_rgba(0, 0, 0, .35); c.set_line_width(max(1, sz*.15)); c.stroke()
        else:
            c.move_to(x, y)
            c.curve_to(x + math.cos(ang)*sz*.5, y + math.sin(ang)*sz*.5 - sz*.5, x + math.cos(ang)*sz*.9, y + math.sin(ang)*sz*.9 - sz*.1, x + math.cos(ang)*sz*1.2, y + math.sin(ang)*sz*1.2 - sz*.3)
            c.set_source_rgba(*col, .95); c.set_line_width(max(1.3, width*.022)); c.stroke()
    # frost
    random.seed(seed + 5)
    for _ in range(160):
        t, r, off = random.choice(lumps)
        a = random.uniform(0, 6.28); rr_ = r*math.sqrt(random.random())
        px = x0 + ax[0]*t*length + nx[0]*off + math.cos(a)*rr_; py = y0 + ax[1]*t*length + nx[1]*off + math.sin(a)*rr_
        c.arc(px, py, width*0.016, 0, 6.3); c.set_source_rgba(1, 1, 1, .6); c.fill()

os.makedirs('/home/claude/gen/out_buds', exist_ok=True)
for name, berry in STR.items():
    sugar = SUGAR_HG if berry is None else SUGAR
    s, c = surf(512, 512)
    g = cairo.RadialGradient(256, 455, 0, 256, 455, 190); g.add_color_stop_rgba(0,0,0,0,.4); g.add_color_stop_rgba(1,0,0,0,0)
    c.save(); c.translate(256,455); c.scale(1,.18); c.translate(-256,-455); c.arc(256,455,190,0,6.3); c.set_source(g); c.fill(); c.restore()
    bud(c, 345, 455, 300, 82, 0.32, berry, 31, sugar)     # small one behind, leaning right
    bud(c, 230, 462, 400, 112, -0.18, berry, 17, sugar)   # main bud
    s.write_to_png(f'/home/claude/gen/out_buds/buds_{name}.png')
print('ok')
