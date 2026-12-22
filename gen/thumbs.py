# GrowTube video covers (16:9, 400x224 at 2x of 200x112) in the plugin's colours, YouTube-thumbnail style:
# a bold picture, big outlined marker text, an arrow or a circle. Also the search icon.
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import os, math
D = os.path.join(os.path.dirname(__file__), '..', 'images')
MK = os.path.join(os.path.dirname(__file__), 'PermanentMarker-Regular.ttf')
W, H = 400, 224

def bg(c1, c2):
    im = Image.new('RGB', (W, H)); d = ImageDraw.Draw(im)
    for x in range(W):
        t = x / W; d.line([x, 0, x, H], fill=tuple(int(a + (b - a) * t) for a, b in zip(c1, c2)))
    return im.convert('RGBA')
def pic(im, name, size, xy, rot=0):
    p = Image.open(os.path.join(D, name)).convert('RGBA').resize((size, size), Image.LANCZOS)
    if rot: p = p.rotate(rot, expand=True, resample=Image.BICUBIC)
    sh = Image.new('RGBA', p.size, (0, 0, 0, 0)); sh.putalpha(p.split()[3].point(lambda v: int(v * .6)))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(6)), (xy[0] + 6, xy[1] + 8)); im.alpha_composite(p, xy)
def text(im, xy, s, size, col, anchor='la', stroke=7):
    d = ImageDraw.Draw(im); f = ImageFont.truetype(MK, size)
    d.text(xy, s, font=f, fill=col, anchor=anchor, stroke_width=stroke, stroke_fill=(14, 11, 18))
def arrow(im, x0, y0, x1, y1, col=(255, 70, 70)):
    d = ImageDraw.Draw(im); d.line([x0, y0, x1, y1], fill=col, width=12)
    a = math.atan2(y1 - y0, x1 - x0)
    d.polygon([(x1 + 22 * math.cos(a), y1 + 22 * math.sin(a)), (x1 + 20 * math.cos(a + 2.4), y1 + 20 * math.sin(a + 2.4)), (x1 + 20 * math.cos(a - 2.4), y1 + 20 * math.sin(a - 2.4))], fill=col)
def ring(im, x, y, r, col=(255, 70, 70)):
    ImageDraw.Draw(im).ellipse([x - r, y - r, x + r, y + r], outline=col, width=8)
def save(im, n): im.convert('RGB').save(os.path.join(D, n))

# 1 Planter boxes 101
im = bg((40, 24, 60), (20, 60, 30)); pic(im, 'strain_og_kush.png', 230, (180, -6)); ring(im, 296, 110, 92)
text(im, (16, 30), 'BIG', 70, (155, 227, 58)); text(im, (16, 108), 'YIELDS', 54, (243, 239, 250)); save(im, 'tube_1.png')
# 2 Never let them dry out: a fat water drop
im = bg((18, 40, 80), (40, 24, 60)); d = ImageDraw.Draw(im)
d.ellipse([250, 70, 370, 190], fill=(70, 160, 255)); d.polygon([(310, 0), (252, 112), (368, 112)], fill=(70, 160, 255)); d.ellipse([276, 96, 300, 120], fill=(200, 230, 255))
pic(im, 'strain_blue_dream.png', 150, (150, 70)); text(im, (14, 20), "DON'T LET", 44, (243, 239, 250)); text(im, (14, 76), 'IT DRY!', 62, (90, 180, 255)); arrow(im, 70, 200, 160, 176); save(im, 'tube_2.png')
# 3 Light and heat hacks: a grow light with a glow
im = bg((60, 30, 90), (20, 16, 30)); g = Image.new('L', (W, H), 0); ImageDraw.Draw(g).polygon([(210, 30), (390, 30), (420, H), (180, H)], fill=150)
im.paste(Image.new('RGBA', (W, H), (210, 140, 255, 255)), (0, 0), g.filter(ImageFilter.GaussianBlur(26)))
d = ImageDraw.Draw(im); d.rounded_rectangle([200, 16, 400, 34], radius=8, fill=(230, 190, 255))
pic(im, 'strain_purple_haze.png', 170, (216, 54)); text(im, (14, 34), 'LIGHT', 64, (255, 220, 90)); text(im, (14, 112), 'HACKS', 58, (243, 239, 250)); save(im, 'tube_3.png')
# 4 Genes explained: gene letter tiles
im = bg((24, 20, 34), (46, 30, 70)); d = ImageDraw.Draw(im)
f = ImageFont.truetype(MK, 44)
for i, (ch, col) in enumerate([('G', (155, 227, 58)), ('Y', (155, 227, 58)), ('H', (155, 227, 58)), ('W', (255, 110, 110)), ('X', (255, 110, 110))]):
    x = 20 + i * 74; d.rounded_rectangle([x, 128, x + 62, 190], radius=10, fill=(32, 27, 41), outline=col, width=4); d.text((x + 31, 160), ch, font=f, fill=col, anchor='mm')
text(im, (16, 14), 'GENES', 66, (243, 239, 250)); text(im, (262, 30), '101', 60, (155, 227, 58)); save(im, 'tube_4.png')
# 5 Clones worth it: a clone pack and money talk
im = bg((20, 50, 26), (40, 24, 60)); pic(im, 'clone_blue_dream.png', 170, (214, 26), rot=-8); pic(im, 'buds_blue_dream.png', 90, (150, 120))
text(im, (14, 26), 'CLONES', 60, (155, 227, 58)); text(im, (14, 100), '= SCRAP', 50, (255, 220, 90)); ring(im, 300, 112, 96, (255, 220, 90)); save(im, 'tube_5.png')
# 6 Sell like a pro: the dealer PC screen and buds
im = bg((40, 24, 60), (60, 20, 40)); pc = Image.open(os.path.join(D, 'pc_screen.png')).convert('RGBA').resize((210, 118), Image.LANCZOS)
im.alpha_composite(pc, (178, 60)); pic(im, 'buds_og_kush.png', 96, (290, 116)); pic(im, 'buds_sour_diesel.png', 84, (200, 128))
text(im, (14, 16), 'SELL LIKE', 46, (243, 239, 250)); text(im, (14, 70), 'A PRO', 64, (155, 227, 58)); arrow(im, 140, 190, 200, 160); save(im, 'tube_6.png')

# search icon: a magnifier
im = Image.new('RGBA', (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([8, 8, 40, 40], outline=(243, 239, 250, 255), width=6); d.line([36, 36, 56, 56], fill=(243, 239, 250, 255), width=7)
im.save(os.path.join(D, 'app_search.png'))
