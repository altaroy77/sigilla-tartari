"""CC0 photogrammetric PBR material inputs from official Poly Haven file API."""
import requests,json,hashlib,concurrent.futures
from pathlib import Path
out=Path('Assets/Sigilla/Art/Textures/CC0');p=out/'provenance.json';provenance=json.loads(p.read_text(encoding='utf-8'));known={i['file'] for i in provenance}
assets=['dry_ground_rocks','sparse_grass','grass_ground','marble_cliff_01','coast_sand_01','marble_01','clay_roof_tiles_02','weathered_planks','white_plaster_rough_02','seaside_rock']
jobs=[]
for asset in assets:
 files=requests.get('https://api.polyhaven.com/files/'+asset,timeout=20).json()
 for kind in ('Diffuse','nor_gl','Rough'):
  data=files.get(kind,{}).get('1k',{})
  fmt='jpg' if 'jpg' in data else ('png' if 'png' in data else None)
  if not fmt:continue
  info=data[fmt];name=asset+'_'+kind+'.'+fmt
  if (out/name).is_file() and (out/name).stat().st_size>10000:continue
  jobs.append((asset,name,info['url'],info.get('md5')))
def fetch(job):
 asset,name,url,md5=job
 r=requests.get(url,timeout=(12,45));r.raise_for_status();actual=hashlib.md5(r.content).hexdigest()
 if md5 and actual!=md5:raise ValueError(name+' checksum mismatch')
 (out/name).write_bytes(r.content);return {'asset':asset,'file':name,'source':url,'md5':actual,'license':'CC0-1.0'}
with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
 for rec in pool.map(fetch,jobs):
  if rec['file'] not in known:provenance.append(rec);known.add(rec['file'])
  print(rec['file'],flush=True)
p.write_text(json.dumps(provenance,indent=2),encoding='utf-8')
