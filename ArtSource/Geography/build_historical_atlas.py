"""Build the archaeological reference layer; not an automatic reconstruction of standing monuments.

Pleiades GIS exports are CC BY 3.0. Ancient date intervals are evidence ranges,
not exact founding/construction dates. Modern national boundary is the game scope,
not a historical border. No location is silently snapped to terrain.
"""
import argparse, csv, hashlib, io, json, math, re, zipfile
from collections import defaultdict, Counter
from pathlib import Path
from shapely.geometry import Point, Polygon, shape
from shapely.ops import unary_union
from shapely import wkt
ROOT = Path(__file__).resolve().parents[2]
GEO = ROOT / "Assets/Sigilla/Art/Geography"
START, END = -1600, -146
CATEGORIES = {
    "settlement": {"settlement","fortified-settlement","polis","deme-attic","city-center","urban","city-block","acropolis","citadel"},
    "sacred": {"altar","sanctuary","shrine","temple","temple-2","treasure-house","treasury","grove","statue"},
    "harbor": {"harbor","port","anchorage","shipshed","lighthouse"},
    "architecture": {"agora","plaza","building","house","townhouse","architecturalcomplex","palace","palace-complex","defensive-wall","city-wall","city-gate","stoa","theatre","stadion","gymnasium","palaestra","palaistra","prytaneion","ekklesiasterion","fountain","cistern","bridge","fort","fort-2","quarry","tower-defensive","tomb","cemetery"},
    "route": {"road","route","street","causeway","pass"},
    "site": {"archaeological-site","cave","monument","battlefield","ruin"},
}
def overlap(r):
    try:
        a,b=int(r["year_after_which"]),int(r["year_before_which"])
        return a<=END and b>=START and a<=b
    except (ValueError,TypeError,KeyError):
        return False
def interval(r):
    return [int(r["year_after_which"]),int(r["year_before_which"])]
