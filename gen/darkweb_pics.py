# DuckDuckDank's made-up dark-web photos and video thumbnails.
# Photos (160x90, at 2x): screenshots of a market's homepage, a vendor page, a login screen and a listing, each in
# three colour schemes. A blank square at the top left (x 6-22, y 6-22 at 1x) is where the plugin puts the site's icon.
# Video thumbnails (128x72, at 2x): one per kind of made-up video, GrowTube-style marker text; the site's icon goes
# at the top right (x 104-122, y 6-24 at 1x).
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import os, math
here = os.path.dirname(__file__); D = os.path.join(here, '..', 'images')
MK = os.path.join(here, 'PermanentMarker-Regular.ttf'); SANS = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
SCHEMES = [  # page, panel, line, accent, text
    ((20, 22, 28), (34, 37, 46), (58, 63, 74), (155, 227, 58), (230, 230, 236)),
    ((14, 20, 40), (26, 34, 66), (44, 56, 100), (232, 184, 74), (226, 230, 245)),
    ((24, 14, 18), (44, 24, 30), (74, 40, 48), (255, 106, 106), (240, 226, 228))]
BUDS = ['buds_og_kush.png', 'buds_blue_dream.png', 'buds_purple_haze.png', 'buds_sour_diesel.png', 'buds_white_widow.png', 'buds_northern_lights.png']
W, H = 320, 180
def base(s):
    page, panel, line, acc, txt = s
    im = Image.new('RGBA', (W, H), page + (255,)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 34], fill=panel); d.line([0, 34, W, 34], fill=line, width=2)
    d.rectangle([12, 12, 44, 44], fill=page)                       # the icon's spot (a dark square, the icon covers it)
    d.rounded_rectangle([52, 14, 132, 24], radius=4, fill=txt)     # site name
    for k in range(3): d.rounded_rectangle([190 + k * 40, 13, 222 + k * 40, 23], radius=5, fill=line)   # nav
    return im, d
def bud(im, i, size, xy):
    p = Image.open(os.path.join(D, BUDS[i % len(BUDS)])).convert('RGBA').resize((size, size), Image.LANCZOS); im.alpha_composite(p, xy)
def bars(d, x, y, widths, col, h=6, gap=12):
    for k, w in enumerate(widths): d.rounded_rectangle([x, y + k * gap, x + w, y + k * gap + h], radius=3, fill=col)
def save(im, name):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, W - 1, H - 1], radius=10, fill=255)
    im = im.convert('RGB').convert('RGBA'); im.putalpha(m); im.save(os.path.join(D, name))
