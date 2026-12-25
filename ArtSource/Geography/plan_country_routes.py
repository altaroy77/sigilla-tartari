"""Original macro-level route plan on actual Greek terrain. Not surveyed ancient roads."""
import json, math, heapq
from pathlib import Path
import numpy as np
from scipy.ndimage import distance_transform_edt
from shapely.geometry import Polygon
from shapely import contains_xy
out=Path('Assets/Sigilla/Art/Geography')
meta=json.loads((out/'GreeceTerrain.meta.json').read_text(encoding='utf-8'));w,h=meta['width'],meta['height']
elev=np.fromfile(out/'GreeceTerrain.heights.bytes',dtype='<i4').reshape(h,w)*.1
xs=np.linspace(meta['lonMin'],meta['lonMax'],w);ys=np.linspace(meta['latMin'],meta['latMax'],h)
land=elev>1
hydro=json.loads((out/'GreeceHydrography.json').read_text(encoding='utf-8'))
# Exclude inland lakes from land corridors; regional water crossings require dedicated design.
for f in hydro['lakes']:
    p=Polygon([(q['lon'],q['lat']) for q in f['points']]);a,b,c,d=p.bounds
    ii=np.where((xs>=a)&(xs<=c))[0];jj=np.where((ys>=b)&(ys<=d))[0]
    if len(ii) and len(jj):
        X,Y=np.meshgrid(xs[ii],ys[jj]);land[np.ix_(jj,ii)] &= ~contains_xy(p,X,Y)
shore=distance_transform_edt(land)
nodes=[
 ('Messenia',22.112,37.027,'Messenian Gulf and Taygetus foothills'),
 ('Laconia',22.43,37.074,'Eurotas valley and Taygetus'),
 ('Arcadia',22.37,37.51,'Central Peloponnesian uplands'),
 ('Elis',21.63,37.64,'Alpheios valley and the western coast'),
 ('Argolis',22.73,37.63,'Argive plain and surrounding hills'),
 ('Corinthia',22.87,37.90,'Isthmus and Corinthian Gulf'),
 ('Attica',23.73,37.98,'Attic basin and adjacent headlands'),
 ('Boeotia',23.32,38.32,'Boeotian plains and Cithaeron ridge'),
 ('Phocis',22.50,38.48,'Parnassus and Delphi valley'),
 ('Aetolia',21.40,38.72,'Achelous basin and lake country'),
 ('Epirus',20.79,39.55,'Pindus and Dodona foothills'),
 ('Thessaly',22.42,39.64,'Thessalian plain and Peneios basin'),
 ('Olympus',22.36,40.09,'Olympus massif and lower approaches'),
 ('Macedonia',22.54,40.76,'Macedonian plain'),
 ('Thrace',25.40,41.10,'Rhodope foothills and northeastern coast'),
 ('Euboea',23.70,38.50,'Euboean mountain ridge'),
 ('Aegina',23.45,37.73,'Saronic Gulf island'),
 ('Kephalonia',20.58,38.18,'Ionian island mountains'),
 ('Ithaca',20.72,38.37,'Ionian island'),
 ('Corcyra',19.85,39.62,'Northern Ionian island'),
 ('Zakynthos',20.80,37.79,'Southern Ionian island'),
 ('Delos',25.27,37.40,'Central Cyclades'),
 ('Naxos',25.47,37.07,'Cycladic uplands'),
 ('Thera',25.47,36.40,'Volcanic island ring'),
 ('Crete',25.16,35.30,'Cretan uplands and northern coast'),
 ('Rhodes',28.13,36.27,'Dodecanese island'),
 ('Kos',27.14,36.83,'Dodecanese island'),
 ('Samos',26.82,37.73,'Eastern Aegean island'),
 ('Chios',26.05,38.40,'Eastern Aegean island'),
 ('Lesbos',26.27,39.20,'Northern Aegean island')]
