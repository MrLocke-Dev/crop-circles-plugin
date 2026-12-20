src = open('plants_yield.py').read().split("os.makedirs(OUT")[0].replace("'/tmp/plants_yield'","'/home/claude/gen/out_icons'")
exec(src)
os.makedirs(OUT, exist_ok=True)
GENES = {'og_kush':'YYYYGG','blue_dream':'GGGYYY','purple_haze':'GGGGYY','northern_lights':'YYYHHG','sour_diesel':'GGYYYY','white_widow':'GYYYYH'}
ORIG = list(LEAF)
def bag(c, px, pt, pb, hw):   # same grow bag as the Shop pictures
    c.move_to(px - hw, pt); c.line_to(px + hw, pt); c.line_to(px + hw*.857, pb)
    c.curve_to(px + hw*.29, pb + 6, px - hw*.29, pb + 6, px - hw*.857, pb); c.close_path()
    pg = cairo.LinearGradient(px - hw, 0, px + hw, 0)
    pg.add_color_stop_rgb(0, .07, .07, .08); pg.add_color_stop_rgb(.45, .20, .19, .22); pg.add_color_stop_rgb(1, .06, .06, .07)
    c.set_source(pg); c.fill()
    c.save(); c.translate(px, pt); c.scale(1, .16); c.arc(0, 0, hw, 0, 6.3); c.restore(); c.set_source_rgb(.16, .12, .09); c.fill()
    c.set_source_rgba(1, 1, 1, .08); c.set_line_width(2)
    for f in (.3, .57, .8):
        y = pt + (pb - pt)*f; w = hw*(1 - .143*f)
        c.move_to(px - w + 4, y); c.line_to(px + w - 4, y); c.stroke()
def icon(name, berry, clusters, bseed, leaves):
    LEAF[:] = leaves
    s, c = surf(512, 512)
    pt, pb, hw = 418, 496, 92
    plant(c, 256, pt + 12, 400, 175, berry, 3, clusters, bseed)
    bag(c, 256, pt, pb, hw)
    s.write_to_png(f'{OUT}/{name}.png')
for k, (berry, own) in STR.items():
    icon(k, berry, 3*GENES[k].count('Y'), 100 + own*7, ORIG)
icon('home_grown', (0, 0, 0), 0, 1, [l for l in ORIG if not (l[0] > l[1])])
from PIL import Image
names = list(STR) + ['home_grown']
sh = Image.new('RGBA', (7*260, 270), (70, 70, 72, 255))
for i, n in enumerate(names):
    im = Image.open(f'{OUT}/{n}.png').resize((256, 256)); sh.alpha_composite(im, (i*260, 6))
sh.save(f'{OUT}/sheet.png'); print('ok')
