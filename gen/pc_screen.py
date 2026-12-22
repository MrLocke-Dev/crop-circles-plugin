# Draws images/pc_screen.png: a full-screen computer monitor like Rust's own Computer Station screen (dark bezel,
# rounded screen), with our panel background on the screen and a title bar. Made for 1280x720 UI units at 1.5x and
# stretched to fill the player's screen. Every pixel is solid.
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
import os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 1.5
W, H = int(1280 * S), int(720 * S)
SX0, SY0, SX1, SY1 = 67, 33, 1213, 690   # screen, in UI units (where Rust's own screen sits)
TASKBAR = 36                              # taskbar height, along the bottom of the glass

im = Image.new('RGB', (W, H), (14, 14, 13))
# bezel: dark plastic, a little lighter towards the screen
bez = Image.new('L', (W, H), 0)
ImageDraw.Draw(bez).rounded_rectangle([int((SX0 - 40) * S), int((SY0 - 26) * S), int((SX1 + 40) * S), int((SY1 + 24) * S)], radius=int(34 * S), fill=255)
bez = bez.filter(ImageFilter.GaussianBlur(40 * S))
im.paste(Image.new('RGB', (W, H), (34, 34, 32)), (0, 0), bez)
d = ImageDraw.Draw(im)
# inner lip around the glass
d.rounded_rectangle([int((SX0 - 6) * S), int((SY0 - 6) * S), int((SX1 + 6) * S), int((SY1 + 6) * S)], radius=int(26 * S), fill=(52, 51, 48))
d.rounded_rectangle([int((SX0 - 3) * S), int((SY0 - 3) * S), int((SX1 + 3) * S), int((SY1 + 3) * S)], radius=int(24 * S), fill=(8, 8, 9))
# screen: the welcome panel's background, between its header and footer lines
fr = Image.open(os.path.join(D, 'frame.png')).convert('RGB')
u = fr.width / 1040
sw, sh = int((SX1 - SX0) * S), int((SY1 - SY0) * S)
glass = fr.crop((int(20 * u), int(92 * u), int(1020 * u), int(540 * u))).resize((sw, sh), Image.LANCZOS)
glass = ImageEnhance.Brightness(glass).enhance(1.7)  # the desktop wallpaper, a bit brighter than the app window
gd = ImageDraw.Draw(glass)
# taskbar
gd.rectangle([0, sh - int(TASKBAR * S), sw, sh], fill=(18, 15, 23))
gd.rectangle([0, sh - int(TASKBAR * S), sw, sh - int(TASKBAR * S) + max(1, int(S))], fill=(53, 48, 61))
mask = Image.new('L', (sw * 4, sh * 4), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, sw * 4 - 1, sh * 4 - 1], radius=int(22 * S * 4), fill=255)
mask = mask.resize((sw, sh), Image.LANCZOS)
im.paste(glass, (int(SX0 * S), int(SY0 * S)), mask)
# power light on the bezel
d.ellipse([int(1180 * S), int(700 * S), int(1186 * S), int(706 * S)], fill=(155, 227, 58))
im.save(os.path.join(D, 'pc_screen.png'))

# ---- the app window (fixed size, centred on the desktop): 812x496 UI units
WW, WH, TB = 812, 496, 32
k = S * 4
win = Image.new('RGBA', (int(WW * k), int(WH * k)), (0, 0, 0, 0))
wd = ImageDraw.Draw(win)
wd.rounded_rectangle([0, 0, win.width - 1, win.height - 1], radius=int(10 * k), fill=(70, 64, 80, 255))
wd.rounded_rectangle([int(1 * k), int(1 * k), win.width - 1 - int(1 * k), win.height - 1 - int(1 * k)], radius=int(9 * k), fill=(24, 21, 29, 255))
win = win.resize((int(WW * S), int(WH * S)), Image.LANCZOS)
# window body: plain dark, a touch lighter at the top
bw, bh = int((WW - 2) * S), int((WH - TB - 1) * S)
body = Image.new('RGB', (bw, bh))
bd = ImageDraw.Draw(body)
for yy in range(bh):
    t = yy / bh
    bd.line([0, yy, bw, yy], fill=(int(30 - 12 * t), int(24 - 9 * t), int(40 - 16 * t)))
