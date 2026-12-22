# Draws the Dealer PC's parody app icons (128x128): ScrapCoin, GrowTube, Weedle Maps, Snitch.chat.
from PIL import Image, ImageDraw, ImageFont
import os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
SS = 4; N = 128 * SS
B = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
leaf_src = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')

def save(im, name): im.resize((128, 128), Image.LANCZOS).save(os.path.join(D, name))
def leaf(size, col):
    m = leaf_src.split()[3].resize((size, size), Image.LANCZOS)
    t = Image.new('RGBA', (size, size), col); t.putalpha(m); return t

# ScrapCoin: a gold coin with an empty middle; in game Rust's own scrap icon is drawn in the middle
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([8*SS, 8*SS, 120*SS, 120*SS], fill=(150, 95, 20, 255))
d.ellipse([12*SS, 10*SS, 116*SS, 114*SS], fill=(240, 180, 50, 255))
d.ellipse([24*SS, 22*SS, 104*SS, 102*SS], outline=(190, 130, 30, 255), width=5*SS)
save(im, 'app_wallet.png')

# GrowTube: rounded green screen with a play button
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle([6*SS, 24*SS, 122*SS, 104*SS], radius=24*SS, fill=(110, 190, 40, 255))
d.polygon([(50*SS, 44*SS), (50*SS, 84*SS), (86*SS, 64*SS)], fill=(255, 255, 255, 255))
save(im, 'app_tube.png')

# Weedle Maps: a map pin with a leaf in it
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([24*SS, 8*SS, 104*SS, 88*SS], fill=(155, 227, 58, 255))
d.polygon([(30*SS, 66*SS), (98*SS, 66*SS), (64*SS, 122*SS)], fill=(155, 227, 58, 255))
d.ellipse([38*SS, 22*SS, 90*SS, 74*SS], fill=(24, 21, 29, 255))
l = leaf(40*SS, (155, 227, 58, 255)); im.alpha_composite(l, (44*SS, 28*SS))
save(im, 'app_maps.png')

# Pisscord: a yellow rounded square with a speech bubble and a drip
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle([6*SS, 6*SS, 122*SS, 122*SS], radius=34*SS, fill=(236, 200, 40, 255))
d.rounded_rectangle([28*SS, 32*SS, 100*SS, 82*SS], radius=18*SS, fill=(255, 255, 255, 255))
d.polygon([(44*SS, 78*SS), (60*SS, 80*SS), (40*SS, 96*SS)], fill=(255, 255, 255, 255))
d.ellipse([46*SS, 48*SS, 56*SS, 58*SS], fill=(236, 200, 40, 255)); d.ellipse([72*SS, 48*SS, 82*SS, 58*SS], fill=(236, 200, 40, 255))
d.polygon([(92*SS, 84*SS), (86*SS, 100*SS), (98*SS, 100*SS)], fill=(255, 255, 255, 255)); d.ellipse([86*SS, 94*SS, 98*SS, 106*SS], fill=(255, 255, 255, 255))
save(im, 'app_chat.png')

# avatar: a plain white circle, tinted per user in game
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); ImageDraw.Draw(im).ellipse([4*SS, 4*SS, 124*SS, 124*SS], fill=(255, 255, 255, 255))
save(im, 'app_avatar.png')

# Design-canvas stand-in for Rust's scrap icon (the game draws its own icon in game): a little pile of grey metal bits
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for pts, col in [([(20,86),(56,60),(70,96),(34,108)], (120,124,130)), ([(50,50),(92,40),(100,74),(60,84)], (150,154,160)),
                 ([(66,82),(108,72),(112,102),(74,110)], (100,104,110)), ([(28,58),(50,44),(58,62),(36,74)], (170,172,176))]:
    d.polygon([(x*SS, y*SS) for x, y in pts], fill=col + (255,), outline=(60, 62, 66, 255))
d.ellipse([78*SS, 50*SS, 94*SS, 66*SS], fill=(90, 94, 100, 255)); d.ellipse([83*SS, 55*SS, 89*SS, 61*SS], fill=(150, 154, 160, 255))
im.resize((128, 128), Image.LANCZOS).save(os.path.join(os.path.dirname(__file__), 'canvas_scrap.png'))  # canvas only
