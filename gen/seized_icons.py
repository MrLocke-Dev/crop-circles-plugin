# A favicon for every seized site (seized_0.png … seized_N.png), drawn like the favourites' icons: a flat silhouette
# on a solid rounded tile, two or three colours. The picture comes from what the site is (a leaf for weed shops, a
# pistol for gun shops, a coin for mixers, dice for casinos…); the colours come from its name, so neighbours differ.
import cairocffi as cairo, math, os, json
here = os.path.dirname(__file__); D = os.path.join(here, '..', 'images')
sites = json.loads(open(os.path.join(here, 'seized_sites.js.txt')).read().split('=', 1)[1].strip().rstrip(';'))
def rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
PAL = [('#1F4A22', '#2F6B33', '#EFE6C8'), ('#22252B', '#3A3F48', '#E9E7E1'), ('#141B33', '#26305A', '#E8B84A'), ('#0E0C10', '#3A1416', '#ECE8E0'),
       ('#3A1766', '#5A2E94', '#F3EFFA'), ('#5A1E1E', '#7E2E2E', '#F6D8C8'), ('#123B3B', '#1E5A5A', '#B8F2E6'), ('#3B2A12', '#5E4420', '#F2C94C'),
       ('#1B1B1B', '#333333', '#9BE33A'), ('#2A1F3D', '#45346A', '#FF8AD8'), ('#0F2F4F', '#1D4E7A', '#9AD0FF'), ('#4A3A0E', '#6E5716', '#FFF2B0')]
RULES = [  # (words, glyph): first match wins
    (('contract', 'hitman', 'mafia', 'bounty'), 'knife'), (('mixer', 'tumbler', 'doubler', 'exchange', 'wallet', 'signals', 'swap', 'fog', 'helix'), 'coin'),
    (('cards',), 'card'), (('accounts', 'account'), 'key'), (('search',), 'magnifier'), (('wiki', 'directory'), 'book'),
    (('forum', 'chat', 'community'), 'bubble'), (('news',), 'newspaper'), (('gambling', 'casino'), 'dice'), (('id', 'identity'), 'idcard'),
    (('cheats', 'hacking', 'exploits', 'leaks'), 'skull'), (('mercenaries', 'heli', 'bradley', 'pirates'), 'crosshair'),
    (('raid', 'rockets', 'satchels', 'explosives'), 'rocket'), (('ammo',), 'bullets'), (('armour', 'armor'), 'shield'),
    (('guns', 'weapons', 'shotgun'), 'pistol'), (('building', 'bunker'), 'house'), (('camping', 'camper'), 'tent'),
    (('seeds', 'clones', 'grow'), 'sprout'), (('email', 'mail'), 'envelope'), (('files',), 'folder'), (('escrow', 'lock', 'crack'), 'padlock'),
    (('delivery',), 'truck'), (('harbour', 'boat'), 'anchor'), (('camel',), 'camel'), (('papers', 'smoking'), 'flame'),
    (('stash', 'scrap', 'launder'), 'bag'), (('weed', 'buds', 'cannabis', 'kush'), 'leaf'), (('video', 'stream'), 'play'), (('logins',), 'key'),
]
def glyph_for(words):
    w = set(words.split())
    for keys, g in RULES:
        if w & set(keys): return g
    return 'cart'
S = 128
def star(c, cx, cy, r1, r2, n=5, rot=-math.pi / 2):
    c.new_path()
    for k in range(n * 2):
        r = r1 if k % 2 == 0 else r2; t = rot + k * math.pi / n; c.line_to(cx + r * math.cos(t), cy + r * math.sin(t))
    c.close_path()