for n, s in enumerate(SCHEMES):
    page, panel, line, acc, txt = s
    # homepage: a banner and a grid of listings
    im, d = base(s)
    d.rounded_rectangle([12, 44, 308, 70], radius=6, fill=panel); bars(d, 22, 52, [150], acc, 8)
    for k in range(6):
        x, y = 12 + (k % 3) * 100, 78 + (k // 3) * 50
        d.rounded_rectangle([x, y, x + 94, y + 44], radius=6, fill=panel); bud(im, k + n, 34, (x + 4, y + 5)); bars(d, x + 42, y + 10, [44, 30], txt, 5, 10); bars(d, x + 42, y + 30, [24], acc, 5)
    save(im, f'photo_home_{n}.png')
    # vendor page: avatar, stars, feedback rows
    im, d = base(s)
    d.ellipse([16, 48, 76, 108], fill=panel, outline=acc, width=3); d.ellipse([36, 60, 56, 80], fill=line); d.pieslice([26, 80, 66, 120], 180, 360, fill=line)
    bars(d, 90, 54, [120, 80], txt, 8, 16)
    for k in range(5):
        cx, cy = 96 + k * 18, 96; pts = [(cx + 7 * math.cos(-math.pi / 2 + j * math.pi / 5) * (1 if j % 2 == 0 else .45), cy + 7 * math.sin(-math.pi / 2 + j * math.pi / 5) * (1 if j % 2 == 0 else .45)) for j in range(10)]
        d.polygon(pts, fill=(255, 205, 70))
    for k in range(3):
        y = 120 + k * 18; d.rounded_rectangle([12, y, 308, y + 14], radius=4, fill=panel); d.text((18, y), '+', font=ImageFont.truetype(SANS, 12), fill=(155, 227, 58)); bars(d, 34, y + 4, [140 - k * 30], txt, 5)
    save(im, f'photo_vendor_{n}.png')
    # login screen: two boxes, a captcha and a button
    im, d = base(s)
    d.rounded_rectangle([90, 44, 230, 172], radius=8, fill=panel)
    bars(d, 110, 52, [60], txt, 6)
    for k in range(2): d.rounded_rectangle([104, 66 + k * 22, 216, 82 + k * 22], radius=4, fill=page, outline=line)
    d.rounded_rectangle([104, 112, 216, 140], radius=4, fill=(235, 235, 235))
    f = ImageFont.truetype(SANS, 16)
    for k, ch in enumerate('X7kQ2'): d.text((112 + k * 20, 115 + (k % 2) * 4), ch, font=f, fill=(40, 40, 60))
    d.line([108, 132, 212, 118], fill=(120, 120, 140), width=2)
    d.rounded_rectangle([104, 148, 216, 164], radius=6, fill=acc)
    save(im, f'photo_login_{n}.png')
    # listing: a big product photo, title, price, buy button
    im, d = base(s)
    d.rounded_rectangle([12, 44, 132, 168], radius=8, fill=panel); bud(im, n * 2 + 1, 100, (22, 56))
    bars(d, 146, 50, [150, 110], txt, 9, 18); bars(d, 146, 92, [70], acc, 12)
    bars(d, 146, 116, [160, 140, 120], line, 5, 10)
    d.rounded_rectangle([146, 148, 236, 168], radius=8, fill=acc)
    save(im, f'photo_listing_{n}.png')

# video thumbnails (GrowTube style)
W, H = 256, 144
def vbg(c1, c2):
    im = Image.new('RGB', (W, H)); d = ImageDraw.Draw(im)
    for x in range(W): t = x / W; d.line([x, 0, x, H], fill=tuple(int(a + (b - a) * t) for a, b in zip(c1, c2)))
    return im.convert('RGBA')
def text(im, xy, s, size, col, anchor='la', stroke=5):
    ImageDraw.Draw(im).text(xy, s, font=ImageFont.truetype(MK, size), fill=col, anchor=anchor, stroke_width=stroke, stroke_fill=(14, 11, 18))
def pic(im, name, size, xy):
    p = Image.open(os.path.join(D, name)).convert('RGBA').resize((size, size), Image.LANCZOS)
    sh = Image.new('RGBA', p.size, (0, 0, 0, 0)); sh.putalpha(p.split()[3].point(lambda v: int(v * .6)))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(4)), (xy[0] + 4, xy[1] + 5)); im.alpha_composite(p, xy)
def vsave(im, n):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, W - 1, H - 1], radius=12, fill=255)
    im = im.convert('RGB').convert('RGBA'); im.putalpha(m); im.save(os.path.join(D, f'vid_{n}.png'))
def ring(im, x, y, r, col=(255, 70, 70)): ImageDraw.Draw(im).ellipse([x - r, y - r, x + r, y + r], outline=col, width=6)
def arrow(im, x0, y0, x1, y1, col=(255, 70, 70)):
    d = ImageDraw.Draw(im); d.line([x0, y0, x1, y1], fill=col, width=8); a = math.atan2(y1 - y0, x1 - x0)
    d.polygon([(x1 + 15 * math.cos(a), y1 + 15 * math.sin(a)), (x1 + 14 * math.cos(a + 2.4), y1 + 14 * math.sin(a + 2.4)), (x1 + 14 * math.cos(a - 2.4), y1 + 14 * math.sin(a - 2.4))], fill=col)
