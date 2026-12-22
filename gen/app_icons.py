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

# ScrapCoin: a gold coin with a leaf
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([8*SS, 8*SS, 120*SS, 120*SS], fill=(150, 95, 20, 255))
d.ellipse([12*SS, 10*SS, 116*SS, 114*SS], fill=(240, 180, 50, 255))
d.ellipse([24*SS, 22*SS, 104*SS, 102*SS], outline=(190, 130, 30, 255), width=5*SS)
l = leaf(64*SS, (150, 95, 20, 255)); im.alpha_composite(l, (32*SS, 30*SS))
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

# Snitch.chat: a purple chat bubble with an eye
im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle([8*SS, 14*SS, 120*SS, 96*SS], radius=28*SS, fill=(170, 100, 230, 255))
d.polygon([(30*SS, 88*SS), (58*SS, 92*SS), (24*SS, 118*SS)], fill=(170, 100, 230, 255))
d.ellipse([34*SS, 38*SS, 94*SS, 74*SS], fill=(255, 255, 255, 255))
d.ellipse([54*SS, 44*SS, 76*SS, 66*SS], fill=(24, 21, 29, 255))
save(im, 'app_snitch.png')
