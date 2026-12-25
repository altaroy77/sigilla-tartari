"""Independent coastline evidence for the national preview; leave original elevations intact."""
import json, hashlib, requests
import numpy as np
from pathlib import Path
from PIL import Image,ImageDraw
from shapely.geometry import shape,box
out=Path('Assets/Sigilla/Art/Geography');meta=json.loads((out/'GreeceLandscapeMaster.meta.json').read_text());w,h=meta['width'],meta['height'];x0,x1,y0,y1=[meta[k] for k in ('lonMin','lonMax','latMin','latMax')];bounds=box(x0,y0,x1,y1)
base='https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/'
img=Image.new('L',(w,h),0);draw=ImageDraw.Draw(img);sources=[]
def xy(coords):return [((x-x0)/(x1-x0)*(w-1),(y-y0)/(y1-y0)*(h-1)) for x,y in coords]
for name in ('ne_10m_land.geojson','ne_10m_minor_islands.geojson'):
    r=requests.get(base+name,timeout=(12,45));r.raise_for_status();sources.append(dict(url=r.url,sha256=hashlib.sha256(r.content).hexdigest()))
    for f in r.json()['features']:
        g=shape(f['geometry']);
        if not g.intersects(bounds):continue
        g=g.intersection(bounds)
        for p in (g.geoms if g.geom_type in ('MultiPolygon','GeometryCollection') else [g]):
            if p.geom_type!='Polygon':continue
            draw.polygon(xy(p.exterior.coords),fill=255)
            for ring in p.interiors:draw.polygon(xy(ring.coords),fill=0)
data=np.asarray(img,dtype=np.uint8).tobytes();(out/'GreeceLandscapeCoast.bytes').write_bytes(data);(out/'GreeceLandscapeCoast.meta.json').write_text(json.dumps(dict(width=w,height=h,source='Natural Earth public domain 1:10m land and minor islands',sources=sources,sha256=hashlib.sha256(data).hexdigest(),notes='Independent modern coastline mask for source DEM anomalies; not exact ancient coastline.'),indent=2));print('Coast land pixels',np.count_nonzero(np.asarray(img)), 'of',w*h)
