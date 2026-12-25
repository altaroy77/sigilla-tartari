"""Interpret spatial facts from the official ODAP site plan (page 3), not its image.
The plan pixels are an approximate calibration of a published plan at the rendering size
1078 x 1049. Only selected landmarks are digitized as points, not reconstructed building outlines.
The Pleiades Asclepieion NW outline point supplies a georeference; the stadium is a check.
"""
import json, math
from pathlib import Path
GEO=Path(__file__).resolve().parents[2]/"Assets/Sigilla/Art/Geography"
SOURCE="https://www.odap.gr/wp-content/uploads/demo_products/131_ARXAIA_MESSHNH_ENG.pdf#page=3"
ATL=json.loads((GEO/"GreeceHistoricalAtlas.json").read_text(encoding="utf-8"))
byid={p["id"]:p for p in ATL["places"]}
base=byid["52154983"]["geometryEvidence"][0]["path"][0]
px,py=797,333
meters_per_px=50/56
meters_lon=111320*math.cos(math.radians(base["lat"]))
def coord(x,y):
    return base["lon"]+(x-px)*meters_per_px/meters_lon,base["lat"]-(y-py)*meters_per_px/111320
# Check the independently recorded stadium's northern arc (Pleiades OSM trace).
check=coord(730,660)
stadium=byid["278785543"]["geometryEvidence"][0]["path"]
residual=min(math.hypot((check[0]-p["lon"])*meters_lon,(check[1]-p["lat"])*111320) for p in stadium)
assert residual<60, residual
features=[
 ("messene-theatre","Theatre of Messene","architecture",697,137,"https://www.efamess.gr/en/pois/theatro-archaias-messinis/"),
 ("messene-agora","Agora of Messene","architecture",874,244,"https://www.efamess.gr/en/pois/agora-archaia-messini/"),
 ("messene-north-stoa","North Stoa of Messene","architecture",888,175,"https://www.ancientmessene.gr/en/the-monuments/"),
 ("messene-arsinoe","Arsinoe Fountain","architecture",765,145,"https://www.ancientmessene.gr/en/arsinoe-fountain/"),
 ("messene-queen-temple","Temple of Messana","sacred",831,266,"https://www.efamess.gr/en/pois/agora-archaia-messini/"),
 ("messene-iseion","Sanctuary of Isis and Sarapis","sacred",668,200,"https://www.ancientmessene.gr/en/thermon-isieio-complex/"),
]
places=[]
for key,title,cat,x,y,ref in features:
    lon,lat=coord(x,y)
    places.append(dict(id=key,title=title,source=ref,anchorSource=SOURCE,precision="plan_estimate",placementEvidence="plan_estimate",categories=[cat],types=["archaeological plan estimate"],
                       longitude=lon,latitude=lat,anchorLongitude=lon,anchorLatitude=lat,
                       anchorX=round((lon-22.112)/.00314,5),anchorZ=round((lat-37.027)/.0025,5),anchorAccuracyMeters=-1))
data={"scope":"Messene city centre, mythological selection of Greek-era structures",
      "sourcePlan":SOURCE,"calibration":"Approximate positions derived from map scale, fixed to Pleiades Asclepieion outline. Not a cadastral or excavator-survey dataset; do not treat as building coordinates more accurate than tens of metres.",
      "stadiumControlResidualMeters":round(residual,1),"places":places,
      "relationships":[
       {"from":"570596","to":"570733","type":"documented_route_relationship","source":"https://www.theoi.com/Text/Pausanias4B.html","note":"Pausanias 4.31 describes the inland road from Pharai to Thouria; later textual witness, exact surviving alignment not established."},
       {"from":"570479","to":"570685","type":"documented_gate_direction","source":"https://www.efamess.gr/en/pois/teichi-archaias-messinis-kai-arkadiki-pyli/","note":"Laconian Gate leads towards Sparta; no invented historic road trace."},
       {"from":"435916987","to":"570467","type":"documented_gate_direction","source":"https://www.efamess.gr/en/pois/teichi-archaias-messinis-kai-arkadiki-pyli/","note":"Arcadian Gate route towards Megalopolis; exact ancient path requires further evidence."}
      ]}
(GEO/"MesseniaHistoricalLayout.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print("plan anchors",len(places),"independent stadium check residual",round(residual,1),"m")
for p in places:print(p["title"],round(p["anchorLongitude"],5),round(p["anchorLatitude"],5))
