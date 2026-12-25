"""Higher resolution geographic foundation, not a reconstruction of present-day buildings."""
import pathlib, json, hashlib
import numpy as np
from download_greek_relief import sample, used, OUT
w,h=800,640
lon0,lon1,lat0,lat1=18.9,29.8,34.15,42.15
atlas=sample(np.linspace(lon0,lon1,w),np.linspace(lat0,lat1,h),9)
data=np.round(atlas*10).astype('<i4').tobytes()
(OUT/'GreeceTerrain.heights.bytes').write_bytes(data)
meta=dict(width=w,height=h,lonMin=lon0,lonMax=lon1,latMin=lat0,latMax=lat1,units='decimetres little endian int32; row 0 south, columns east',dataset='Mapzen Terrain Tiles Terrarium z9',sha256=hashlib.sha256(data).hexdigest())
(OUT/'GreeceTerrain.meta.json').write_text(json.dumps(meta,indent=2),encoding='utf-8')
p=OUT/'provenance.json';provenance=json.loads(p.read_text(encoding='utf-8'));provenance['countryDetail']=meta;provenance['tiles'].update(used);p.write_text(json.dumps(provenance,indent=2),encoding='utf-8')
print(f'Greece country terrain {w}x{h}; min {atlas.min():.1f}m max {atlas.max():.1f}m; tiles {len(used)}; checksum {meta["sha256"]}',flush=True)
