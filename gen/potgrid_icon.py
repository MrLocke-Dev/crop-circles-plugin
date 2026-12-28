# The Pot Grid Planter's inventory icon (images/icon_potgrid.png, 256x256): Rust's item-icon look (the object seen from a
# three-quarter angle above, corner towards you, on a clear background) with a 5 x 5 grid of single plant pots in the
# large planter's square. Drawn far to near so the front pots overlap the back ones.
import os, math, cairocffi as cairo
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G)
N, SP = 5, 0.54                      # pots per side, spacing (metres)
RB, RT, H, RIM, RR = .17, .23, .34, .05, .255   # bottom radius, top radius, height, rim height, rim radius
EL, YAW = math.radians(32), math.radians(45)
W = 1024; S = 300                    # canvas, pixels per metre
cs, sn = math.cos(YAW), math.sin(YAW); se, ce = math.sin(EL), math.cos(EL)
def proj(x, y, z):
    xr, zr = x * cs - z * sn, x * sn + z * cs
    return W / 2 + xr * S, W * .56 - y * S * ce + zr * S * se, zr
surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, W); c = cairo.Context(surf)
half = (N - 1) * SP / 2
pots = [(-half + i * SP, -half + j * SP) for i in range(N) for j in range(N)]
pots.sort(key=lambda p: proj(p[0], 0, p[1])[2])     # far first
def ell(cx, cy, r, lower=True, start=None):
    # half of a projected circle: lower half (towards the viewer) or upper half
    c.save(); c.translate(cx, cy); c.scale(r * S, r * S * se)
    if lower: c.arc(1, 0, 0, 0, 0) if False else c.arc(0, 0, 1, 0, math.pi)
    else: c.arc(0, 0, 1, math.pi, 2 * math.pi)
    c.restore()
for x, z in pots:
    bx, by, _ = proj(x, 0, z); tx, ty, _ = proj(x, H - RIM, z); rx, ry, _ = proj(x, H, z)
    # shadow
    c.save(); c.translate(bx + 6, by + 4); c.scale(RT * 1.15 * S, RT * 1.15 * S * se); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore()
    c.set_source_rgba(0, 0, 0, .28); c.fill()
    # body: tapered, lit from the left
    c.new_path(); c.move_to(tx - RT * S, ty); c.line_to(bx - RB * S, by)
    c.save(); c.translate(bx, by); c.scale(RB * S, RB * S * se); c.arc_negative(0, 0, 1, math.pi, 0); c.restore()
    c.line_to(tx + RT * S, ty)
    c.save(); c.translate(tx, ty); c.scale(RT * S, RT * S * se); c.arc(0, 0, 1, 0, math.pi); c.restore()
    c.close_path()
    g = cairo.LinearGradient(tx - RT * S, 0, tx + RT * S, 0)
    g.add_color_stop_rgb(0, .80, .45, .28); g.add_color_stop_rgb(.45, .70, .37, .22); g.add_color_stop_rgb(1, .42, .21, .12)
    c.set_source(g); c.fill_preserve(); c.set_source_rgba(.25, .12, .06, .6); c.set_line_width(2); c.stroke()
    # rim band
    c.new_path(); c.move_to(rx - RR * S, ry); c.line_to(tx - RR * S, ty)
    c.save(); c.translate(tx, ty); c.scale(RR * S, RR * S * se); c.arc_negative(0, 0, 1, math.pi, 0); c.restore()
    c.line_to(rx + RR * S, ry)
    c.save(); c.translate(rx, ry); c.scale(RR * S, RR * S * se); c.arc(0, 0, 1, 0, math.pi); c.restore()
    c.close_path()
    g = cairo.LinearGradient(rx - RR * S, 0, rx + RR * S, 0)
    g.add_color_stop_rgb(0, .86, .52, .33); g.add_color_stop_rgb(.5, .74, .41, .25); g.add_color_stop_rgb(1, .47, .24, .14)
    c.set_source(g); c.fill_preserve(); c.set_source_rgba(.25, .12, .06, .6); c.set_line_width(2); c.stroke()
    # top: the rim's lip, then the soil a little down inside
    c.save(); c.translate(rx, ry); c.scale(RR * S, RR * S * se); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore()
    c.set_source_rgb(.62, .33, .2); c.fill()
    sx, sy, _ = proj(x, H - .03, z)
    c.save(); c.translate(sx, sy); c.scale(RR * .82 * S, RR * .82 * S * se); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore()
    g = cairo.RadialGradient(sx - 10, sy - 6, 2, sx, sy, RR * .82 * S)
    g.add_color_stop_rgb(0, .27, .19, .13); g.add_color_stop_rgb(1, .14, .09, .06)
    c.set_source(g); c.fill()
surf.write_to_png('/tmp/potgrid_big.png')
im = Image.open('/tmp/potgrid_big.png').convert('RGBA'); bb = im.getbbox(); im = im.crop(bb)
side = max(im.size); sq = Image.new('RGBA', (side, side), (0, 0, 0, 0)); sq.paste(im, ((side - im.size[0]) // 2, (side - im.size[1]) // 2))
pad = int(side * .06); out = Image.new('RGBA', (side + 2 * pad,) * 2, (0, 0, 0, 0)); out.paste(sq, (pad, pad))
out.resize((256, 256), Image.LANCZOS).save(os.path.join(R, 'images', 'icon_potgrid.png'))
bg = Image.new('RGBA', (256, 256), (30, 34, 28, 255)); bg.alpha_composite(out.resize((256, 256), Image.LANCZOS)); bg.save('/tmp/potgrid_check.png')
print('ok')
