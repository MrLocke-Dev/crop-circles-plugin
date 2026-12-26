# A test wallpaper to see how Rust lays a wallpaper picture on a block: where its edges land, how big it is and which
# way is up. Upload it as a Wallpaper Wall (main texture only), paper a few walls and floors side by side, and screenshot.
import os
try:
    import cairo
except ImportError:
    import cairocffi as cairo
D = os.path.join(os.path.dirname(__file__), '..', 'images', 'wallpaper_test'); os.makedirs(D, exist_ok=True)
N = 2048
s = cairo.ImageSurface(cairo.FORMAT_RGB24, N, N); c = cairo.Context(s)
q = [(0.93, 0.35, 0.35), (0.35, 0.75, 0.40), (0.35, 0.55, 0.95), (0.95, 0.80, 0.30)]   # top-left, top-right, bottom-left, bottom-right
for i, (r, g, b) in enumerate(q):
    c.set_source_rgb(r, g, b); c.rectangle((i % 2) * N / 2, (i // 2) * N / 2, N / 2, N / 2); c.fill()
c.set_source_rgb(0, 0, 0); c.set_line_width(8)
for k in range(1, 8):   # a grid of eighths
    c.move_to(k * N / 8, 0); c.line_to(k * N / 8, N); c.move_to(0, k * N / 8); c.line_to(N, k * N / 8)
c.stroke()
c.set_source_rgb(1, 1, 1); c.set_line_width(40); c.rectangle(20, 20, N - 40, N - 40); c.stroke()   # the picture's edge: white
c.set_source_rgb(0, 0, 0); c.set_line_width(12); c.rectangle(46, 46, N - 92, N - 92); c.stroke()
c.select_font_face('DejaVu Sans', cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD); c.set_font_size(380)
for i, t in enumerate(['1', '2', '3', '4']):
    x, y = (i % 2) * N / 2 + N / 4, (i // 2) * N / 2 + N / 4
    xb, yb, w, h = c.text_extents(t)[:4]; c.move_to(x - w / 2 - xb, y - h / 2 - yb); c.set_source_rgb(1, 1, 1); c.show_text(t)
c.set_font_size(110); t = 'TOP'; w = c.text_extents(t)[2]; c.move_to(N / 2 - w / 2, 200); c.set_source_rgb(0, 0, 0); c.show_text(t)
c.move_to(N / 2, 230); c.line_to(N / 2 - 60, 320); c.line_to(N / 2 + 60, 320); c.close_path(); c.fill()
s.write_to_png(os.path.join(D, 'main.png'))
print('ok')
