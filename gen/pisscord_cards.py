# Pisscord's rounded cards in the plugin's theme (solid #201B29 with a #35303D edge, like Toke's and ScrapCoin's), at 2x:
# the server rail (56x436), the channel list (168x436), the chat (376x436), the member list (160x436) and the message
# box (352x36, darker inside). Only the rounded corners are see-through.
import cairocffi as cairo, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -1.5708, 0); c.arc(x + w - r, y + h - r, r, 0, 1.5708); c.arc(x + r, y + h - r, r, 1.5708, 3.1416); c.arc(x + r, y + r, r, 3.1416, 4.7124); c.close_path()
def hexc(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
for name, (w, h, r, fill) in {'pis_rail.png': (56, 436, 10, 0x201B29), 'pis_side.png': (168, 436, 10, 0x201B29), 'pis_main.png': (376, 436, 10, 0x201B29),
                              'pis_members.png': (160, 436, 10, 0x201B29), 'pis_input.png': (352, 36, 18, 0x14111A)}.items():
    W, H, R = w * 2, h * 2, r * 2
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
    rr(c, 0, 0, W, H, R); hexc(c, 0x35303D); c.fill()
    rr(c, 2, 2, W - 4, H - 4, R - 2); hexc(c, fill); c.fill()
    s.write_to_png(os.path.join(D, name))
