"""Derive original game-height samples from attributed public Mapzen terrain tiles."""
import io, math, json, pathlib, hashlib, concurrent.futures, time
import numpy as np
import requests
from PIL import Image
ROOT=pathlib.Path.cwd();OUT=ROOT/'Assets'/'Sigilla'/'Art'/'Geography';OUT.mkdir(parents=True,exist_ok=True)
BASE='https://s3.amazonaws.com/elevation-tiles-prod/terrarium'; used={}
def pixels(lon,lat,z):
 n=256*(2**z);x=(np.asarray(lon)+180)/360*n; r=np.deg2rad(np.asarray(lat));y=(1-np.arcsinh(np.tan(r))/np.pi)*.5*n;return x,y
def tile(args):
 z,x,y=args;url=f'{BASE}/{z}/{x}/{y}.png';err=None
 for n in range(3):
  try:
   r=requests.get(url,timeout=(12,28));r.raise_for_status();rgb=np.asarray(Image.open(io.BytesIO(r.content)).convert('RGB')).astype(np.float32);assert rgb.shape[:2]==(256,256);v=rgb[:,:,0]*256+rgb[:,:,1]+rgb[:,:,2]/256-32768;return (x,y,v,hashlib.sha256(r.content).hexdigest(),url)
  except Exception as e:err=e;time.sleep(.7+n)
 raise RuntimeError(f'{url}: {err}')
def sample(lons,lats,z):
 xs,ys=pixels(lons,lats,z);x0=int(np.floor(xs.min()/256));x1=int(np.floor(xs.max()/256));y0=int(np.floor(ys.min()/256));y1=int(np.floor(ys.max()/256));jobs=[(z,x,y) for y in range(y0,y1+1) for x in range(x0,x1+1)]; mosaic=np.empty(((y1-y0+1)*256,(x1-x0+1)*256),np.float32)
 with concurrent.futures.ThreadPoolExecutor(max_workers=8) as ex:
  for x,y,v,sha,url in ex.map(tile,jobs):mosaic[(y-y0)*256:(y-y0+1)*256,(x-x0)*256:(x-x0+1)*256]=v;used[url]=sha
 x=xs-x0*256-.5;y=ys-y0*256-.5;xx=np.clip(np.floor(x).astype(int),0,mosaic.shape[1]-2);yy=np.clip(np.floor(y).astype(int),0,mosaic.shape[0]-2);fx=np.clip(x-xx,0,1);fy=np.clip(y-yy,0,1)
 a=mosaic[yy[:,None],xx[None,:]];b=mosaic[yy[:,None],xx[None,:]+1];c=mosaic[yy[:,None]+1,xx[None,:]];d=mosaic[yy[:,None]+1,xx[None,:]+1]
 return (a*(1-fx)+b*fx)*(1-fy[:,None])+(c*(1-fx)+d*fx)*fy[:,None]
def dump(name,elev,meta):
 obj=dict(meta,width=int(elev.shape[1]),height=int(elev.shape[0]),heights=np.round(elev,1).ravel().tolist());(OUT/name).write_text(json.dumps(obj,separators=(',',':')),encoding='utf-8');print(name,elev.shape,'height min/max',float(elev.min()),float(elev.max()),'land pixels',int((elev>0).sum()),flush=True)
if __name__ == "__main__":
    # A country-scale geographical canvas, including surrounding seas and neighbours, with no modern borders imposed on the fiction.
    lons=np.linspace(18.9,29.8,400);lats=np.linspace(34.15,42.15,320);atlas=sample(lons,lats,8);dump('GreeceAtlas.height.json',atlas,dict(lonMin=18.9,lonMax=29.8,latMin=34.15,latMax=42.15,dataset='Mapzen Terrain Tiles Terrarium z8'))
    land=atlas>=0;h=np.clip(atlas/2200,0,1);sea=np.clip(-atlas/2300,0,1);dy,dx=np.gradient(atlas);shade=np.clip(.87+.16*np.tanh((-dx+dy)/180),.69,1.08);rgb=np.zeros((*atlas.shape,3));lo=np.array([104,125,94]);hi=np.array([216,186,148]);rgb[land]=((1-h[land,None])*lo+h[land,None]*hi)*shade[land,None];rgb[~land]=(1-sea[~land,None])*np.array([46,114,124])+sea[~land,None]*np.array([12,48,70]);Image.fromarray(np.flipud(np.clip(rgb,0,255).astype(np.uint8))).save(OUT/'GreeceAtlasRelief.png')
    # First expedition is compressed Messenia / western Taygetus in the Peloponnese; anchor Kalamata harbour.
    X0,Z0,NX,NZ=-95,-70,191,261;lon0,lat0=22.112,37.027;dlon,dlat=.00314,.0025
    lons=lon0+(X0+np.arange(NX))*dlon;lats=lat0+(Z0+np.arange(NZ))*dlat;local=sample(lons,lats,10);dump('Messenia.height.json',local,dict(x0=X0,z0=Z0,step=1,lon0=lon0,lat0=lat0,degreesPerX=dlon,degreesPerZ=dlat,dataset='Mapzen Terrain Tiles Terrarium z10'))
    meta={'dataset':'Mapzen Terrain Tiles / public AWS Open Data','source':'https://registry.opendata.aws/terrain-tiles/','license':'https://github.com/tilezen/joerd/blob/master/docs/attribution.md','format':'https://github.com/tilezen/joerd/blob/master/docs/formats.md','credits':'Mapzen. Europe terrain data produced using Copernicus data and information funded by the European Union - EU-DEM layers; Global ETOPO1 terrain data U.S. National Oceanic and Atmospheric Administration; global GMTED2010 and SRTM terrain data courtesy of the U.S. Geological Survey.','accessed':'2026-12-25','tiles':used,'notes':'Elevation sampled in WGS84 geographic coordinates from decoded Web Mercator Terrarium tiles. National atlas is a geographic reference; playable region is geographically compressed, and authored terraces are retained for actual game movement.'};(OUT/'provenance.json').write_text(json.dumps(meta,indent=2),encoding='utf-8')
