# Silk Road's logo: a camel (like the real site's camel and rider) in the plugin's green, on clear.
import cairocffi as cairo, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND)
c.new_path()
c.move_to(40, 108)                                   # nose
c.curve_to(36, 96, 44, 86, 56, 86)                   # head top
c.curve_to(66, 86, 72, 92, 74, 104)                  # back of head
c.curve_to(76, 122, 80, 134, 92, 136)                # neck
c.curve_to(100, 104, 118, 90, 134, 100)              # front hump
c.curve_to(142, 106, 146, 112, 152, 112)
c.curve_to(160, 96, 182, 92, 196, 106)               # back hump
c.curve_to(210, 120, 214, 138, 212, 150)             # rump
c.curve_to(222, 156, 226, 168, 222, 180)             # tail
c.line_to(214, 176); c.curve_to(214, 168, 210, 162, 206, 160)
c.line_to(204, 168); c.line_to(206, 222); c.line_to(194, 222); c.line_to(190, 172)   # back legs
c.line_to(180, 172); c.line_to(182, 222); c.line_to(170, 222); c.line_to(166, 170)
c.curve_to(150, 174, 128, 174, 116, 168)             # belly
c.line_to(114, 222); c.line_to(102, 222); c.line_to(102, 170)                         # front legs
c.line_to(94, 168); c.line_to(92, 222); c.line_to(80, 222); c.line_to(82, 158)
c.curve_to(72, 148, 64, 134, 62, 120)                # chest up to the neck
c.curve_to(58, 114, 50, 112, 40, 108); c.close_path()
c.set_source_rgb(*rgb('#9BE33A')); c.fill_preserve(); c.set_source_rgb(*rgb('#3E6B12')); c.set_line_width(5); c.stroke()
c.arc(58, 96, 3.5, 0, 6.3); c.set_source_rgb(*rgb('#3E6B12')); c.fill()                 # eye
# rider: a small hooded figure on the front hump
c.new_path(); c.move_to(118, 98); c.curve_to(116, 72, 126, 58, 134, 58); c.curve_to(144, 58, 150, 70, 148, 98); c.close_path()
c.set_source_rgb(*rgb('#B98BF0')); c.fill_preserve(); c.set_source_rgb(*rgb('#3A1766')); c.set_line_width(4); c.stroke()
c.arc(133, 50, 10, 0, 6.3); c.set_source_rgb(*rgb('#B98BF0')); c.fill_preserve(); c.set_source_rgb(*rgb('#3A1766')); c.stroke()
s.write_to_png(os.path.join(D, 'site_silkroad.png'))
