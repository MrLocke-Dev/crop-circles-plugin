# ScrapCoin's Buy/Sell card (rounded, solid #201B29 with a #35303D edge) and a 300-wide balance box made from
# balance.png (the ends kept, the middle stretched, so the corners stay round). Both at 2x.
import cairocffi as cairo, os
from PIL import Image
D = os.path.join(os.path.dirname(__file__), '..', 'images')
W, H, R = 600, 784, 24
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
def rr(x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -1.5708, 0); c.arc(x + w - r, y + h - r, r, 0, 1.5708); c.arc(x + r, y + h - r, r, 1.5708, 3.1416); c.arc(x + r, y + r, r, 3.1416, 4.7124); c.close_path()
rr(0, 0, W, H, R); c.set_source_rgb(0x35 / 255, 0x30 / 255, 0x3D / 255); c.fill()
rr(2, 2, W - 4, H - 4, R - 2); c.set_source_rgb(0x20 / 255, 0x1B / 255, 0x29 / 255); c.fill()
s.write_to_png(os.path.join(D, 'coin_card.png'))
b = Image.open(os.path.join(D, 'balance.png')).convert('RGBA'); bw, bh = b.size; cap = 32
out = Image.new('RGBA', (600, bh))
out.paste(b.crop((0, 0, cap, bh)), (0, 0)); out.paste(b.crop((bw - cap, 0, bw, bh)), (600 - cap, 0))
out.paste(b.crop((cap, 0, bw - cap, bh)).resize((600 - 2 * cap, bh), Image.NEAREST), (cap, 0))
out.save(os.path.join(D, 'balance_wide.png'))
# Toke Browser's favourite tile (120x84) and address bar (570x30): the same rounded box, at 2x
# and its toolbar (784x40, the box the address bar sits in; the address bar is darker inside), and the market sites'
# sidebar (170x345) and listing cards (194x112).
for name, (W, H, R, fill) in {'fav_box.png': (240, 168, 20, 0x201B29), 'toke_bar.png': (1568, 80, 20, 0x201B29), 'addr_bar.png': (1140, 60, 30, 0x14111A),
                                 'sr_side.png': (340, 690, 20, 0x201B29), 'sr_card.png': (388, 224, 20, 0x201B29)}.items():
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
    rr(0, 0, W, H, R); c.set_source_rgb(0x35 / 255, 0x30 / 255, 0x3D / 255); c.fill()
    rr(2, 2, W - 4, H - 4, R - 2); c.set_source_rgb(((fill >> 16) & 255) / 255, ((fill >> 8) & 255) / 255, (fill & 255) / 255); c.fill()
    s.write_to_png(os.path.join(D, name))
# Toke's menu (the ⋮ dropdown, 230x150) and the "Mark potential scams" outlines: the favourite tile, the address bar
# and a search result (636x74) with a red edge. Same rounded box, at 2x.
for name, (W, H, R, fill, edge, ew) in {'toke_menu.png': (460, 300, 20, 0x201B29, 0x35303D, 2),
                                        'fav_box_scam.png': (240, 168, 20, 0x201B29, 0xD7262B, 4),
                                        'addr_bar_scam.png': (1140, 60, 30, 0x14111A, 0xD7262B, 4),
                                        }.items():   # (scam_result.png is drawn by ddd.py, sized for the results column)
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
    rr(0, 0, W, H, R); c.set_source_rgb(((edge >> 16) & 255) / 255, ((edge >> 8) & 255) / 255, (edge & 255) / 255); c.fill()
    rr(ew, ew, W - 2 * ew, H - 2 * ew, R - ew); c.set_source_rgb(((fill >> 16) & 255) / 255, ((fill >> 8) & 255) / 255, (fill & 255) / 255); c.fill()
    s.write_to_png(os.path.join(D, name))
