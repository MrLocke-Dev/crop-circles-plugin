# Draws images/pc_screen.png: a full-screen computer monitor like Rust's own Computer Station screen (dark bezel,
# rounded screen), with our panel background on the screen and a title bar. Made for 1280x720 UI units at 1.5x and
# stretched to fill the player's screen. Every pixel is solid.
from PIL import Image, ImageDraw, ImageFilter
import os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 1.5
W, H = int(1280 * S), int(720 * S)
SX0, SY0, SX1, SY1 = 67, 33, 1213, 690   # screen, in UI units (where Rust's own screen sits)
BAR = 36                                  # title bar height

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
gd = ImageDraw.Draw(glass)
gd.rectangle([0, 0, sw, int(BAR * S)], fill=(20, 17, 25))
gd.rectangle([0, int(BAR * S), sw, int(BAR * S) + max(1, int(S))], fill=(53, 48, 61))
mask = Image.new('L', (sw * 4, sh * 4), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, sw * 4 - 1, sh * 4 - 1], radius=int(22 * S * 4), fill=255)
mask = mask.resize((sw, sh), Image.LANCZOS)
im.paste(glass, (int(SX0 * S), int(SY0 * S)), mask)
# power light on the bezel
d.ellipse([int(1180 * S), int(700 * S), int(1186 * S), int(706 * S)], fill=(155, 227, 58))
im.save(os.path.join(D, 'pc_screen.png'))
