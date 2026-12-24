# Concept art for the canvas: the Twitch Rivals desk now, and with Crop Circles decorations.
import cairocffi as cairo, math
from PIL import Image
W, H = 1168, 440
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
def rgb(h, a=1): h = h.lstrip('#'); c.set_source_rgba(int(h[0:2],16)/255, int(h[2:4],16)/255, int(h[4:6],16)/255, a)
def rect(x, y, w, h, col, r=0, a=1):
    rgb(col, a)
    if r: 
        c.new_sub_path(); c.arc(x+w-r, y+r, r, -math.pi/2, 0); c.arc(x+w-r, y+h-r, r, 0, math.pi/2); c.arc(x+r, y+h-r, r, math.pi/2, math.pi); c.arc(x+r, y+r, r, math.pi, 1.5*math.pi); c.close_path()
    else: c.rectangle(x, y, w, h)
    c.fill()
def glow(x, y, rad, col, a):
    h = col.lstrip('#'); r, g, b = [int(h[i:i+2],16)/255 for i in (0,2,4)]
    p = cairo.RadialGradient(x, y, 0, x, y, rad); p.add_color_stop_rgba(0, r, g, b, a); p.add_color_stop_rgba(1, r, g, b, 0)
    c.set_source(p); c.arc(x, y, rad, 0, 2*math.pi); c.fill()
def text(t, x, y, size, col, bold=True, center=True, font='Roboto Condensed'):
    c.select_font_face(font, 0, 1 if bold else 0); c.set_font_size(size); xb, yb, ew, eh, _, _ = c.text_extents(t)
    rgb(col); c.move_to(x - (ew/2 + xb if center else 0), y); c.show_text(t)

def scene(ox, decor):
    # room: wooden wall + floor (Rust base look)
    rect(ox, 0, 576, 440, '#2A2420')
    for i in range(0, 576, 48): rect(ox+i, 0, 2, 330, '#231E1A')
    rect(ox, 330, 576, 110, '#3A322B')
    for i in range(0, 576, 96): rect(ox+i, 330, 2, 110, '#312A24')
    cx = ox + 288
    if decor:
        glow(cx, 70, 160, '#9BE33A', 0.18)          # neon sign glow
        glow(cx - 200, 250, 90, '#F6C35A', 0.25)    # lamp glow
    glow(cx, 190, 190, '#7B4BD6', 0.22)             # monitor glow
    # desk
    rect(cx-230, 262, 460, 18, '#17141C', 4)
    rect(cx-230, 262, 460, 4, '#7B4BD6')
    rect(cx-215, 280, 22, 90, '#17141C'); rect(cx+193, 280, 22, 90, '#17141C')
    rect(cx-150, 280, 300, 40, '#1E1A24', 3)
    # monitors
    for dx, w in ((-186, 116), (-58, 116), (70, 116)):
        x = cx + dx - (0 if dx < 0 else 0)
        rect(x - (0), 160, w, 78, '#0E0B12', 5)
        p = cairo.LinearGradient(0, 165, 0, 233); p.add_color_stop_rgb(0, .32, .2, .55); p.add_color_stop_rgb(1, .15, .09, .28)
        c.set_source(p); c.rectangle(x+5, 165, w-10, 68); c.fill()
        rect(x + w/2 - 5, 238, 10, 16, '#0E0B12'); rect(x + w/2 - 22, 252, 44, 6, '#0E0B12', 2)
    # keyboard + mouse
    rect(cx-60, 248, 120, 12, '#0E0B12', 3); rect(cx+75, 249, 16, 10, '#0E0B12', 5)
    if not decor: return
    # neon sign "DEALER PC" with our leaf
    rect(cx-120, 40, 240, 62, '#141018', 8)
    c.set_line_width(3); rgb('#9BE33A'); 
    c.new_sub_path(); c.arc(cx-112+8, 48+8, 8, math.pi, 1.5*math.pi); c.arc(cx+112-8, 48+8, 8, -math.pi/2, 0); c.arc(cx+112-8, 94-8, 8, 0, math.pi/2); c.arc(cx-112+8, 94-8, 8, math.pi/2, math.pi); c.close_path(); c.stroke()
    text('DEALER PC', cx + 26, 84, 30, '#C8FF7A')
    leaf = Image.open('/home/claude/crop-circles-plugin/images/logo.png').convert('RGBA').resize((44, 44))
    tmp = '/tmp/_leaf.png'; leaf.save(tmp); im = cairo.ImageSurface.create_from_png(tmp)
    c.set_source_surface(im, cx - 104, 49); c.paint()
    # framed picture with our logo on the wall, right
    rect(cx+178, 120, 88, 88, '#5B3F24', 4); rect(cx+184, 126, 76, 76, '#0E0B12')
    big = Image.open('/home/claude/crop-circles-plugin/images/logo.png').convert('RGBA').resize((68, 68)); big.save(tmp)
    c.set_source_surface(cairo.ImageSurface.create_from_png(tmp), cx+188, 130); c.paint()
    # lamp (left)
    rect(cx-214, 252, 36, 10, '#2B2B2B', 3); rect(cx-199, 214, 6, 38, '#3A3A3A')
    glow(cx-196, 226, 34, '#FFE29A', 0.7)
    rgb('#4A4A4A'); c.move_to(cx-220, 220); c.line_to(cx-172, 220); c.line_to(cx-184, 194); c.line_to(cx-208, 194); c.close_path(); c.fill()
    # potted weed plant (right of desk top)
    rect(cx+150, 232, 34, 28, '#7A4A2B', 4); rect(cx+147, 230, 40, 6, '#8C5733', 2)
    rgb('#4E9A2A')
    for ang in (-60, -30, 0, 30, 60):
        a = math.radians(ang - 90); bx, by = cx+167, 230
        c.save(); c.translate(bx, by); c.rotate(a + math.pi/2)
        c.move_to(0, 0); c.curve_to(7, -12, 5, -30, 0, -42); c.curve_to(-5, -30, -7, -12, 0, 0); c.fill(); c.restore()
    # light strip under the desk edge
    for i in range(23):
        glow(cx-220 + i*20, 283, 7, ['#9BE33A','#7B4BD6','#F6C35A'][i % 3], 0.9)

scene(0, False); scene(592, True)
rect(576, 0, 16, 440, '#121410')
for ox, label in ((0, 'NOW'), (592, 'WITH DECORATIONS')):
    rect(ox+16, 16, 26 + len(label)*9, 26, '#0E0B12', 6, 0.85); text(label, ox+29, 35, 14, '#E8E6DC', center=False)
s.write_to_png('/home/claude/crop-circles-plugin/gen/desk_decor_concept.png')
