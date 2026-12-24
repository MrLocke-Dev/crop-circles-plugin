# The sheet metal double door skin (images/metal_door_double_skin.png, 1024x1024 like Rust's). Rust's double door texture
# (models/dbl_metal_door_tier1_bc.png) is the single sheet metal door's texture with its mirror image beside it, so this
# is the single door skin (images/metal_door_skin.png, from gen/metal_door_skin.py) and its mirror: both doors match.
import os
from PIL import Image, ImageOps
D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'images')
s = Image.open(os.path.join(D, 'metal_door_skin.png')).convert('RGB')
out = Image.new('RGB', (s.width * 2, s.height)); out.paste(s, (0, 0)); out.paste(ImageOps.mirror(s), (s.width, 0))
out.save(os.path.join(D, 'metal_door_double_skin.png')); print('ok')
