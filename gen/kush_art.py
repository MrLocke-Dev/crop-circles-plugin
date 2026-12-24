# Kush (a Kick parody on the Dealers PC, showing the map's real cameras): the app icon (128x128) and the camera card
# (640x360, shown 16:9). All solid, no see-through except the icon's corners.
import cairocffi as cairo, math, os, random
D = os.path.join(os.path.dirname(__file__), '..', 'images')
W, H = 640, 360
def rgb(h, a=1): h = h.lstrip('#'); return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)
def fill(c, h, a=1): c.set_source_rgba(*rgb(h, a)); c.fill()
def grad(c, y0, y1, cols):
    g = cairo.LinearGradient(0, y0, 0, y1)
    for i, h in enumerate(cols): g.add_color_stop_rgba(i / (len(cols) - 1), *rgb(h))
    return g
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2); c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
def glow(c, x, y, r, h, a):
    col = rgb(h); g = cairo.RadialGradient(x, y, 0, x, y, r); g.add_color_stop_rgba(0, col[0], col[1], col[2], a); g.add_color_stop_rgba(1, col[0], col[1], col[2], 0)
    c.set_source(g); c.arc(x, y, r, 0, 6.3); c.fill()
def plant(c, x, y, s, h='#3E8E2A', h2='#6FC23A'):
    for k, ang in enumerate((-70, -40, -15, 0, 15, 40, 70)):
        c.save(); c.translate(x, y); c.rotate(math.radians(ang)); L = s * (0.75 + 0.25 * math.cos(math.radians(ang)))
        c.move_to(0, 0); c.curve_to(s * 0.16, -L * 0.3, s * 0.12, -L * 0.75, 0, -L); c.curve_to(-s * 0.12, -L * 0.75, -s * 0.16, -L * 0.3, 0, 0)
        fill(c, h2 if k % 2 else h); c.restore()
def facecam(c, x, y, w, h, shirt, bg='#1B1622'):
    rr(c, x - 3, y - 3, w + 6, h + 6, 10); fill(c, '#53FC18')
    rr(c, x, y, w, h, 8); fill(c, bg)
    c.save(); rr(c, x, y, w, h, 8); c.clip()
    glow(c, x + w * 0.8, y + h * 0.2, w * 0.6, '#7B4BD6', 0.5)
    c.arc(x + w / 2, y + h * 0.42, h * 0.2, 0, 6.3); fill(c, '#D9A27A')            # head
    rr(c, x + w / 2 - h * 0.23, y + h * 0.17, h * 0.46, h * 0.16, h * 0.08); fill(c, '#2B2B2B')   # headset band
    c.arc(x + w / 2 - h * 0.21, y + h * 0.44, h * 0.07, 0, 6.3); fill(c, '#2B2B2B')
    c.arc(x + w / 2, y + h * 1.05, h * 0.42, math.pi, 0); fill(c, shirt)          # shoulders
    c.restore()
def text(c, t, x, y, size, col, bold=True):
    c.select_font_face('DejaVu Sans', 0, 1 if bold else 0); c.set_font_size(size); c.set_source_rgba(*rgb(col)); c.move_to(x, y); c.show_text(t)
def hud(c):
    rr(c, 14, 316, 150, 30, 6); fill(c, '#000000', 0.55)
    rr(c, 20, 324, 100, 8, 4); fill(c, '#333333'); rr(c, 20, 324, 78, 8, 4); fill(c, '#6FC23A')
    rr(c, 20, 336, 100, 5, 2); fill(c, '#333333'); rr(c, 20, 336, 55, 5, 2); fill(c, '#3FA0E8')

# the card every camera uses: a dark CCTV frame with scanlines, a camera and corner marks (the feed itself is Rust's own
# camera view, which CUI can't draw)
s = cairo.ImageSurface(cairo.FORMAT_RGB24, W, H); c = cairo.Context(s); c.set_line_cap(cairo.LINE_CAP_ROUND)
c.set_source(grad(c, 0, H, ['#1C2320', '#0C100E'])); c.paint()
random.seed(420)
for i in range(2500): c.rectangle(random.random() * W, random.random() * H, 2, 2); fill(c, '#FFFFFF', random.random() * 0.06)
for y in range(0, H, 4): c.rectangle(0, y, W, 1); fill(c, '#000000', 0.25)
glow(c, W / 2, H / 2, 260, '#53FC18', 0.08)
c.set_line_width(6); c.set_source_rgba(*rgb('#53FC18', 0.5))
for (x, y, dx, dy) in ((30, 30, 1, 1), (W - 30, 30, -1, 1), (30, H - 30, 1, -1), (W - 30, H - 30, -1, -1)):
    c.move_to(x, y + dy * 40); c.line_to(x, y); c.line_to(x + dx * 40, y); c.stroke()
c.save(); c.translate(W / 2, H / 2 - 10)                      # a wall camera
rr(c, -90, -40, 150, 70, 14); fill(c, '#8A948F'); rr(c, 50, -30, 40, 50, 8); fill(c, '#5E6863')
c.arc(84, -5, 16, 0, 6.3); fill(c, '#1A1F1C'); c.arc(84, -5, 8, 0, 6.3); fill(c, '#53FC18', 0.7)
c.rectangle(-30, 30, 20, 50); fill(c, '#5E6863'); rr(c, -60, 76, 80, 16, 4); fill(c, '#5E6863')
c.restore()
s.write_to_png(os.path.join(D, 'kush_cam.png'))

# icon: a neon green rounded tile with our own K: hand-drawn in the server's marker font, with a small leaf
from PIL import Image, ImageDraw, ImageFont
N = 512; im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle([16, 16, N - 16, N - 16], radius=96, fill=(0x53, 0xFC, 0x18, 255))
f = ImageFont.truetype(os.path.join(os.path.dirname(__file__), 'PermanentMarker-Regular.ttf'), 360)
l, t, r, b = d.textbbox((0, 0), 'K', font=f)
d.text(((N - (r - l)) // 2 - l - 18, (N - (b - t)) // 2 - t + 6), 'K', font=f, fill=(11, 14, 15, 255))
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA').resize((120, 120), Image.LANCZOS)
blk = Image.new('RGBA', leaf.size, (11, 14, 15, 255)); blk.putalpha(leaf.split()[3])
im.alpha_composite(blk, (348, 44))
im.resize((128, 128), Image.LANCZOS).save(os.path.join(D, 'app_kush.png'))

# While a camera plays, the PC is drawn round a hole (the player): the screen picture and the window frame are cut into
# four pieces each that fit round it. Screen units are 1280x720 (the window is centred, the hole is at x 430-1020,
# y 193.5-487.5 of the screen and x 196-786, y 98-392 of the 812x496 window; it stops above Rust's camera name label); pictures are at 1.5x.
scr = Image.open(os.path.join(D, 'pc_screen.png')).convert('RGBA').resize((1920, 1080), Image.LANCZOS)
for name, box in {'top': (0, 0, 1920, 290), 'bottom': (0, 731, 1920, 1080), 'left': (0, 0, 645, 1080), 'right': (1530, 0, 1920, 1080)}.items():   # the sides run full height, so no join shows
    scr.crop(box).save(os.path.join(D, f'kush_scr_{name}.png'))
win = Image.open(os.path.join(D, 'pc_window.png')).convert('RGBA').resize((1218, 744), Image.LANCZOS)
for name, box in {'top': (0, 0, 1218, 147), 'bottom': (0, 588, 1218, 744), 'left': (0, 0, 294, 744), 'right': (1179, 0, 1218, 744)}.items():
    win.crop(box).save(os.path.join(D, f'kush_win_{name}.png'))
