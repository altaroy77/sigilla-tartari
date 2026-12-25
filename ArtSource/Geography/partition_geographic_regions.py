"""Partition the authored geographic world into land-following design regions, not historical political borders."""
import json, colorsys
from pathlib import Path
import numpy as np
from scipy import sparse
from scipy.sparse.csgraph import dijkstra
from scipy.ndimage import label
from scipy.spatial import cKDTree
from shapely.geometry import Polygon, shape
from shapely import contains_xy
from PIL import Image
out=Path('Assets/Sigilla/Art/Geography')
meta=json.loads((out/'GreeceTerrain.meta.json').read_text(encoding='utf-8'));w,h=meta['width'],meta['height']
elev=np.fromfile(out/'GreeceTerrain.heights.bytes',dtype='<i4').reshape(h,w)*.1
xs=np.linspace(meta['lonMin'],meta['lonMax'],w);ys=np.linspace(meta['latMin'],meta['latMax'],h)
land=elev>1
# The modern country polygon is used only as geographic campaign scope, not as historical borders or physical walls.
campaign=shape(json.loads((out/'GreeceCampaignScope.geojson').read_text(encoding='utf-8'))['features'][0]['geometry']).buffer(.018)
XX,YY=np.meshgrid(xs,ys)
scope=contains_xy(campaign,XX,YY)
territory=land&scope
for f in json.loads((out/'GreeceHydrography.json').read_text(encoding='utf-8'))['lakes']:
 p=Polygon([(q['lon'],q['lat']) for q in f['points']]);a,b,c,d=p.bounds
 ii=np.where((xs>=a)&(xs<=c))[0];jj=np.where((ys>=b)&(ys<=d))[0]
 if len(ii) and len(jj):
  X,Y=np.meshgrid(xs[ii],ys[jj]);land[np.ix_(jj,ii)] &= ~contains_xy(p,X,Y)
territory &= land
regions=json.loads((out/'GreeceWorldRegions.json').read_text(encoding='utf-8'))['regions']
seed=[]
full_components,full_count=label(land,structure=np.array([[0,1,0],[1,1,1],[0,1,0]]))
full_sizes=np.bincount(full_components.ravel())
for r in regions:
 x=int(np.argmin(abs(xs-r['lon'])));y=int(np.argmin(abs(ys-r['lat'])))
 if not territory[y,x]:
  # Natural Earth omits tiny islands such as Delos at national scale; retain their real DEM land component.
  component=full_components[y,x]
  if component==0 or full_sizes[component]>2300:raise RuntimeError('Region seed on water/outside scope: '+r['name'])
  territory |= full_components==component
 seed.append(y*w+x)
# Symmetric travel costs: increasing altitude difference and high passes favor valleys and coherent local areas.
indices=np.arange(w*h).reshape(h,w);R=[];C=[];V=[]
for dy,dx in ((0,1),(1,0),(1,1),(1,-1)):
 a=(slice(0,h-dy),slice(max(0,-dx),min(w,w-dx)));b=(slice(dy,h),slice(max(0,dx),min(w,w+dx)))
 ok=territory[a]&territory[b]
 if dy and dx:
  ok &= territory[slice(dy,h),slice(max(0,-dx),min(w,w-dx))]&territory[slice(0,h-dy),slice(max(0,dx),min(w,w+dx))]
 aa=indices[a][ok];bb=indices[b][ok]
 e1=elev[a][ok];e2=elev[b][ok];cost=(1+(abs(e1-e2)/180)+np.maximum(0,(e1+e2)*.5-600)/2200)*np.hypot(dx,dy)
 R.extend([aa,bb]);C.extend([bb,aa]);V.extend([cost,cost])
G=sparse.csr_matrix((np.concatenate(V),(np.concatenate(R),np.concatenate(C))),shape=(w*h,w*h))
dist,_,source=dijkstra(G,directed=False,indices=np.array(seed),min_only=True,return_predecessors=True)
ids=np.zeros(w*h,dtype=np.uint8)
for i,n in enumerate(seed):ids[(source==n)&(dist<190)]=i+1
ids=ids.reshape(h,w);ids[~territory]=0
# Small adjacent islands without a separate seed belong to nearby archipelagos, not linked by land.
components,n=label(territory,structure=np.array([[0,1,0],[1,1,1],[0,1,0]]))
sizes=np.bincount(components.ravel())
unassigned=territory&(ids==0)
yy,xx=np.where(unassigned)
if len(xx):
 tree=cKDTree([(i%w,i//w) for i in seed]);distance,which=tree.query(np.c_[xx,yy]);keep=distance<=190
 ids[yy[keep],xx[keep]]=which[keep]+1
for i,r in enumerate(regions):
 if ids[seed[i]//w,seed[i]%w]!=i+1:raise RuntimeError('Lost seed '+r['name'])
(out/'GreeceRegionZones.bytes').write_bytes(ids.tobytes())
counts={r['name']:int((ids==i+1).sum()) for i,r in enumerate(regions)}
summary={'width':w,'height':h,'lonMin':meta['lonMin'],'lonMax':meta['lonMax'],'latMin':meta['latMin'],'latMax':meta['latMax'],'regionIds':{str(i+1):r['name'] for i,r in enumerate(regions)},'cellCounts':counts,'description':'Original geographic design zones for future gameplay within the modern geographic country extent (planning scope only): least-cost connected land and terrain slope, nearby small islands grouped without land connections; 0 unassigned water or neighboring context. Not a historical political map or in-game boundary.'}
(out/'GreeceRegionZones.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
rgb=np.zeros((h,w,3),dtype=np.uint8);rgb[:]=[35,76,89];rgb[(land)&(ids==0)]=[99,104,101]
for i,r in enumerate(regions):
 hue=(i*.61803398875)%1;cc=np.array(colorsys.hsv_to_rgb(hue,.43,.83))*255
 rgb[ids==i+1]=cc.astype(np.uint8)
gradient=np.gradient(elev);shade=np.clip(.92+.055*np.tanh((gradient[0]-gradient[1])/110),.75,1.05);rgb=np.uint8(np.clip(rgb*shade[...,None],0,255))
Image.fromarray(np.flipud(rgb)).save(out/'GreeceRegionZones.png')
print('Regions:',len(regions),'assigned land cells:',int((ids>0).sum()),'unassigned contextual land:',int((land&(ids==0)).sum()),'water erroneously assigned:',int((~land&(ids>0)).sum()),'min region cells:',min(counts.values()))
