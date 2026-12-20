import cairocffi as cairo, numpy as np, os, shutil
from PIL import Image
IMG = '/home/claude/crop-circles-plugin/images'
BK = '/home/claude/gen/opaque/originals'
os.makedirs(BK, exist_ok=True)
# panel background without leaves, at 1.5x (same as frame.png)
W, H = 1560, 900
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
g = cairo.LinearGradient(0, 0, 0, H); g.add_color_stop_rgb(0, .10, .07, .14); g.add_color_stop_rgb(1, .06, .05, .08)
c.rectangle(0, 0, W, H); c.set_source(g); c.fill()
rg = cairo.RadialGradient(W*.55, -80, 0, W*.55, -80, 700); rg.add_color_stop_rgba(0, .63, .42, 1.0, .22); rg.add_color_stop_rgba(1, .63, .42, 1.0, 0)
c.rectangle(0, 0, W, H); c.set_source(rg); c.fill()
bg = np.frombuffer(s.get_data(), np.uint8).reshape(H, W, 4)[..., [2, 1, 0]].astype(float)
def mean(x, y, w, h):  # panel coords
    return bg[int(y*1.5):int((y+h)*1.5), int(x*1.5):int((x+w)*1.5)].reshape(-1, 3).mean(0)
place = {  # where each surface sits on the 1040x600 panel
    'tab_off.png': (30, 160, 184, 270), 'stat.png': (236, 268, 784, 84), 'steps.png': (236, 368, 784, 160),
    'tip.png': (236, 158, 784, 280), 'cmd.png': (236, 158, 784, 380), 'gene.png': (236, 158, 784, 300),
    'target.png': (236, 158, 784, 380), 'info.png': (236, 268, 784, 84), 'shop_card.png': (236, 160, 784, 372),
    'balance.png': (820, 108, 200, 32), 'close.png': (962, 24, 46, 46), 'field.png': (236, 300, 784, 200),
    'field_st.png': (236, 300, 784, 200)}
for f, p in place.items():
    src = os.path.join(BK, f)
    if not os.path.exists(src): shutil.copy(os.path.join(IMG, f), src)   # always bake from the original
    im = np.array(Image.open(src).convert('RGBA')).astype(float)
    rgb, a = im[..., :3], im[..., 3] / 255
    fill = np.median(a[a > 0.01])                       # the surface's own fill opacity
    cover = np.clip(a / fill, 0, 1)                      # 1 inside the shape, fades only at the rounded edge
    inner = np.where(cover > 0, a / np.maximum(cover, 1e-6), 0)  # opacity of the paint itself
    base = mean(*p)
    out = rgb * inner[..., None] + base * (1 - inner[..., None])  # normal (sRGB) blend, like a web page
    res = np.dstack([out, cover * 255]).clip(0, 255).astype(np.uint8)
    Image.fromarray(res, 'RGBA').save(os.path.join(IMG, f))
    print(f, 'fill', round(fill, 3), 'bg', base.round(1))
