# High Stakes: the app icon (a green poker chip with our leaf, 128x128) and the graph's rounded box (460x262 at 2x,
# solid #14111A with a #35303D edge, only the corners see-through).
import cairocffi as cairo, math, os
from PIL import Image
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2); c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
def hexc(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
W, H, R = 920, 524, 24
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, R); hexc(c, 0x35303D); c.fill()
rr(c, 2, 2, W - 4, H - 4, R - 2); hexc(c, 0x14111A); c.fill()
s.write_to_png(os.path.join(D, 'hs_graph.png'))
# icon
N = 512
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(s); cx = cy = N / 2
c.arc(cx, cy, 236, 0, 2 * math.pi); hexc(c, 0x5E9A1F); c.fill()          # rim shadow
c.arc(cx, cy - 6, 230, 0, 2 * math.pi); hexc(c, 0x9BE33A); c.fill()      # chip
for k in range(8):                                                       # edge stripes
    a = k * math.pi / 4
    c.save(); c.translate(cx, cy - 6); c.rotate(a)
    rr(c, -26, -228, 52, 62, 10); hexc(c, 0xF3EFFA); c.fill(); c.restore()
c.arc(cx, cy - 6, 150, 0, 2 * math.pi); hexc(c, 0x0F0D14); c.fill()      # centre
c.set_line_width(10); c.arc(cx, cy - 6, 150, 0, 2 * math.pi); hexc(c, 0x6FB02A); c.stroke()
s.write_to_png('/tmp/chip.png')
chip = Image.open('/tmp/chip.png').convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA').resize((210, 210), Image.LANCZOS)
tint = Image.new('RGBA', leaf.size, (155, 227, 58, 255)); tint.putalpha(leaf.split()[3])
chip.alpha_composite(tint, ((N - 210) // 2, (N - 210) // 2 - 6))
chip.resize((128, 128), Image.LANCZOS).save(os.path.join(D, 'app_stakes.png'))
