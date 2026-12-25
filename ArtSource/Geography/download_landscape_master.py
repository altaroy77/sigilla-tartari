"""Country terrain master; sample near the underlying z9 pixel spacing rather than downsampling to 1.2 km."""
import hashlib,json,numpy as np
from download_greek_relief import sample,used,OUT
w,h=2800,2400
bounds=dict(lonMin=18.9,lonMax=29.8,latMin=34.15,latMax=42.15)
elev=sample(np.linspace(bounds['lonMin'],bounds['lonMax'],w),np.linspace(bounds['latMin'],bounds['latMax'],h),9)
data=np.round(elev*10).astype('<i4').tobytes()
meta=dict(width=w,height=h,**bounds,units='decimetres little endian int32; row 0 south, columns east',dataset='Mapzen Terrain Tiles Terrarium z9',sha256=hashlib.sha256(data).hexdigest(),tiles=used)
(OUT/'GreeceLandscapeMaster.heights.bytes').write_bytes(data)
(OUT/'GreeceLandscapeMaster.meta.json').write_text(json.dumps(meta,indent=2),encoding='utf-8')
print(f'Greece master {w}x{h}; tiles {len(used)}; range {elev.min():.1f} to {elev.max():.1f} m; sha256 {meta["sha256"]}',flush=True)
