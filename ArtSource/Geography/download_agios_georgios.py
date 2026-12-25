"""Real topography of Agios Georgios (Belbina) at the mouth of the Saronic Gulf."""
from pathlib import Path
import numpy as np,json
from PIL import Image
from download_greek_relief import sample,used,OUT,dump
from scipy.ndimage import label
w,h=321,231
lonMin,lonMax,latMin,latMax=23.882,23.953,37.449,37.502
lons=np.linspace(lonMin,lonMax,w);lats=np.linspace(latMin,latMax,h)
relief=sample(lons,lats,14)
land=relief>0
cc,n=label(land);counts=np.bincount(cc.ravel());counts[0]=0;main=cc==counts.argmax()
y,x=np.where(main)
print('Island relief bounds: lon',lons[x.min()],lons[x.max()],'lat',lats[y.min()],lats[y.max()],'height',relief[main].max(),' land cells',main.sum())
# Fit the true land orientation through its topographic principal axes.
coords=np.column_stack(((lons[x]-23.92611)*111320*np.cos(np.deg2rad(37.47389)),(lats[y]-37.47389)*111320))
center=coords.mean(axis=0);vals,axes=np.linalg.eigh(np.cov((coords-center).T));major=axes[:,1];minor=axes[:,0]
print('center',center,'major',major,'minor',minor,'dimensions m',np.ptp((coords-center)@axes,axis=0))
relief[(relief>0)&~main]=-1.0
dump('AgiosGeorgios.height.json',relief,dict(lonMin=lonMin,lonMax=lonMax,latMin=latMin,latMax=latMax,dataset='Mapzen Terrain Tiles Terrarium z14; Agios Georgios / Belbina Saronic islands',centerMeters=center.tolist(),majorAxis=major.tolist(),minorAxis=minor.tolist()))
rel=np.clip(relief/np.max(relief[main]),0,1);dy,dx=np.gradient(relief);shade=np.clip(.86+.20*np.tanh((dy-dx)/9),.61,1.05);rgb=np.zeros((*relief.shape,3));rgb[:]=[34,90,111];rgb[main]=((1-rel[main,None])*np.array([132,136,83])+rel[main,None]*np.array([210,193,161]))*shade[main,None];Image.fromarray(np.uint8(np.flipud(np.clip(rgb,0,255)))).save(OUT/'AgiosGeorgiosRelief.png')
p=OUT/'provenance.json';d=json.loads(p.read_text(encoding='utf-8'));d['tiles'].update(used);d['havenReference']={'name':'Agios Georgios / Belbina, (37.47389 N, 23.92611 E), Saronic Gulf','source':'https://www.emena.gr/wp-content/uploads/2025/03/4.%CE%91%CE%BD%CE%B4%CF%81%CE%AD%CE%B1%CF%82-%CE%9A%CE%B1%CF%80%CE%AD%CF%84%CE%B1%CE%BD%CE%B9%CE%BF%CF%82-%CE%9C%CE%B1%CF%81%CE%AF%CE%B1-%CE%9C%CE%AD%CE%BE%CE%B7-%CE%A3%CE%B1%CE%BD-%CE%A4%CE%B6%CF%8E%CF%81%CF%84%CE%B6%CE%B9%CE%BF-%CE%9D%CF%84-%CE%86%CF%81%CE%BC%CF%80%CE%BF%CF%81%CE%B1-%CE%9C%CE%AF%CE%B1-%CF%80%CF%81%CF%8E%CF%84%CE%B7-%CE%B1%CF%81%CF%87%CE%B1%CE%B9%CE%BF%CE%BB%CE%BF%CE%B3%CE%B9%CE%BA%CE%AE-%CE%BC%CE%B1%CF%84%CE%B9%CE%AC.pdf','note':'Adapted actual coastline and central ridge into game scale; settlement and sheltered fabricated landing are fictional; no modern wind farm or modern buildings copied.'};p.write_text(json.dumps(d,indent=2),encoding='utf-8')

