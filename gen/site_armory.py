# Armory's site icon: a dark shield with a green edge and the pistol on it (favicon, favourite tile, bottom bar).
import cairocffi as cairo, os
D = os.path.join(os.path.dirname(__file__), '..', 'images')
S = 256
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
def shield(inset):
    c.new_path(); i = inset
    c.move_to(128, 12 + i); c.curve_to(168, 30 + i * 0.6, 200, 34, 228 - i, 36 + i)
    c.curve_to(228 - i, 130, 200, 200 - i * 0.3, 128, 244 - i)
    c.curve_to(56, 200 - i * 0.3, 28 + i, 130, 28 + i, 36 + i)
    c.curve_to(56, 34, 88, 30 + i * 0.6, 128, 12 + i); c.close_path()
shield(0); c.set_source_rgb(*rgb('#9BE33A')); c.fill()
shield(12); g = cairo.LinearGradient(0, 20, 0, 240); g.add_color_stop_rgb(0, *rgb('#35303D')); g.add_color_stop_rgb(1, *rgb('#14111A')); c.set_source(g); c.fill()
# the pistol from site_guns.png, centred on the shield
pistol = cairo.ImageSurface.create_from_png(os.path.join(D, 'site_guns.png'))
c.save(); c.translate(52, 60); c.scale(152 / pistol.get_width(), 152 / pistol.get_height()); c.set_source_surface(pistol, 0, 0); c.paint(); c.restore()
s.write_to_png(os.path.join(D, 'site_armory.png'))