def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("archive",type=Path)
    parser.add_argument("--out",type=Path,default=GEO/"GreeceHistoricalAtlas.json")
    args=parser.parse_args()
    scope=unary_union([shape(f["geometry"]) for f in json.loads((GEO/"GreeceCampaignScope.geojson").read_text(encoding="utf-8"))["features"]]).buffer(.035)
    terrain=json.loads((GEO/"GreeceTerrain.meta.json").read_text())
    with zipfile.ZipFile(args.archive) as z:
        def rows(n):
            return csv.DictReader(io.TextIOWrapper(z.open("data/gis/"+n+".csv"),encoding="utf-8-sig"))
        types=defaultdict(set)
        for r in rows("places_place_types"): types[r["place_id"]].add(r["place_type"])
        places={}
        for r in rows("places"):
            try: lon,lat=float(r["representative_longitude"]),float(r["representative_latitude"])
            except ValueError: continue
            if not (math.isfinite(lon) and math.isfinite(lat) and terrain["lonMin"]<=lon<=terrain["lonMax"] and terrain["latMin"]<=lat<=terrain["latMax"]): continue
            if not scope.covers(Point(lon,lat)): continue
            cat=[k for k,t in CATEGORIES.items() if t&types[r["id"]]]
            if not cat: continue
            if re.search(r"\bRoman (theat(?:er|re)|odei?on|bridge|agora|forum|mausoleum|villa)\b|\bVia Egnatia\b|\bForum of Roman\b",r["title"],re.I): continue
            places[r["id"]]={"id":r["id"],"title":r["title"],"source":r["uri"],"longitude":lon,"latitude":lat,
                "worldX":round((lon-22.112)/.00314,5),"worldZ":round((lat-37.027)/.0025,5),
                "precision":r["location_precision"],"types":sorted(types[r["id"]]),"categories":cat,
                "names":[],"locations":[],"geometryEvidence":[],"evidenceIntervals":[]}
        for r in rows("names"):
            p=places.get(r["place_id"])
            if not p or not overlap(r): continue
            p["names"].append({"name":r["romanized_form_1"],"attested":r["attested_form"],"language":r["language_tag"],"interval":interval(r),"certainty":r["association_certainty"],"source":r["uri"]})
            p["evidenceIntervals"].append(interval(r))
        for kind in ("location_points","location_linestrings","location_polygons"):
            for r in rows(kind):
                p=places.get(r["place_id"])
                if not p or not overlap(r):continue
                try: geom=wkt.loads(r["geometry_wkt"])
                except Exception:continue
                if geom.is_empty:continue
                info={"source":r["uri"],"title":r["title"],"interval":interval(r),"certainty":r["association_certainty"],"precision":r["location_precision"],
                      "accuracyMeters":float(r["accuracy_radius"]) if r["accuracy_radius"] else None,
                      "remains":r["archaeological_remains"]}
                p["evidenceIntervals"].append(interval(r))
                if kind=="location_points":
                    info.update(longitude=geom.x,latitude=geom.y);p["locations"].append(info)
                else:
                    # Keep published geometries only when precise; vague bounding polygons are not plans.
                    if r["location_precision"]=="precise":
                        coords=geom.coords if geom.geom_type=="LineString" else geom.exterior.coords if geom.geom_type=="Polygon" else []
                        info.update(wkt=r["geometry_wkt"],geometryType=geom.geom_type,path=[{"lon":xy[0],"lat":xy[1]} for xy in coords]);p["geometryEvidence"].append(info)
        for r in rows("places_accuracy"):
            p=places.get(r["place_id"])
            if p:
                p["minAccuracyMeters"]=float(r["min_accuracy_meters"]) if r["min_accuracy_meters"] else None
                p["maxAccuracyMeters"]=float(r["max_accuracy_meters"]) if r["max_accuracy_meters"] else None
        candidates={}
        for k,p in places.items():
            if not p["evidenceIntervals"]:continue
            p["evidenceIntervals"]=sorted([list(t) for t in {tuple(a) for a in p["evidenceIntervals"]}])
            # This is an evidence class, NOT an instruction to place model geometry.
            loc=[l for l in p["locations"] if l["precision"]=="precise" and l["certainty"]=="certain" and scope.covers(Point(l["longitude"],l["latitude"]))]
            for g in p["geometryEvidence"]:
                if g["certainty"]!="certain" or g["accuracyMeters"] is None:continue
                geom=wkt.loads(g["wkt"])
                # A closed outline may be an OSM trace of surviving remains; use only a label point,
                # not an inferred construction footprint. Unclosed lines are sampled at midpoint.
                if geom.geom_type=="LineString":
                    if geom.is_ring:
                        poly=Polygon(geom.coords)
                        point=poly.representative_point() if poly.is_valid else geom.interpolate(.5,normalized=True)
                    else:point=geom.interpolate(.5,normalized=True)
                else:point=geom.representative_point()
                if scope.covers(point):
                    loc.append(dict(g,longitude=point.x,latitude=point.y))
            best=min(loc,key=lambda l:(l["accuracyMeters"] if l["accuracyMeters"] is not None else float("inf"),l["source"])) if loc else None
            acc=best["accuracyMeters"] if best else None
            eligible=p["precision"]=="precise" and best and acc is not None and "roman" not in p["title"].lower()
            p["placementEvidence"]="local_reference" if eligible and acc<=100 else "regional_reference" if eligible and acc<=1000 else "research_required"
            # Precise source point rather than the average of all associated locations.
            p["anchorLongitude"]=best["longitude"] if eligible else p["longitude"]
            p["anchorLatitude"]=best["latitude"] if eligible else p["latitude"]
            p["anchorX"]=round((p["anchorLongitude"]-22.112)/.00314,5)
            p["anchorZ"]=round((p["anchorLatitude"]-37.027)/.0025,5)
            p["anchorSource"]=best["source"] if eligible else p["source"]
            p["anchorAccuracyMeters"]=acc if eligible else -1
            candidates[k]=p
        connections=[]
        for r in rows("connections"):
            a=r["place_id"];b=r["connects_to"].rstrip("/").rsplit("/",1)[-1]
            if a in candidates and b in candidates and overlap(r):
                connections.append({"origin":a,"destination":b,"type":r["connection_type"],"certainty":r["association_certainty"],"interval":interval(r),"source":r["uri"]})
    data={"schemaVersion":1,"scope":"Modern Greece and near-shore margin, geographic scope only; mythological setting, no fixed historical year",
          "evidenceWindow":[START,END],"source":"https://atlantides.org/downloads/pleiades/gis/pleiades_gis_data.zip",
          "credits":"Pleiades, Ancient World Mapping Center and Institute for the Study of the Ancient World and named contributors; CC BY 3.0",
          "license":"https://creativecommons.org/licenses/by/3.0/","fullCredits":"https://pleiades.stoa.org/credits",
          "sourceSHA256":hashlib.sha256(args.archive.read_bytes()).hexdigest(),
          "interpretation":"Candidate places and evidence, not contemporaneous standing buildings. Ancient names/locations dated broadly. Rough points and approximate coordinates require review; connections are not road geometry. No Roman-only records intentionally imported. Individual construction dates require independent excavation evidence.",
          "places":sorted(candidates.values(),key=lambda p:p["id"]),"connections":connections}
    args.out.parent.mkdir(parents=True,exist_ok=True)
    args.out.write_text(json.dumps(data,ensure_ascii=False,separators=(",",":"))+"\n",encoding="utf-8")
    print("Candidates",len(candidates),"classes",dict(Counter(p["placementEvidence"] for p in candidates.values())))
    print("Categories",dict(Counter(k for p in candidates.values() for k in p["categories"])))
    print("Precise published lines/polygons",sum(len(p["geometryEvidence"]) for p in candidates.values()),"connections",len(connections))
    for p in candidates.values():
        if p["title"] in ("Athenae","Sparta","Messene","Delphi","Olympia","Knossos","Korinthos","Mycenae"):
            print(p["title"],p["id"],p["precision"],p["placementEvidence"],p["longitude"],p["latitude"])
    assert len(candidates)>500
    assert len({p["id"] for p in data["places"]})==len(data["places"])
    assert all(any(a[0]<=END and a[1]>=START for a in p["evidenceIntervals"]) for p in data["places"])
if __name__=="__main__":main()
