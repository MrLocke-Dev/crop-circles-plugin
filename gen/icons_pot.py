src = open('plants_yield.py').read().split("os.makedirs(OUT")[0].replace("'/tmp/plants_yield'","'/home/claude/gen/out_icons'")
src = src.replace('''    c.save(); c.translate(cx, base); c.scale(1, .22); c.translate(-cx, -base)
    c.arc(cx, base, R*1.1, 0, 6.3); c.set_source(g); c.fill(); c.restore()''', '')
exec(src)
os.makedirs(OUT, exist_ok=True)
GENES = {'og_kush':'YYYYGG','blue_dream':'GGGYYY','purple_haze':'GGGGYY','northern_lights':'YYYHHG','sour_diesel':'GGYYYY','white_widow':'GYYYYH'}
ORIG = list(LEAF)
def bag_body(c, px, pt, pb, hw):   # same grow bag as the Shop pictures, stitch lines follow its curve
    # rounded bottom: the lower half of an ellipse, same tilt as the rim
    c.move_to(px - hw, pt); c.line_to(px + hw, pt); c.line_to(px + hw*.857, pb)
    c.save(); c.translate(px, pb); c.scale(1, .16); c.arc(0, 0, hw*.857, 0, math.pi); c.restore()
    c.close_path()
    pg = cairo.LinearGradient(px - hw, 0, px + hw, 0)
    pg.add_color_stop_rgb(0, .07, .07, .08); pg.add_color_stop_rgb(.45, .20, .19, .22); pg.add_color_stop_rgb(1, .06, .06, .07)
    c.set_source(pg); c.fill()
    for f in (.3, .57, .8):
        y = pt + (pb - pt)*f; w = hw*(1 - .143*f) - 3
        c.save(); c.translate(px, y); c.scale(1, .16); c.arc(0, 0, w, 0, math.pi); c.restore()
        c.set_source_rgba(1, 1, 1, .09); c.set_line_width(2); c.stroke()
    c.save(); c.translate(px, pt); c.scale(1, .16); c.arc(0, 0, hw, 0, 6.3); c.restore(); c.set_source_rgb(.16, .12, .09); c.fill()
    c.save(); c.translate(px, pt); c.scale(1, .16); c.arc(0, 0, hw, 0, 6.3); c.restore()
    c.set_source_rgba(1, 1, 1, .10); c.set_line_width(2); c.stroke()

def icon(name, berry, clusters, bseed, leaves):
    LEAF[:] = leaves
    s, c = surf(1024, 1024)
    c.translate(256, 300)                        # big canvas so no leaf is cut off
    pt, pb, hw = 414, 488, 92
    lift = 40                                    # canopy sits above the soil so the stem shows
    bag_body(c, 256, pt, pb, hw)
    c.move_to(256, pt + 2); c.line_to(256, pt - lift - 10)
    c.set_source_rgb(.28, .24, .12); c.set_line_width(175*0.05); c.stroke()
    c.save(); c.translate(256, pt + 2); c.scale(1, .3); c.arc(0, 0, 10, 0, 6.3); c.restore(); c.set_source_rgba(0, 0, 0, .35); c.fill()
    plant(c, 256, pt - lift, 360, 170, berry, 3, clusters, bseed)
    s.write_to_png(f'{OUT}/{name}.png')
for k, (berry, own) in STR.items():
    icon(k, berry, 3*GENES[k].count('Y'), 100 + own*7, ORIG)
greens = [l for l in ORIG if not (l[0] > l[1])]
icon('home_grown', (0, 0, 0), 0, 1, [l if not (l[0] > l[1]) else greens[i % len(greens)] for i, l in enumerate(ORIG)])
from PIL import Image
names = list(STR) + ['home_grown']
sh = Image.new('RGBA', (7*260, 270), (70, 70, 72, 255))
for i, n in enumerate(names):
    im = Image.open(f'{OUT}/{n}.png').resize((256, 256)); sh.alpha_composite(im, (i*260, 6))
sh.save(f'{OUT}/sheet.png'); print('ok')