links=[
 ('Messenia','Laconia'),('Messenia','Arcadia'),('Arcadia','Elis'),('Arcadia','Argolis'),('Laconia','Argolis'),
 ('Argolis','Corinthia'),('Corinthia','Attica'),('Attica','Boeotia'),('Boeotia','Phocis'),('Phocis','Aetolia'),
 ('Aetolia','Epirus'),('Phocis','Thessaly'),('Epirus','Thessaly'),('Thessaly','Olympus'),('Olympus','Macedonia'),('Macedonia','Thrace')]
seas=[('Attica','Aegina'),('Attica','Euboea'),('Attica','Delos'),('Delos','Naxos'),('Naxos','Thera'),('Thera','Crete'),('Crete','Rhodes'),('Rhodes','Kos'),('Kos','Samos'),('Samos','Chios'),('Chios','Lesbos'),('Lesbos','Thrace'),('Elis','Zakynthos'),('Zakynthos','Kephalonia'),('Kephalonia','Ithaca'),('Ithaca','Epirus'),('Epirus','Corcyra')]
def snap(lon,lat):
    x=int(np.argmin(abs(xs-lon)));y=int(np.argmin(abs(ys-lat)))
    candidates=[((xx-x)**2+(yy-y)**2,yy,xx) for yy in range(max(0,y-6),min(h,y+7)) for xx in range(max(0,x-6),min(w,x+7)) if land[yy,xx]]
    if not candidates:raise RuntimeError('No land for '+str((lon,lat)))
    _,yy,xx=min(candidates);return yy,xx
anchors={n:snap(lon,lat) for n,lon,lat,_ in nodes}
def loc(y,x):return dict(lon=round(float(xs[x]),6),lat=round(float(ys[y]),6))
def route(start,end):
    sy,sx=start;ey,ex=end
    q=[(math.hypot(sx-ex,sy-ey),0,sy,sx)];g={start:0};parent={}
    while q:
        _,cost,y,x=heapq.heappop(q)
        if cost>g.get((y,x),1e20)+1e-7:continue
        if (y,x)==end:
            result=[end]
            while result[-1]!=start:result.append(parent[result[-1]])
            return result[::-1]
        for a,b in ((0,1),(1,0),(0,-1),(-1,0),(1,1),(1,-1),(-1,1),(-1,-1)):
            yy,xx=y+a,x+b
            if yy<0 or yy>=h or xx<0 or xx>=w or not land[yy,xx]:continue
            if a and b and (not land[y,xx] or not land[yy,x]):continue
            ascent=abs(elev[yy,xx]-elev[y,x]);alt=max(0,elev[yy,xx]-350)
            step=math.hypot(a,b)*(1+ascent/225+alt/2200+.6/(shore[yy,xx]+.2))
            new=cost+step
            if new>=g.get((yy,xx),1e20):continue
            g[(yy,xx)]=new;parent[(yy,xx)]=(y,x);heapq.heappush(q,(new+math.hypot(xx-ex,yy-ey),new,yy,xx))
    return None
roads=[]
for a,b in links:
    p=route(anchors[a],anchors[b])
    if p is None:raise RuntimeError('No overland route: '+a+' - '+b)
    roads.append(dict(origin=a,destination=b,mode='land',points=[loc(y,x) for y,x in p]));print(a,b,len(p),flush=True)
sites=[dict(name=n,description=description,**loc(*anchors[n])) for n,lon,lat,description in nodes]
roads.extend(dict(origin=a,destination=b,mode='sea',points=[loc(*anchors[a]),loc(*anchors[b])]) for a,b in seas)
(out/'GreeceWorldRegions.json').write_text(json.dumps(dict(regions=sites,routes=roads,notes='Original game geography region anchors and plausible terrain-derived corridors, not surveyed or asserted ancient roads. Dedicated regional gameplay and sea travel beyond the first Messenian expedition remain for subsequent content.'),indent=2),encoding='utf-8')
print(len(sites),'regions,',len(links),'land routes,',len(seas),'sea connections')
