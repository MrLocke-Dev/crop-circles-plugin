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

# The log-in screen's three cards along the bottom (your SC, players online, the next wipe), at 2x:
#   lock_card.png 180x60 (solid #201B29, #35303D edge)   lock_coin / lock_players / lock_wipe .png  28x28 icons
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2); c.close_path()
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, 360, 120); c = cairo.Context(s)
rr(c, 0, 0, 360, 120, 20); c.set_source_rgb(0x35 / 255, 0x30 / 255, 0x3D / 255); c.fill()
rr(c, 2, 2, 356, 116, 18); c.set_source_rgb(0x20 / 255, 0x1B / 255, 0x29 / 255); c.fill()
s.write_to_png(os.path.join(D, 'lock_card.png'))
Image.open(os.path.join(D, 'app_wallet.png')).convert('RGBA').resize((56, 56), Image.LANCZOS).save(os.path.join(D, 'lock_coin.png'))
G = (155 / 255, 227 / 255, 58 / 255)
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, 56, 56); c = cairo.Context(s); c.set_source_rgb(*G)
c.arc(20, 18, 8, 0, 2 * math.pi); c.fill(); c.arc(38, 20, 6.5, 0, 2 * math.pi); c.fill()
c.arc(20, 44, 14, math.pi, 2 * math.pi); c.fill(); c.arc(39, 44, 11, math.pi, 2 * math.pi); c.fill()
s.write_to_png(os.path.join(D, 'lock_players.png'))
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, 56, 56); c = cairo.Context(s); c.set_source_rgb(*G)
c.set_line_width(5); c.arc(28, 28, 22, 0, 2 * math.pi); c.stroke()
c.set_line_cap(cairo.LINE_CAP_ROUND); c.move_to(28, 14); c.line_to(28, 29); c.line_to(38, 35); c.stroke()
s.write_to_png(os.path.join(D, 'lock_wipe.png'))
print('cards ok')
