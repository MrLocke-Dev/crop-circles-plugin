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

# ScrapCoin: a steel coin stamped with a hex nut (scrap, not weed)
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([8*SS, 8*SS, 120*SS, 120*SS], fill=(88, 92, 100, 255))
d.ellipse([12*SS, 10*SS, 116*SS, 114*SS], fill=(176, 182, 192, 255))
d.ellipse([22*SS, 20*SS, 106*SS, 104*SS], outline=(120, 126, 136, 255), width=4*SS)
import math
hexpts = [(64*SS + 30*SS*math.cos(math.radians(60*i + 30)), 62*SS + 30*SS*math.sin(math.radians(60*i + 30))) for i in range(6)]
d.polygon(hexpts, fill=(96, 102, 112, 255))
d.ellipse([50*SS, 48*SS, 78*SS, 76*SS], fill=(176, 182, 192, 255))
d.ellipse([56*SS, 54*SS, 72*SS, 70*SS], fill=(120, 126, 136, 255))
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
