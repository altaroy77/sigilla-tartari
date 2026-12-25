"""Approximate geographic urban plan derived from S. Müth/P. Themelis, fig. 3, not copied imagery.
Two independent Pleiades controls set a local similarity transform; civic monuments separately use
their closer excavation-plan controls, not this coarse city-wide map. Wall segments include inferred
stretches; residential grid is a historically motivated reconstruction, not surveyed house locations.
"""
import json,math
from pathlib import Path
import numpy as np
from shapely.geometry import Polygon,LineString
GEO=Path(__file__).resolve().parents[2]/"Assets/Sigilla/Art/Geography"
atlas=json.loads((GEO/"GreeceHistoricalAtlas.json").read_text(encoding="utf-8"))
byid={p["id"]:p for p in atlas["places"]}
LON,LAT=21.922,37.179
X=111320*math.cos(math.radians(LAT));Z=111320
def local(p):return np.array([(p["anchorLongitude"]-LON)*X,(p["anchorLatitude"]-LAT)*Z])
g=local(byid["435916987"]);a=local(byid["52154983"])
gp=np.array([386.,208.]);ap=np.array([560.,542.]);pp=ap-gp;qq=a-g
# Convert screen y-down to metric y-up before fitting uniform scale and rotation.
v=complex(pp[0],-pp[1]);u=complex(qq[0],qq[1]);matrix=u/v
def convert(x,y):
    p=complex(x-gp[0],-(y-gp[1]))*matrix
    return {"x":round(g[0]+p.real,3),"z":round(g[1]+p.imag,3)}
wall_pixels=[(386,208),(352,235),(220,229),(202,253),(212,282),(225,311),(233,344),(237,392),(265,449),(294,475),(321,530),(350,558),(377,580),(375,646),(389,656),(406,711),(439,727),(471,700),(499,664),(537,651),(590,653),(616,660),(644,640),(666,629),(723,633),(768,602),(795,548),(840,518),(884,502),(936,483),(943,456),(927,436),(907,412),(903,400),(867,345),(830,311),(794,282),(777,290),(715,262),(682,255),(641,246),(610,232),(598,198),(582,174),(570,158),(542,149),(495,146),(453,162),(424,182),(396,196),(386,208)]
urban_pixels=[(416,314),(478,337),(463,376),(492,390),(480,421),(554,447),(794,533),(768,600),(733,619),(611,658),(563,643),(533,625),(491,608),(384,553),(397,510),(365,488),(391,410),(416,314)]
wall=[convert(*p) for p in wall_pixels];urban=[convert(*p) for p in urban_pixels]
line=LineString([(p["x"],p["z"]) for p in wall]);area=Polygon([(p["x"],p["z"]) for p in urban])
gate_e=convert(943,483);gate_s=convert(644,640);stadium_check=convert(528,618)
err=math.hypot(stadium_check["x"]-local(byid["278785543"])[0],stadium_check["z"]-local(byid["278785543"])[1])
data={"originLongitude":LON,"originLatitude":LAT,"metresPerLongitudeDegree":X,"metresPerLatitudeDegree":Z,
"source":"https://tidsskrift.dk/pdia/en/article/download/24133/21171/55838#page=4",
"sourceInterpretation":"Approximate town-scale layout georeferenced from published archaeological figure. Not surveyed exact wall or house alignment. Core civic sites separately use closer source data. Ancient grid block sizes vary; domestic buildings are reconstructed using Greek courtyard houses as typological references.",
"scaleMetersPerPixel":abs(matrix),"stadiumControlResidualMeters":err,"fortificationApproxLengthMeters":line.length,"urbanGridApproxAreaSquareMeters":area.area,
"wall":wall,"urban":urban,"gates":[{"label":"Arcadian Gate","point":convert(386,208),"evidence":"Pleiades precise control"},{"label":"Laconian Gate","point":gate_e,"evidence":"fortification-plan estimate"},{"label":"South Gate","point":gate_s,"evidence":"fortification-plan estimate"}],
"gridAngleDegrees":20,"gridSource":"https://www.ancientmessene.gr/en/history-of-messenia/","domesticSource":"https://sites.lsa.umich.edu/olynthos-project/olynthian-houses/",
"blockSource":"https://journals.openedition.org/paysage/pdf/15694#page=11","blockRule":"14 houses, 7 by 2, variable insula sizes; precise domestic plot plans are not known for all sites."}
(GEO/"MesseneUrbanLayout.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print("wall m",round(line.length),"city grid area ha",round(area.area/10000,1),"control residual",round(err,1),"valid",area.is_valid,line.is_simple)
print("bounds",line.bounds,area.bounds)
assert area.is_valid and line.is_simple and 7000<line.length<11000 and err<140
