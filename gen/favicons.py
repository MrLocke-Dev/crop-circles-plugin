# The Toke sites' favicons, drawn like real darknet ones: a flat silhouette on a solid rounded-square tile, two or three
# colours, no shading. (Only the tile's corners are transparent.)
import cairocffi as cairo, math, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]

def tile(bg, edge):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
    r, m = 44, 6
    c.new_path(); c.arc(S - m - r, m + r, r, -math.pi / 2, 0); c.arc(S - m - r, S - m - r, r, 0, math.pi / 2)
    c.arc(m + r, S - m - r, r, math.pi / 2, math.pi); c.arc(m + r, m + r, r, math.pi, 1.5 * math.pi); c.close_path()
    c.set_source_rgb(*rgb(bg)); c.fill_preserve(); c.set_source_rgb(*rgb(edge)); c.set_line_width(6); c.stroke()
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
    return s, c

# Silk Road: a camel with a rider, cream on dark green
s, c = tile('#1F4A22', '#2F6B33'); col = rgb('#EFE6C8'); c.set_source_rgb(*col)
c.new_path()                                   # body with one hump
c.move_to(62, 150); c.curve_to(62, 118, 88, 108, 104, 108); c.curve_to(116, 70, 160, 70, 170, 108)
c.curve_to(184, 110, 192, 122, 192, 150); c.close_path(); c.fill()
c.set_line_width(20); c.move_to(182, 134); c.curve_to(204, 120, 204, 92, 204, 74); c.stroke()   # neck
c.new_path(); c.move_to(194, 62); c.curve_to(200, 50, 226, 52, 232, 70); c.line_to(214, 80); c.line_to(196, 80); c.close_path(); c.fill()  # head
c.set_line_width(14)
for x in (80, 104, 158, 180): c.move_to(x, 146); c.line_to(x - 2 if x < 120 else x + 2, 204); c.stroke()  # legs
c.set_line_width(8); c.move_to(64, 128); c.curve_to(48, 134, 46, 156, 52, 168); c.stroke()  # tail
c.new_path(); c.arc(134, 40, 12, 0, 6.3); c.fill()                                          # rider's head
c.new_path(); c.move_to(118, 84); c.curve_to(118, 54, 150, 54, 150, 84); c.close_path(); c.fill()  # rider's body
c.set_line_width(6); c.move_to(146, 66); c.line_to(198, 66); c.stroke()                     # reins
s.write_to_png(os.path.join(D, 'site_silkroad.png'))

# Armory: an off-white pistol on gunmetal, a red stamp underneath
s, c = tile('#22252B', '#3A3F48'); c.set_source_rgb(*rgb('#E9E7E1'))
c.new_path()
c.move_to(44, 84); c.line_to(212, 84); c.line_to(212, 124); c.line_to(140, 124)                 # slide, muzzle right
c.curve_to(138, 150, 120, 156, 106, 150)                                                       # trigger guard
c.line_to(96, 204); c.line_to(52, 204); c.line_to(66, 124); c.line_to(44, 124); c.close_path(); c.fill()   # grip raked back
c.set_source_rgb(*rgb('#22252B')); c.new_path(); c.arc(118, 134, 9, 0, 6.3); c.fill()           # trigger hole
c.set_line_width(6)
for x in (164, 176, 188, 200): c.move_to(x, 92); c.line_to(x, 112); c.stroke()                 # slide serrations
c.set_line_width(4); c.move_to(62, 150); c.line_to(90, 150); c.move_to(58, 170); c.line_to(86, 170); c.move_to(55, 188); c.line_to(83, 188); c.stroke()  # grip lines
c.set_source_rgb(*rgb('#C8302C')); c.rectangle(130, 172, 82, 28); c.fill()
c.set_source_rgb(*rgb('#22252B')); c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(20); c.move_to(140, 193); c.show_text('ARMS')
s.write_to_png(os.path.join(D, 'site_armory.png'))

# Robbinhood: a gold coin with a feather cut through it, on dark navy
s, c = tile('#141B33', '#26305A'); gold = rgb('#E8B84A')
c.new_path(); c.arc(128, 128, 82, 0, 6.3); c.set_source_rgb(*gold); c.fill()
c.new_path(); c.arc(128, 128, 66, 0, 6.3); c.set_source_rgb(*rgb('#141B33')); c.set_line_width(5); c.stroke()
c.save(); c.translate(128, 128); c.rotate(math.radians(35)); c.set_source_rgb(*rgb('#141B33'))
c.new_path(); c.move_to(0, -62); c.curve_to(30, -34, 30, 22, 4, 48); c.line_to(0, 54); c.line_to(-4, 48)
c.curve_to(-30, 22, -30, -34, 0, -62); c.close_path(); c.fill()
c.set_source_rgb(*gold); c.set_line_width(4); c.move_to(0, -50); c.line_to(0, 70); c.stroke()
for y in (-30, -8, 14): c.move_to(0, y); c.line_to(16, y - 10); c.move_to(0, y); c.line_to(-16, y - 10)
c.stroke(); c.restore()
s.write_to_png(os.path.join(D, 'site_robbin.png'))

# Time To Kill: a white skull behind a red crosshair, on black
s, c = tile('#0E0C10', '#3A1416'); bone = rgb('#ECE8E0'); red = rgb('#D7262B')
c.set_source_rgb(*bone)
c.new_path(); c.arc(128, 112, 62, math.pi, 0); c.curve_to(190, 150, 176, 164, 168, 168)
c.line_to(168, 196); c.line_to(88, 196); c.line_to(88, 168); c.curve_to(80, 164, 66, 150, 66, 112); c.close_path(); c.fill()
c.set_source_rgb(*rgb('#0E0C10'))
for x in (104, 152): c.new_path(); c.arc(x, 128, 17, 0, 6.3); c.fill()
c.new_path(); c.move_to(128, 146); c.line_to(120, 164); c.line_to(136, 164); c.close_path(); c.fill()
c.set_line_width(4)
for x in (108, 128, 148): c.move_to(x, 176); c.line_to(x, 196); c.stroke()
c.set_source_rgb(*red); c.set_line_width(10)
c.new_path(); c.arc(128, 128, 96, 0, 6.3); c.stroke()
for (x1, y1, x2, y2) in ((128, 20, 128, 70), (128, 186, 128, 236), (20, 128, 70, 128), (186, 128, 236, 128)):
    c.move_to(x1, y1); c.line_to(x2, y2)
c.stroke()
s.write_to_png(os.path.join(D, 'site_hitman.png'))

# High Stakes: a green crash curve shooting up to a dice-pip dot, with a gold "x", on dark purple
s, c = tile('#1A1026', '#3A2456'); green = rgb('#9BE33A')
c.set_source_rgb(*rgb('#3A2456')); c.set_line_width(4)
for y in (90, 140, 190): c.move_to(44, y); c.line_to(212, y)
c.stroke()
c.set_source_rgb(*green); c.set_line_width(16)
c.new_path(); c.move_to(48, 200)
for i in range(1, 41):
    t = i / 40; x = 48 + 150 * t; y = 200 - 130 * (math.exp(2.4 * t) - 1) / (math.exp(2.4) - 1)
    c.line_to(x, y)
c.stroke()
c.new_path(); c.arc(198, 70, 18, 0, 6.3); c.fill()
c.set_source_rgb(*rgb('#E8B84A')); c.set_line_width(12)
c.move_to(56, 52); c.line_to(100, 96); c.move_to(100, 52); c.line_to(56, 96); c.stroke()
s.write_to_png(os.path.join(D, 'site_stakes.png'))
