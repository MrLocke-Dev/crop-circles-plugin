# The Kits page: its nav icon (a white crate glyph on clear, 64x64, tinted by the UI like the other tab icons) and the
# kit card (384x170 at 2x), made from tip.png with its rounded corners kept (only the middle is stretched).
import cairocffi as cairo, os, math
from PIL import Image
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256; s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.set_source_rgb(1, 1, 1); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(18)
c.move_to(128, 34); c.line_to(220, 80); c.line_to(220, 178); c.line_to(128, 224); c.line_to(36, 178); c.line_to(36, 80); c.close_path(); c.stroke()
c.move_to(36, 80); c.line_to(128, 126); c.line_to(220, 80); c.stroke()
c.move_to(128, 126); c.line_to(128, 224); c.stroke()
c.set_line_width(14); c.move_to(82, 57); c.line_to(174, 103); c.stroke()
s.write_to_png('/tmp/kit_icon.png')
Image.open('/tmp/kit_icon.png').resize((64, 64), Image.LANCZOS).save(os.path.join(D, 'icon_kits.png'))
t = Image.open(os.path.join(D, 'tip.png')).convert('RGBA'); tw, th = t.size; k = 28
W, H = 768, 340; out = Image.new('RGBA', (W, H))
out.paste(t.crop((0, 0, k, k)), (0, 0)); out.paste(t.crop((tw - k, 0, tw, k)), (W - k, 0))
out.paste(t.crop((0, th - k, k, th)), (0, H - k)); out.paste(t.crop((tw - k, th - k, tw, th)), (W - k, H - k))
out.paste(t.crop((k, 0, tw - k, k)).resize((W - 2 * k, k)), (k, 0)); out.paste(t.crop((k, th - k, tw - k, th)).resize((W - 2 * k, k)), (k, H - k))
out.paste(t.crop((0, k, k, th - k)).resize((k, H - 2 * k)), (0, k)); out.paste(t.crop((tw - k, k, tw, th - k)).resize((k, H - 2 * k)), (W - k, k))
out.paste(t.crop((k, k, tw - k, th - k)).resize((W - 2 * k, H - 2 * k)), (k, k))
out.save(os.path.join(D, 'kit_card.png'))
