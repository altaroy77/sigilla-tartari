"""Color-calibrated albedos derived from CC0 marble/plaster (keep photographic detail and existing normals)."""
from PIL import Image
import numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[2];p=root/'Assets/Sigilla/Art/Textures/CC0';out=p/'Adapted';out.mkdir(exist_ok=True)
for source,dest,target in [('marble_01','PaleMarble',[.83,.81,.76]),('white_plaster_rough_02','LimePlaster',[.79,.77,.71])]:
 a=np.asarray(Image.open(p/(source+'_Diffuse.jpg')).convert('RGB')).astype(np.float32)/255
 l=np.where(a<.04045,a/12.92,((a+.055)/1.055)**2.4);t=np.array(target);t=np.where(t<.04045,t/12.92,((t+.055)/1.055)**2.4)
 l=np.clip(l*t/np.mean(l,axis=(0,1)),0,1);s=np.where(l<=.0031308,12.92*l,1.055*l**(1/2.4)-.055)
 Image.fromarray(np.uint8(np.clip(s*255,0,255))).save(out/(dest+'_Diffuse.jpg'),quality=94,subsampling=0)
