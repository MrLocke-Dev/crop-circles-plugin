# A favicon for every seized site (seized_0.png … seized_N.png), in the same style as the Toke sites' icons: a solid
# rounded tile in the site's own colour with its initials, the way a lot of real darknet favicons look.
import cairocffi as cairo, math, os, json, re
here = os.path.dirname(__file__); D = os.path.join(here, '..', 'images')
sites = json.loads(open(os.path.join(here, 'seized_sites.js.txt')).read().split('=', 1)[1].strip().rstrip(';'))
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
# (tile, edge, letters) colour sets
PAL = [('#1F4A22', '#2F6B33', '#EFE6C8'), ('#22252B', '#3A3F48', '#E9E7E1'), ('#141B33', '#26305A', '#E8B84A'), ('#0E0C10', '#3A1416', '#ECE8E0'),
       ('#3A1766', '#5A2E94', '#F3EFFA'), ('#5A1E1E', '#7E2E2E', '#F6D8C8'), ('#123B3B', '#1E5A5A', '#B8F2E6'), ('#3B2A12', '#5E4420', '#F2C94C'),
       ('#1B1B1B', '#333333', '#9BE33A'), ('#2A1F3D', '#45346A', '#FF8AD8'), ('#0F2F4F', '#1D4E7A', '#9AD0FF'), ('#4A3A0E', '#6E5716', '#FFF2B0')]
def initials(name):
    words = [w for w in re.split(r"[^A-Za-z0-9]+", name.replace("'s", "")) if w and w.lower() not in ('the', 'and', 'a', 'of', 'to', 'co', 'inc')]
    if len(words) == 1: return words[0][:2].capitalize() if len(words[0]) > 1 else words[0].upper()
    return (words[0][0] + words[1][0]).upper()
S = 128
for i, (name, addr, desc, words, title) in enumerate(sites):
    tile, edge, ink = PAL[sum(map(ord, name)) % len(PAL)]
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
    r, m = 22, 3
    c.new_path(); c.arc(S - m - r, m + r, r, -math.pi / 2, 0); c.arc(S - m - r, S - m - r, r, 0, math.pi / 2)
    c.arc(m + r, S - m - r, r, math.pi / 2, math.pi); c.arc(m + r, m + r, r, math.pi, 1.5 * math.pi); c.close_path()
    c.set_source_rgb(*rgb(tile)); c.fill_preserve(); c.set_source_rgb(*rgb(edge)); c.set_line_width(4); c.stroke()
    t = initials(name)
    c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(62 if len(t) == 1 else 50)
    e = c.text_extents(t)
    c.move_to(S / 2 - e[2] / 2 - e[0], S / 2 - e[3] / 2 - e[1]); c.set_source_rgb(*rgb(ink)); c.show_text(t)
    s.write_to_png(os.path.join(D, 'seized_%d.png' % i))
print(len(sites))