bm = Image.new('L', (body.width * 4, body.height * 4), 0)
ImageDraw.Draw(bm).rounded_rectangle([0, -40 * 4, bm.width - 1, bm.height - 1], radius=int(9 * S * 4), fill=255)
bm = bm.resize(body.size, Image.LANCZOS)
win.paste(body, (int(1 * S), int(TB * S)), bm)
wd = ImageDraw.Draw(win)
wd.rectangle([int(1 * S), int(TB * S) - 1, int((WW - 1) * S), int(TB * S)], fill=(53, 48, 61, 255))
# minimise, maximise, close glyphs (the close one is a button in game)
g = (217, 207, 234, 255); lw = max(1, int(1.2 * S))
cx = WW - 46 * 3 + 23; wd.line([int((cx - 6) * S), int(16 * S), int((cx + 6) * S), int(16 * S)], fill=g, width=lw)
cx = WW - 46 * 2 + 23; wd.rectangle([int((cx - 5) * S), int(11 * S), int((cx + 5) * S), int(21 * S)], outline=g, width=lw)
cx = WW - 46 + 23
wd.line([int((cx - 5) * S), int(11 * S), int((cx + 5) * S), int(21 * S)], fill=g, width=lw)
wd.line([int((cx - 5) * S), int(21 * S), int((cx + 5) * S), int(11 * S)], fill=g, width=lw)
win.save(os.path.join(D, 'pc_window.png'))

# ---- the window's minimise / maximise / close glyphs on their own, for the maximised window
# glyphs only, on a clear background, so the maximised window's rounded corner shows through
wb = Image.new('RGBA', (int(138 * S), int(30 * S)), (0, 0, 0, 0))
bd3 = ImageDraw.Draw(wb)
def gx(x): return int(x * S)
cy = 15  # 16 in the window, less the 1 unit border this sits under
cx = 23; bd3.line([gx(cx - 6), gx(cy), gx(cx + 6), gx(cy)], fill=g, width=lw)
cx = 69; bd3.rectangle([gx(cx - 5), gx(cy - 5), gx(cx + 5), gx(cy + 5)], outline=g, width=lw)
cx = 115
bd3.line([gx(cx - 5), gx(cy - 5), gx(cx + 5), gx(cy + 5)], fill=g, width=lw)
bd3.line([gx(cx - 5), gx(cy + 5), gx(cx + 5), gx(cy - 5)], fill=g, width=lw)
wb.save(os.path.join(D, 'win_buttons.png'))

# ---- the maximised window: fills the desktop (the glass above the taskbar), top corners round like the glass
MW, MH = SX1 - SX0, (SY1 - TASKBAR) - SY0
mx = Image.new('RGBA', (int(MW * k), int(MH * k)), (0, 0, 0, 0))
md = ImageDraw.Draw(mx)
r = int(22 * k)
md.rounded_rectangle([0, 0, mx.width - 1, mx.height - 1 + r], radius=r, fill=(70, 64, 80, 255))
md.rounded_rectangle([int(1 * k), int(1 * k), mx.width - 1 - int(1 * k), mx.height - 1 + r], radius=r - int(1 * k), fill=(24, 21, 29, 255))
mx = mx.resize((int(MW * S), int(MH * S)), Image.LANCZOS)
bw2, bh2 = int((MW - 2) * S), int((MH - TB - 1) * S)
body2 = Image.new('RGB', (bw2, bh2))
bd2 = ImageDraw.Draw(body2)
for yy in range(bh2):
    t = yy / bh2
    bd2.line([0, yy, bw2, yy], fill=(int(30 - 12 * t), int(24 - 9 * t), int(40 - 16 * t)))
mx.paste(body2, (int(1 * S), int(TB * S)))
ImageDraw.Draw(mx).rectangle([int(1 * S), int(TB * S) - 1, int((MW - 1) * S), int(TB * S)], fill=(53, 48, 61, 255))
mx.save(os.path.join(D, 'win_max.png'))
