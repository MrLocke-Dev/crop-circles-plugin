# Pisscord's server icon: our logo on a dark rounded tile (solid, only the rounded corners see-through).
from PIL import Image, ImageDraw
S = 192
tile = Image.new("RGBA", (S, S), (0, 0, 0, 0))
mask = Image.new("L", (S * 4, S * 4), 0)
ImageDraw.Draw(mask).rounded_rectangle((0, 0, S * 4 - 1, S * 4 - 1), radius=S * 4 * 0.32, fill=255)
mask = mask.resize((S, S), Image.LANCZOS)
bg = Image.new("RGBA", (S, S), (0x24, 0x1E, 0x2C, 255))
logo = Image.open("images/logo.png").convert("RGBA").resize((int(S * 0.8),) * 2, Image.LANCZOS)
bg.alpha_composite(logo, ((S - logo.width) // 2, (S - logo.height) // 2))
tile.paste(bg, (0, 0), mask)
tile.save("images/pc_server.png")
