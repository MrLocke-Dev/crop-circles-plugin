# The wooden double door skin (images/wood_door_double_skin.png, 2048x1024 like Rust's). Rust's wooden double door texture
# (models/dbl_logwood_window_doors_bc.png) is the single wooden door's sheet at half width with its mirror image beside it,
# so this is the wooden door skin (images/wood_door_skin.png, from gen/wood_door_skin.py) the same way: both doors match.
import os
from PIL import Image, ImageOps
D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'images')
s = Image.open(os.path.join(D, 'wood_door_skin.png')).convert('RGB').resize((1024, 1024), Image.LANCZOS)
out = Image.new('RGB', (2048, 1024)); out.paste(s, (0, 0)); out.paste(ImageOps.mirror(s), (1024, 0))
out.save(os.path.join(D, 'wood_door_double_skin.png')); print('ok')
