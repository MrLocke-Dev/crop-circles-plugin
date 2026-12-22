# Gun Runner's site icon (a pistol, side on), used as its favicon and favourite tile, and on the canvas in place of
# Rust's own item icons (the game shows the real ones).
import cairocffi as cairo, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 128
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
c.set_line_join(cairo.LINE_JOIN_ROUND)
def shape():
    c.new_path()
    c.move_to(14, 38); c.line_to(114, 38); c.line_to(114, 60); c.line_to(76, 60)      # slide and barrel
    c.line_to(72, 66); c.curve_to(66, 66, 64, 72, 62, 78)                              # trigger guard front
    c.line_to(58, 74); c.line_to(52, 66)
    c.line_to(50, 108); c.line_to(26, 108); c.line_to(34, 62); c.line_to(14, 60); c.close_path()
shape(); c.set_source_rgb(0x9B / 255, 0xE3 / 255, 0x3A / 255); c.fill_preserve()
c.set_source_rgb(0x3E / 255, 0x6B / 255, 0x12 / 255); c.set_line_width(4); c.stroke()
c.set_source_rgb(0x3E / 255, 0x6B / 255, 0x12 / 255); c.set_line_width(3)
for x in range(80, 110, 7): c.move_to(x, 41); c.line_to(x, 52); c.stroke()            # slide grip lines
c.rectangle(32, 74, 12, 26); c.stroke()                                                 # grip panel
c.arc(64, 70, 6, 0, 6.3); c.stroke()                                                     # trigger
s.write_to_png(os.path.join(D, 'site_guns.png'))
