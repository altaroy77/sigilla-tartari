from pathlib import Path
import json
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[2];out=root/'Assets/Sigilla/Art/Geography'
m=json.loads((out/'GreeceTerrain.meta.json').read_text(encoding='utf-8'));w,h=m['width'],m['height']
elev=np.fromfile(out/'GreeceTerrain.heights.bytes',dtype='<i4').reshape(h,w)*.1
# The pigment depth blends over the actual shallow coastal shelf; 0 land and shoreline, 1 far/deep water.
depth=np.clip(-elev/240,0,1)
Image.fromarray(np.uint8(np.flipud(depth)*255),'L').convert('RGB').save(out/'GreeceNationalSeaDepth.png')
