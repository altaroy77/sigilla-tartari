"""Extract public-domain natural hydrography for the Greek geographic canvas."""
import json, hashlib, requests
from shapely.geometry import shape, box
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
out=Path('Assets/Sigilla/Art/Geography')
bounds=box(18.9,34.15,29.8,42.15)
base='https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/'
files=['ne_10m_rivers_lake_centerlines.geojson','ne_10m_lakes.geojson','ne_10m_rivers_europe.geojson','ne_10m_lakes_europe.geojson']
def read(name):
    url=base+name;r=requests.get(url,timeout=(12,45));r.raise_for_status()
    return json.loads(r.content), dict(url=url,sha256=hashlib.sha256(r.content).hexdigest())
with ThreadPoolExecutor(max_workers=4) as ex: results=list(ex.map(read,files))
rivers=[];lakes=[]
for kind,(data,source) in zip(('river','lake','river','lake'),results):
    for f in data['features']:
        prop=f.get('properties') or {}; geom=f.get('geometry')
        if not geom: continue
        category=str(prop.get('featurecla') or prop.get('FEATURECLA') or '').lower()
        # Exclude artificial reservoirs and artificial canal/lake centerlines.
        if kind=='lake' and ('reservoir' in category or 'artificial' in category): continue
        if kind=='river' and ('canal' in category or 'lake centerline' in category or 'lake' in category): continue
        s=shape(geom)
        if not s.intersects(bounds):continue
        s=s.intersection(bounds).simplify(.001,preserve_topology=True)
        for g in (s.geoms if s.geom_type.startswith('Multi') or s.geom_type=='GeometryCollection' else [s]):
            name=prop.get('name') or prop.get('NAME') or ''
            if kind=='river' and g.geom_type=='LineString' and g.length>.02:
                rivers.append({'name':name,'points':[{'lon':round(x,6),'lat':round(y,6)} for x,y in g.coords]})
            if kind=='lake' and g.geom_type=='Polygon' and g.area>.00001:
                low=name.casefold()
                if any(k in low for k in ('dam','kerkin','kremast','plastira','batak','marmara')):continue
                if not name and not (20.55<g.centroid.x<21.45 and 40.55<g.centroid.y<41.25):continue
                lakes.append({'name':name,'points':[{'lon':round(x,6),'lat':round(y,6)} for x,y in g.exterior.coords]})
p=out/'GreeceHydrography.json'
p.write_text(json.dumps({'rivers':rivers,'lakes':lakes},ensure_ascii=False,separators=(',',':')),encoding='utf-8')
p=out/'provenance.json';d=json.loads(p.read_text(encoding='utf-8'));d['hydrography']={'dataset':'Natural Earth 1:10m physical vectors','license':'https://www.naturalearthdata.com/about/terms-of-use/','sources':[source for data,source in results],'note':'Filtered to geographic canvas; artificial reservoirs and canals excluded; national-scale geographic features, not ancient shoreline reconstruction.'};p.write_text(json.dumps(d,indent=2),encoding='utf-8')
print('Rivers:',len(rivers),'natural lakes:',len(lakes)); print(ascii([l['name'] for l in lakes][:30]))