# 0 Is it legit?
im = vbg((40, 24, 60), (14, 20, 40)); text(im, (196, 82), '?', 120, (255, 205, 70), 'mm', 7); ring(im, 196, 80, 52)
text(im, (12, 40), 'LEGIT', 44, (155, 227, 58)); text(im, (12, 92), 'OR NOT?', 30, (243, 239, 250)); vsave(im, 0)
# 1 Walkthrough: a laptop and an arrow
im = vbg((20, 40, 30), (40, 24, 60)); d = ImageDraw.Draw(im)
d.rounded_rectangle([150, 50, 236, 108], radius=6, fill=(30, 30, 40), outline=(200, 200, 210), width=4); d.polygon([(138, 112), (248, 112), (238, 122), (148, 122)], fill=(200, 200, 210))
d.rectangle([160, 60, 226, 66], fill=(155, 227, 58)); d.rectangle([160, 74, 210, 78], fill=(120, 120, 140)); d.rectangle([160, 84, 218, 88], fill=(120, 120, 140))
text(im, (12, 30), 'HOW', 46, (243, 239, 250)); text(im, (12, 82), 'TO', 46, (155, 227, 58)); arrow(im, 96, 120, 140, 96); vsave(im, 1)
# 2 Got seized?!: the FIB seal
im = vbg((60, 10, 14), (14, 20, 40)); pic(im, 'fib_seal.png', 104, (144, 22))
text(im, (10, 38), 'SEIZED', 40, (255, 90, 90)); text(im, (10, 90), '?!', 46, (243, 239, 250)); vsave(im, 2)
# 3 Exit scam: coins flying away, an arrow down
im = vbg((40, 30, 10), (40, 14, 20)); d = ImageDraw.Draw(im)
for k, (x, y) in enumerate([(168, 30), (204, 56), (178, 84), (220, 100)]): d.ellipse([x, y, x + 34, y + 34], fill=(232, 184, 74), outline=(120, 80, 20), width=4); d.text((x + 10, y + 5), 'S', font=ImageFont.truetype(SANS, 20), fill=(120, 80, 20))
text(im, (10, 34), 'EXIT', 44, (243, 239, 250)); text(im, (10, 86), 'SCAM', 44, (255, 90, 90)); arrow(im, 130, 30, 130, 108); vsave(im, 3)
# 4 vs Silk Road
im = vbg((20, 22, 28), (31, 74, 34)); pic(im, 'site_silkroad.png', 80, (162, 38))
text(im, (110, 72), 'VS', 46, (255, 205, 70), 'mm', 6); text(im, (10, 112), 'WHICH IS BETTER?', 18, (243, 239, 250), 'ls', 4); vsave(im, 4)
# 5 A whole wipe
im = vbg((40, 24, 60), (60, 20, 70)); d = ImageDraw.Draw(im)
d.rounded_rectangle([160, 30, 236, 112], radius=8, fill=(243, 239, 250)); d.rectangle([160, 30, 236, 50], fill=(255, 90, 90))
d.text((198, 82), '30', font=ImageFont.truetype(SANS, 34), fill=(30, 24, 40), anchor='mm')
text(im, (10, 38), '1 WHOLE', 30, (243, 239, 250)); text(im, (10, 84), 'WIPE', 46, (155, 227, 58)); vsave(im, 5)
print('ok')
# the "logo" photo's backing: a plain rounded tile (the site's icon goes on it)
im = Image.new('RGBA', (320, 180), (0, 0, 0, 0)); ImageDraw.Draw(im).rounded_rectangle([0, 0, 319, 179], radius=10, fill=(42, 36, 51, 255)); im.save(os.path.join(D, 'photo_logo.png'))
# Time To Kill's contract rows (470x34 at 2x): a rounded tile
im = Image.new('RGBA', (940, 68), (0, 0, 0, 0)); ImageDraw.Draw(im).rounded_rectangle([0, 0, 939, 67], radius=16, fill=(42, 36, 51, 255)); im.save(os.path.join(D, 'hit_row.png'))
