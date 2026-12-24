# Round frames laid over a player's Steam picture (which is square), so it shows as a circle like the other avatars.
# Rust's UI can't cut pictures round, so each frame is the colour of what's behind the avatar with a clear circle:
#   avatar_mask_card.png  over Pisscord's cards (#201B29)     avatar_mask_win.png  over a window's background (GrowTube)
import cairocffi as cairo, os, math
D = os.path.join(os.path.dirname(__file__), '..', 'images')
def mask(name, rgb):
    S = 96
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(s)
    c.set_source_rgb(*[v / 255 for v in rgb]); c.rectangle(0, 0, S, S); c.fill()
    c.set_operator(cairo.OPERATOR_CLEAR); c.arc(S / 2, S / 2, S / 2 - 0.5, 0, 2 * math.pi); c.fill()
    s.write_to_png(os.path.join(D, name))
mask('avatar_mask_card.png', (0x20, 0x1B, 0x29))
mask('avatar_mask_win.png', (0x1A, 0x15, 0x24))
print('ok')
