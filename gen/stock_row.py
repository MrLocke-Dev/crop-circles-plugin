# Draws images/stock_row.png (784x38 at 2x): a 9-slice of the sell bar so the corners stay round.
from PIL import Image
import os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
# stock row: 9-slice of the sell bar so the corners stay round
src = Image.open(os.path.join(D, 'sell_bar.png')).convert('RGBA')
c = 24
w, h = 1568, 76
row = Image.new('RGBA', (w, h))
sw, sh = src.size
parts = [((0, 0, c, c), (0, 0, c, c)), ((sw - c, 0, sw, c), (w - c, 0, w, c)), ((0, sh - c, c, sh), (0, h - c, c, h)), ((sw - c, sh - c, sw, sh), (w - c, h - c, w, h)),
         ((c, 0, sw - c, c), (c, 0, w - c, c)), ((c, sh - c, sw - c, sh), (c, h - c, w - c, h)), ((0, c, c, sh - c), (0, c, c, h - c)), ((sw - c, c, sw, sh - c), (w - c, c, w, h - c)),
         ((c, c, sw - c, sh - c), (c, c, w - c, h - c))]
for s_, t in parts:
    row.paste(src.crop(s_).resize((t[2] - t[0], t[3] - t[1]), Image.NEAREST), (t[0], t[1]))
row.save(os.path.join(D, 'stock_row.png'))