def draw(c, g, ink, bgc):
    I = lambda: c.set_source_rgb(*ink); B = lambda: c.set_source_rgb(*bgc)
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND); I()
    if g == 'leaf':
        for a in (-70, -35, 0, 35, 70):
            L = 46 - abs(a) * 0.25
            c.save(); c.translate(64, 84); c.rotate(math.radians(a)); c.new_path(); c.move_to(0, 0)
            c.curve_to(10, -12, 9, -L * .8, 0, -L); c.curve_to(-9, -L * .8, -10, -12, 0, 0); c.close_path(); c.fill(); c.restore()
        c.set_line_width(5); c.move_to(64, 84); c.line_to(64, 104); c.stroke()
    elif g == 'cart':
        c.set_line_width(7); c.move_to(26, 36); c.line_to(38, 36); c.line_to(48, 80); c.line_to(94, 80); c.line_to(102, 48); c.line_to(42, 48); c.stroke()
        for x in (54, 88): c.new_path(); c.arc(x, 94, 7, 0, 6.3); c.fill()
    elif g == 'bag':
        c.rectangle(34, 50, 60, 52); c.fill(); c.set_line_width(7); c.new_path(); c.arc(64, 50, 16, math.pi, 0); c.stroke()
        B(); c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(26); e = c.text_extents('$'); c.move_to(64 - e[2] / 2 - e[0], 84); c.show_text('$')
    elif g == 'pistol':   # slide pointing right, the grip at the back raked like a real pistol, a trigger guard
        c.new_path(); c.move_to(20, 40); c.line_to(108, 40); c.line_to(108, 60); c.line_to(72, 60)
        c.curve_to(70, 76, 58, 80, 52, 76); c.line_to(46, 104); c.line_to(24, 104); c.line_to(34, 60); c.line_to(20, 60); c.close_path(); c.fill()
        B(); c.new_path(); c.arc(60, 66, 5, 0, 6.3); c.fill()
    elif g == 'bullets':
        for x in (40, 64, 88):
            c.rectangle(x - 8, 56, 16, 44); c.fill(); c.new_path(); c.move_to(x - 8, 56); c.curve_to(x - 8, 36, x + 8, 36, x + 8, 56); c.close_path(); c.fill()
        B(); [c.rectangle(x - 8, 88, 16, 3) or c.fill() for x in (40, 64, 88)]
    elif g == 'rocket':
        c.save(); c.translate(64, 64); c.rotate(math.radians(45))
        c.new_path(); c.move_to(0, -48); c.curve_to(16, -30, 14, 10, 12, 26); c.line_to(-12, 26); c.curve_to(-14, 10, -16, -30, 0, -48); c.close_path(); c.fill()
        c.new_path(); c.move_to(-12, 12); c.line_to(-24, 32); c.line_to(-12, 26); c.fill(); c.new_path(); c.move_to(12, 12); c.line_to(24, 32); c.line_to(12, 26); c.fill()
        c.set_source_rgb(1, .55, .2); c.new_path(); c.move_to(-8, 28); c.line_to(0, 46); c.line_to(8, 28); c.fill()
        B(); c.new_path(); c.arc(0, -18, 6, 0, 6.3); c.fill(); c.restore()
    elif g == 'coin':
        c.new_path(); c.arc(64, 64, 40, 0, 6.3); c.fill(); B(); c.set_line_width(4); c.new_path(); c.arc(64, 64, 31, 0, 6.3); c.stroke()
        c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(36); e = c.text_extents('S'); c.move_to(64 - e[2] / 2 - e[0], 64 - e[3] / 2 - e[1]); c.show_text('S')
    elif g == 'card':
        c.new_path(); c.rectangle(24, 38, 80, 54); c.fill(); B(); c.rectangle(24, 48, 80, 10); c.fill(); c.rectangle(34, 72, 22, 12); c.fill()
    elif g == 'key':
        c.new_path(); c.arc(42, 64, 20, 0, 6.3); c.fill(); c.rectangle(56, 58, 50, 12); c.fill(); c.rectangle(88, 68, 8, 14); c.fill(); c.rectangle(100, 68, 6, 10); c.fill()
        B(); c.new_path(); c.arc(38, 64, 8, 0, 6.3); c.fill()
    elif g == 'magnifier':
        c.set_line_width(10); c.new_path(); c.arc(56, 56, 24, 0, 6.3); c.stroke(); c.set_line_width(14); c.move_to(74, 74); c.line_to(100, 100); c.stroke()
    elif g == 'book':
        c.new_path(); c.move_to(64, 40); c.curve_to(50, 32, 32, 32, 22, 38); c.line_to(22, 94); c.curve_to(32, 88, 50, 88, 64, 96); c.close_path(); c.fill()
        c.new_path(); c.move_to(64, 40); c.curve_to(78, 32, 96, 32, 106, 38); c.line_to(106, 94); c.curve_to(96, 88, 78, 88, 64, 96); c.close_path(); c.fill()
        B(); c.set_line_width(3); c.move_to(64, 42); c.line_to(64, 94); c.stroke()
    elif g == 'bubble':
        c.new_path(); c.save(); c.translate(64, 58); c.scale(1.3, 1); c.arc(0, 0, 32, 0, 6.3); c.restore(); c.fill()
        c.new_path(); c.move_to(42, 78); c.line_to(32, 102); c.line_to(60, 86); c.fill()
        B(); [(c.new_path(), c.arc(x, 58, 5, 0, 6.3), c.fill()) for x in (48, 64, 80)]
    elif g == 'newspaper':
        c.rectangle(26, 32, 76, 64); c.fill(); B(); c.rectangle(34, 40, 60, 12); c.fill()
        for y in (60, 70, 80): c.rectangle(34, y, 26, 4); c.fill(); c.rectangle(66, y, 28, 4); c.fill()
    elif g == 'dice':
        for (x, y, a) in ((48, 56, -12), (78, 72, 15)):
            c.save(); c.translate(x, y); c.rotate(math.radians(a)); I(); c.rectangle(-20, -20, 40, 40); c.fill(); B()
            for (px, py) in ((-9, -9), (9, 9), (0, 0)): c.new_path(); c.arc(px, py, 4, 0, 6.3); c.fill()
            c.restore()
    elif g == 'idcard':
        c.rectangle(20, 36, 88, 58); c.fill(); B(); c.new_path(); c.arc(42, 58, 10, 0, 6.3); c.fill(); c.rectangle(30, 70, 24, 14); c.fill()
        for y in (52, 64, 76): c.rectangle(62, y, 36, 5); c.fill()
    elif g == 'skull':
        c.new_path(); c.arc(64, 56, 32, math.pi, 0); c.line_to(96, 72); c.line_to(84, 80); c.line_to(84, 96); c.line_to(44, 96); c.line_to(44, 80); c.line_to(32, 72); c.close_path(); c.fill()
        B(); [(c.new_path(), c.arc(x, 64, 9, 0, 6.3), c.fill()) for x in (50, 78)]; c.new_path(); c.move_to(64, 72); c.line_to(58, 84); c.line_to(70, 84); c.fill()
    elif g == 'crosshair':
        c.set_line_width(7); c.new_path(); c.arc(64, 64, 34, 0, 6.3); c.stroke()
        for (x1, y1, x2, y2) in ((64, 20, 64, 46), (64, 82, 64, 108), (20, 64, 46, 64), (82, 64, 108, 64)): c.move_to(x1, y1); c.line_to(x2, y2)
        c.stroke(); c.set_source_rgb(1, .3, .3); c.new_path(); c.arc(64, 64, 6, 0, 6.3); c.fill()
    elif g == 'shield':
        c.new_path(); c.move_to(64, 24); c.line_to(100, 36); c.curve_to(100, 72, 86, 94, 64, 106); c.curve_to(42, 94, 28, 72, 28, 36); c.close_path(); c.fill()
        B(); c.set_line_width(5); c.move_to(64, 36); c.line_to(64, 94); c.stroke()
    elif g == 'house':
        c.new_path(); c.move_to(64, 26); c.line_to(106, 60); c.line_to(94, 60); c.line_to(94, 100); c.line_to(34, 100); c.line_to(34, 60); c.line_to(22, 60); c.close_path(); c.fill()
        B(); c.rectangle(56, 74, 16, 26); c.fill()
    elif g == 'tent':
        c.new_path(); c.move_to(64, 28); c.line_to(108, 100); c.line_to(20, 100); c.close_path(); c.fill(); B(); c.new_path(); c.move_to(64, 58); c.line_to(80, 100); c.line_to(48, 100); c.close_path(); c.fill()
    elif g == 'sprout':
        c.set_line_width(6); c.move_to(64, 104); c.line_to(64, 60); c.stroke()
        c.new_path(); c.move_to(64, 66); c.curve_to(40, 66, 30, 50, 30, 36); c.curve_to(48, 36, 62, 46, 64, 66); c.fill()
        c.new_path(); c.move_to(64, 58); c.curve_to(88, 58, 98, 42, 98, 28); c.curve_to(80, 28, 66, 38, 64, 58); c.fill()
        c.rectangle(44, 100, 40, 8); c.fill()
    elif g == 'envelope':
        c.rectangle(22, 38, 84, 54); c.fill(); B(); c.set_line_width(5); c.move_to(24, 40); c.line_to(64, 70); c.line_to(104, 40); c.stroke()
    elif g == 'folder':
        c.new_path(); c.move_to(22, 40); c.line_to(54, 40); c.line_to(62, 48); c.line_to(106, 48); c.line_to(106, 96); c.line_to(22, 96); c.close_path(); c.fill()
        B(); c.rectangle(22, 56, 84, 3); c.fill()
    elif g == 'padlock':
        c.set_line_width(10); c.new_path(); c.arc(64, 56, 20, math.pi, 0); c.stroke(); c.rectangle(36, 56, 56, 44); c.fill()
        B(); c.new_path(); c.arc(64, 74, 7, 0, 6.3); c.fill(); c.rectangle(61, 76, 6, 14); c.fill()
    elif g == 'truck':
        c.rectangle(18, 44, 58, 40); c.fill(); c.new_path(); c.move_to(78, 56); c.line_to(98, 56); c.line_to(110, 70); c.line_to(110, 84); c.line_to(78, 84); c.close_path(); c.fill()
        for x in (36, 92): B(); c.new_path(); c.arc(x, 88, 11, 0, 6.3); c.fill(); I(); c.new_path(); c.arc(x, 88, 7, 0, 6.3); c.fill()
    elif g == 'anchor':
        c.set_line_width(8); c.new_path(); c.arc(64, 36, 9, 0, 6.3); c.stroke(); c.move_to(64, 45); c.line_to(64, 102); c.move_to(46, 58); c.line_to(82, 58); c.stroke()
        c.new_path(); c.arc(64, 74, 30, 0.3, math.pi - 0.3); c.stroke()
    elif g == 'camel':
        c.new_path(); c.move_to(28, 80); c.curve_to(28, 62, 42, 56, 50, 56); c.curve_to(56, 34, 80, 34, 84, 56); c.curve_to(92, 58, 96, 66, 96, 80); c.close_path(); c.fill()
        c.set_line_width(11); c.move_to(92, 70); c.curve_to(104, 60, 102, 44, 106, 34); c.stroke(); c.set_line_width(8)
        for x in (36, 50, 78, 90): c.move_to(x, 78); c.line_to(x, 104); c.stroke()
    elif g == 'flame':
        c.new_path(); c.move_to(64, 22); c.curve_to(92, 52, 96, 76, 84, 94); c.curve_to(76, 106, 52, 106, 44, 94); c.curve_to(32, 76, 40, 56, 52, 46); c.curve_to(54, 60, 60, 64, 64, 22); c.close_path(); c.fill()
        B(); c.new_path(); c.move_to(64, 62); c.curve_to(76, 76, 76, 90, 64, 96); c.curve_to(52, 90, 54, 76, 64, 62); c.fill()
    elif g == 'knife':
        c.save(); c.translate(64, 64); c.rotate(math.radians(-45))
        c.new_path(); c.move_to(-6, -48); c.line_to(8, -48); c.curve_to(10, -20, 8, 0, 6, 10); c.line_to(-6, 10); c.close_path(); c.fill()
        c.rectangle(-14, 10, 28, 6); c.fill(); c.rectangle(-6, 16, 12, 30); c.fill(); c.restore()
        c.set_source_rgb(.85, .15, .17); c.new_path(); c.arc(92, 92, 7, 0, 6.3); c.fill()
    elif g == 'play':
        c.rectangle(20, 34, 88, 60); c.fill(); B(); c.new_path(); c.move_to(56, 48); c.line_to(80, 64); c.line_to(56, 80); c.close_path(); c.fill()
for i, (name, addr, desc, words, title) in enumerate(sites):
    tile, edge, ink = PAL[sum(map(ord, name)) % len(PAL)]
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
    r, m = 22, 3
    c.new_path(); c.arc(S - m - r, m + r, r, -math.pi / 2, 0); c.arc(S - m - r, S - m - r, r, 0, math.pi / 2)
    c.arc(m + r, S - m - r, r, math.pi / 2, math.pi); c.arc(m + r, m + r, r, math.pi, 1.5 * math.pi); c.close_path()
    c.set_source_rgb(*rgb(tile)); c.fill_preserve(); c.set_source_rgb(*rgb(edge)); c.set_line_width(4); c.stroke()
    draw(c, glyph_for(words + ' ' + title.lower()), rgb(ink), rgb(tile))
    s.write_to_png(os.path.join(D, 'seized_%d.png' % i))
from collections import Counter
print(Counter(glyph_for(w + ' ' + t.lower()) for n, a, d, w, t in sites).most_common())
