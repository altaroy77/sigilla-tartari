from pathlib import Path
from PIL import Image, ImageOps
import numpy as np
root=Path(__file__).resolve().parents[2]
src=Image.open(root/'ArtSource/Environment/PaintedMaterialAtlas.png').convert('RGB')
out=root/'Assets/Sigilla/Art/Textures/Illustrated'
out.mkdir(parents=True,exist_ok=True)
w,h=src.size
for name,box in [('Plaster',(0,0,w//2,h//2)),('Stone',(w//2,0,w,h//2)),('Wood',(0,h//2,w//2,h)),('Terracotta',(w//2,h//2,w,h))]:
    a=np.asarray(ImageOps.grayscale(src.crop(box)).resize((512,512),Image.Resampling.LANCZOS)).astype(float)
    lo,hi=np.percentile(a,[2,98])
    a=np.clip((a-lo)/max(1,hi-lo),0,1)
    a=.67+.33*a
    # Pair edges symmetrically; retain the central brushwork and avoid a repeating hard seam.
    for axis in (0,1):
        a=np.swapaxes(a,0,axis)
        for k in range(32):
            blend=(1-k/32)**2*.5
            l,r=a[k].copy(),a[-1-k].copy()
            a[k]=l*(1-blend)+r*blend
            a[-1-k]=r*(1-blend)+l*blend
        a=np.swapaxes(a,0,axis)
    Image.fromarray(np.uint8(a*255),'L').convert('RGB').save(out/(name+'.png'))
