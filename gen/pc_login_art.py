# The Dealer PC's start-up and log-in screens.
#   pc_boot.png    1720x986  the monitor's glass (pc_screen.png from 100,49 to 1820,1035), filled dark for start-up:
#                            cut from the screen picture itself, so the rounded corners and the bezel match exactly
#   pc_avatar.png  240x240   the log-in picture: a dark disc with a green ring and the leaf (shown 120 big)
import cairocffi as cairo, os, math
from PIL import Image, ImageDraw
D = os.path.join(os.path.dirname(__file__), '..', 'images')

scr = Image.open(os.path.join(D, 'pc_screen.png')).convert('RGBA')
boot = scr.crop((100, 49, 1820, 1035))
d = ImageDraw.Draw(boot)
d.rounded_rectangle([3, 3, boot.width - 4, boot.height - 4], radius=20, fill=(15, 13, 20, 255))
boot.save(os.path.join(D, 'pc_boot.png'))

S = 240
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.arc(S / 2, S / 2, S / 2, 0, 2 * math.pi); c.set_source_rgb(155 / 255, 227 / 255, 58 / 255); c.fill()
c.arc(S / 2, S / 2, S / 2 - 8, 0, 2 * math.pi); c.set_source_rgb(32 / 255, 27 / 255, 41 / 255); c.fill()
s.write_to_png('/tmp/pc_avatar.png')
av = Image.open('/tmp/pc_avatar.png').convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA').resize((132, 132), Image.LANCZOS)
av.alpha_composite(leaf, ((S - 132) // 2, (S - 132) // 2 + 4))
av.save(os.path.join(D, 'pc_avatar.png'))
print('ok')

# pc_login.png  1720x986: the log-in (and Hello) background: the wallpaper without the taskbar strip. The wallpaper above
# the taskbar (to y 981) is stretched a little to fill the glass, inside the glass's rounded corners; the bezel stays.
login = scr.crop((100, 49, 1820, 1035))
inner = scr.crop((100, 49, 1820, 981)).resize(login.size, Image.LANCZOS)
mask = Image.new('L', login.size, 0); ImageDraw.Draw(mask).rounded_rectangle([3, 3, login.width - 4, login.height - 4], radius=20, fill=255)
login.paste(inner, (0, 0), mask)
login.save(os.path.join(D, 'pc_login.png'))
print('login ok')

