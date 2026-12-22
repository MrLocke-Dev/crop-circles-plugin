# Pictures for the Dealer PC's parody apps, in the plugin's dark purple theme: the map (Weedle Maps) and the "you are here" dot.
from PIL import Image, ImageDraw, ImageFilter
import os, math, random
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 2


# Weedle Maps: a stylised island, sea, parks, roads and the map grid (square, so pins land where they are in the world)
N = 440
im = Image.new('RGB', (N*S, N*S), (18, 15, 24)); d = ImageDraw.Draw(im)
random.seed(4)
cx = cy = N*S/2; pts = []
for i in range(48):
    a = i / 48 * 2 * math.pi; r = N*S*0.40 * (1 + 0.08*math.sin(3*a) + 0.05*math.cos(5*a) + random.uniform(-0.02, 0.02))
    pts.append((cx + r*math.cos(a), cy + r*math.sin(a)))
d.polygon(pts, fill=(42, 36, 51))
for _ in range(9):
    x, y = random.uniform(.25, .75)*N*S, random.uniform(.25, .75)*N*S; r = random.uniform(18, 40)*S
    d.ellipse([x-r, y-r*0.7, x+r, y+r*0.7], fill=(38, 64, 42))
for _ in range(7):
    a = (random.uniform(.2, .8)*N*S, random.uniform(.2, .8)*N*S); b = (random.uniform(.2, .8)*N*S, random.uniform(.2, .8)*N*S)
    d.line([a, b], fill=(30, 26, 37), width=7*S); d.line([a, b], fill=(84, 76, 98), width=4*S)
for i in range(1, 12):
    p = i * N*S / 12; d.line([p, 0, p, N*S], fill=(58, 51, 69), width=1); d.line([0, p, N*S, p], fill=(58, 51, 69), width=1)
im = im.resize((N*S, N*S)); im.save(os.path.join(D, 'app_map.png'))

# "you are here": blue dot with a white ring
im = Image.new('RGBA', (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([4, 4, 60, 60], fill=(243, 239, 250, 255)); d.ellipse([12, 12, 52, 52], fill=(155, 227, 58, 255))
im.save(os.path.join(D, 'app_you.png'))
