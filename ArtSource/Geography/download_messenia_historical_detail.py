"""Higher resolution reference DEM for the first historically grounded Messenian corridor.
Retains real WGS84 positions; never changes the compressed game terrain on import.
"""
import json, hashlib
import numpy as np
from PIL import Image
from download_greek_relief import sample, used, OUT
LON0,LON1,LAT0,LAT1=21.87,22.17,36.99,37.24
N=1024
lons=np.linspace(LON0,LON1,N);lats=np.linspace(LAT0,LAT1,N)
e=sample(lons,lats,13)
raw=np.round(e*10).astype("<i4").tobytes()
(OUT/"MesseniaHistoricalDetail.heights.bytes").write_bytes(raw)
meta={"width":N,"height":N,"lonMin":LON0,"lonMax":LON1,"latMin":LAT0,"latMax":LAT1,
      "dataset":"Mapzen Terrain Tiles Terrarium z13","units":"decimetres little endian int32; row 0 south, columns east",
      "sha256":hashlib.sha256(raw).hexdigest(),"tiles":used,
      "source":"https://registry.opendata.aws/terrain-tiles/","license":"https://github.com/tilezen/joerd/blob/master/docs/attribution.md",
      "note":"Modern measured relief, not a reconstruction of ancient shoreline. Use at local site design scale, with archaeology separately."}
(OUT/"MesseniaHistoricalDetail.meta.json").write_text(json.dumps(meta,indent=2),encoding="utf-8")
heights=np.clip(e/1500,0,1);depth=np.clip(-e/500,0,1)
dy,dx=np.gradient(e)
shade=np.clip(.76+.30*np.tanh((-dx+dy)/18),.48,1.08)
rgb=np.zeros((*e.shape,3))
land=e>=0
rgb[land]=((1-heights[land,None])*np.array([107,137,93])+heights[land,None]*np.array([203,174,128]))*shade[land,None]
rgb[~land]=(1-depth[~land,None])*np.array([51,115,126])+depth[~land,None]*np.array([9,32,55])
Image.fromarray(np.flipud(np.clip(rgb,0,255).astype(np.uint8))).save(OUT/"MesseniaHistoricalRelief.png")
print("High-detail Messenia DEM",e.shape,"real area approx 26x28 km; source tiles",len(used),"elevations",float(e.min()),float(e.max()))
