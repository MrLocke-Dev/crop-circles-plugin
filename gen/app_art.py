# Pictures for the Dealer PC's parody apps: a price chart (ScrapCoin), a map (Weedle Maps), and the "you are here" dot.
from PIL import Image, ImageDraw, ImageFilter
import os, math, random
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 2

# ScrapCoin price chart: blue line climbing over a light blue fill, on white
W, H = 740, 120
im = Image.new('RGB', (W*S, H*S), (255, 255, 255)); d = ImageDraw.Draw(im)
random.seed(7); pts = []
for i in range(60):   # a bumpy climb, bottom left to top right
    v = 18 + 80 * (i / 59) ** 1.3 + random.uniform(-7, 7); v = max(10, min(108, v)); pts.append((i * (W - 8) / 59 + 4, H - v))
fill = Image.new('L', im.size, 0); ImageDraw.Draw(fill).polygon([(x*S, y*S) for x, y in pts] + [(pts[-1][0]*S, H*S), (pts[0][0]*S, H*S)], fill=255)
grad = Image.new('RGB', im.size)
for y in range(H*S):
    t = y / (H*S); ImageDraw.Draw(grad).line([0, y, W*S, y], fill=(int(220 + 35*t), int(230 + 25*t), 255))
im.paste(grad, (0, 0), fill)
d.line([(x*S, y*S) for x, y in pts], fill=(0, 82, 255), width=3*S, joint='curve')
im.save(os.path.join(D, 'app_chart.png'))

# Weedle Maps: a stylised island, sea, parks, roads and the map grid (square, so pins land where they are in the world)
N = 440
im = Image.new('RGB', (N*S, N*S), (170, 218, 255)); d = ImageDraw.Draw(im)
random.seed(4)
cx = cy = N*S/2; pts = []
for i in range(48):
    a = i / 48 * 2 * math.pi; r = N*S*0.40 * (1 + 0.08*math.sin(3*a) + 0.05*math.cos(5*a) + random.uniform(-0.02, 0.02))
    pts.append((cx + r*math.cos(a), cy + r*math.sin(a)))
d.polygon(pts, fill=(242, 239, 233))
for _ in range(9):
    x, y = random.uniform(.25, .75)*N*S, random.uniform(.25, .75)*N*S; r = random.uniform(18, 40)*S
    d.ellipse([x-r, y-r*0.7, x+r, y+r*0.7], fill=(206, 234, 196))
for _ in range(7):
    a = (random.uniform(.2, .8)*N*S, random.uniform(.2, .8)*N*S); b = (random.uniform(.2, .8)*N*S, random.uniform(.2, .8)*N*S)
    d.line([a, b], fill=(214, 210, 200), width=7*S); d.line([a, b], fill=(255, 255, 255), width=4*S)
for i in range(1, 12):
    p = i * N*S / 12; d.line([p, 0, p, N*S], fill=(200, 200, 205), width=1); d.line([0, p, N*S, p], fill=(200, 200, 205), width=1)
im = im.resize((N*S, N*S)); im.save(os.path.join(D, 'app_map.png'))

# "you are here": blue dot with a white ring
im = Image.new('RGBA', (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([4, 4, 60, 60], fill=(255, 255, 255, 255)); d.ellipse([12, 12, 52, 52], fill=(66, 133, 244, 255))
im.save(os.path.join(D, 'app_you.png'))
