# High Stakes (highstakes.onion in Toke Browser): the graph's rounded box (460x220 at 2x, solid #14111A with a #35303D
# edge) and the bet card (300x351 at 2x, solid #201B29), only the corners see-through. Its favicon is in favicons.py.
import cairocffi as cairo, math, os
from PIL import Image
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2); c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
def hexc(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
W, H, R = 920, 440, 24
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, R); hexc(c, 0x35303D); c.fill()
rr(c, 2, 2, W - 4, H - 4, R - 2); hexc(c, 0x14111A); c.fill()
s.write_to_png(os.path.join(D, 'hs_graph.png'))
W, H, R = 600, 702, 24
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, R); hexc(c, 0x35303D); c.fill()
rr(c, 2, 2, W - 4, H - 4, R - 2); hexc(c, 0x201B29); c.fill()
s.write_to_png(os.path.join(D, 'hs_card.png'))
