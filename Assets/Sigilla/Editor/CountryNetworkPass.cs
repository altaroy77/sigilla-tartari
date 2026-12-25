using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace Sigilla.EditorTools {
 public static class CountryNetworkPass {
 const string Art="Assets/Sigilla/Art/",Dir=Art+"Models/CountryTerrain";
 [Serializable]class Point{public float lon,lat;}
 [Serializable]class Region{public string name,description;public float lon,lat;}
 [Serializable]class Route{public string origin,destination,mode;public Point[] points;}
 [Serializable]class Graph{public Region[] regions;public Route[] routes;}
 static MainlandWorld world;static CountryMap map;static Transform root;static Material roadMat;
 static Dictionary<Vector2Int,(bool ok,Vector3 pos)> cache=new();static Collider[] hits=new Collider[24];static Dictionary<(Vector2Int,Vector2Int),bool> edges=new();
 static bool Core(Vector2 p)=>p.x>=-95&&p.x<=95&&p.y>=-70&&p.y<=190;
 static Vector2 Pos(float lon,float lat)=>new((lon-22.112f)/.00314f,(lat-37.027f)/.0025f);
 static Vector2Int Key(Vector2 p)=>Vector2Int.RoundToInt(p);
 static Vector2 XZ(Vector3 p)=>new(p.x,p.z);
 static bool Ground(Vector2 p,out Vector3 q,bool obstacles=true){
  q=new Vector3(p.x,0,p.y);if(!world.TryGround(q,out var hit)||hit.point.y<-.50f||hit.normal.y<.65f)return false;q=hit.point;
  if(world.countryLakes!=null)foreach(var lake in world.countryLakes)if(lake.Contains(q))return false;
  if(obstacles&&Core(p)){int count=Physics.OverlapCapsuleNonAlloc(q+Vector3.up*.39f,q+Vector3.up*1.52f,.34f,hits,~0,QueryTriggerInteraction.Ignore);for(int i=0;i<count;i++){var c=hits[i];if(c&&c!=world.ground&&!(c is CharacterController)&&c.bounds.max.y>q.y+.35f)return false;}}
  return true;
 }
 static bool Cell(Vector2Int p,out Vector3 v){if(!cache.TryGetValue(p,out var c)){bool ok=Ground(p,out var q);c=(ok,q);cache.Add(p,c);}v=c.pos;return c.ok;}
 static Vector2Int? Snap(Vector2 p,int radius=9){var k=Key(p);if(Cell(k,out _))return k;float d=float.MaxValue;Vector2Int? found=null;for(int z=-radius;z<=radius;z++)for(int x=-radius;x<=radius;x++){var c=k+new Vector2Int(x,z);if(!Cell(c,out _))continue;float t=(c-p).sqrMagnitude;if(t<d){d=t;found=c;}}return found;}
 static bool Direct(Vector3 a,Vector3 b,List<Vector3> samples){
  int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(XZ(a),XZ(b))/.52f));var tmp=new List<Vector3>();Vector3 prev=a;
  for(int j=1;j<=n;j++){var p=Vector2.Lerp(XZ(a),XZ(b),j/(float)n);if(!Ground(p,out var y)||Mathf.Abs(y.y-prev.y)>.75f||!world.CanWalk(prev,y,null))return false;tmp.Add(y);prev=y;}
  samples.AddRange(tmp);return true;
 }
 static bool Edge(Vector2Int a,Vector2Int b){
  if(edges.TryGetValue((a,b),out var ok))return ok;Cell(a,out var p);Cell(b,out var q);ok=Direct(p,q,new List<Vector3>());edges[(a,b)]=ok;return ok;
 }
 static List<Vector3> LocalAStar(Vector2Int start,Vector2Int goal,int margin){
  var dist=new Dictionary<Vector2Int,float>();var previous=new Dictionary<Vector2Int,Vector2Int>();var close=new HashSet<Vector2Int>();
  var open=new SortedSet<(float f,int x,int z)>();dist[start]=0;open.Add((Vector2.Distance(start,goal),start.x,start.y));
  int minx=Mathf.Min(start.x,goal.x)-margin,maxx=Mathf.Max(start.x,goal.x)+margin,minz=Mathf.Min(start.y,goal.y)-margin,maxz=Mathf.Max(start.y,goal.y)+margin;
  while(open.Count>0){var entry=open.Min;open.Remove(entry);var k=new Vector2Int(entry.x,entry.z);if(!close.Add(k))continue;
   if(k==goal){var path=new List<Vector3>();for(var p=goal;;p=previous[p]){Cell(p,out var v);path.Add(v);if(p==start)break;}path.Reverse();return path;}
   Cell(k,out var v0);
   for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){if(x==0&&z==0)continue;var n=k+new Vector2Int(x,z);if(n.x<minx||n.x>maxx||n.y<minz||n.y>maxz||close.Contains(n)||!Cell(n,out var v1))continue;if(x*z!=0&&(!Cell(k+new Vector2Int(x,0),out _)||!Cell(k+new Vector2Int(0,z),out _)))continue;float dy=Mathf.Abs(v1.y-v0.y);if(dy>.70f*(x*z==0?1:1.414f)||!Edge(k,n))continue;
    float g=dist[k]+(x*z==0?1:1.414f)+dy*2;if(dist.TryGetValue(n,out var old)&&g>=old)continue;dist[n]=g;previous[n]=k;open.Add((g+Vector2.Distance(n,goal),n.x,n.y));
   }
  }return null;
 }
 static bool Connect(Vector2Int a,Vector2Int b,List<Vector3> points){Cell(a,out var src);Cell(b,out var dst);if(Direct(src,dst,points))return true;var route=LocalAStar(a,b,13)??LocalAStar(a,b,35)??LocalAStar(a,b,60);if(route==null)return false;var tmp=new List<Vector3>();for(int i=1;i<route.Count;i++)if(!Direct(route[i-1],route[i],tmp))return false;points.AddRange(tmp);return true;}
 public static List<Vector3> FindLocalWalkablePath(MainlandWorld target,Vector3 start,Vector3 end){
  world=target;cache.Clear();edges.Clear();Physics.SyncTransforms();
  var a=Snap(XZ(start),9);var b=Snap(XZ(end),9);if(!a.HasValue||!b.HasValue)return null;
  var nodes=LocalAStar(a.Value,b.Value,35)??LocalAStar(a.Value,b.Value,60);if(nodes==null)return null;
  var path=new List<Vector3>{nodes[0]};
  for(int i=0;i<nodes.Count-1;){bool ok=false;
   for(int j=Mathf.Min(nodes.Count-1,i+9);j>i;j--){var tmp=new List<Vector3>();if(Vector2.Distance(XZ(nodes[i]),XZ(nodes[j]))>8.5f||!Direct(nodes[i],nodes[j],tmp))continue;path.AddRange(tmp);i=j;ok=true;break;}
   if(!ok)return null;
  }return path;
 }
 static Mesh Save(string name,Mesh mesh){string p=Dir+"/"+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(previous){EditorUtility.CopySerialized(mesh,previous);UnityEngine.Object.DestroyImmediate(mesh);return previous;}AssetDatabase.CreateAsset(mesh,p);return mesh;}
 static void Render(string name,List<Vector3> path){
  if(path.Count<2)return;const int columns=5;var v=new Vector3[path.Count*columns];var uv=new Vector2[v.Length];float[] offsets={-.72f,-.37f,0,.37f,.72f};
  for(int i=0;i<path.Count;i++){
   var p=path[i];var d=XZ(path[Mathf.Min(path.Count-1,i+1)])-XZ(path[Mathf.Max(0,i-1)]);d.Normalize();var side=new Vector2(-d.y,d.x);
   for(int j=0;j<columns;j++){var xz=XZ(p)+side*offsets[j];if(!Ground(xz,out var y,false))y=p;v[i*columns+j]=y+Vector3.up*.04f;uv[i*columns+j]=new(j/(float)(columns-1),i*.25f);}
  }var ix=new List<int>();for(int i=0;i<path.Count-1;i++)for(int j=0;j<columns-1;j++){int a=i*columns+j,b=a+1,c=a+columns,d=c+1;ix.AddRange(new[]{a,b,c,b,d,c});}
  var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=v,triangles=ix.ToArray(),uv=uv};mesh.RecalculateNormals();mesh.RecalculateBounds();var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=Save(name,mesh);go.AddComponent<MeshRenderer>().sharedMaterial=roadMat;
 }
 public static string Build(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();if(!world||world.countryTerrain==null)throw new InvalidOperationException("Country terrain missing");
  var data=JsonUtility.FromJson<Graph>(File.ReadAllText(Art+"Geography/GreeceWorldRegions.json"));var existing=GameObject.Find("Greek regional anchors and country roads");if(existing)UnityEngine.Object.DestroyImmediate(existing);root=new GameObject("Greek regional anchors and country roads").transform;map=root.gameObject.AddComponent<CountryMap>();roadMat=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Aegean_Path.mat");cache.Clear();edges.Clear();Physics.SyncTransforms();
  var sites=new List<CountryMap.Region>();var anchors=new Dictionary<string,Vector2Int>();
  foreach(var node in data.regions){var p=node.name=="Messenia"?XZ(UnityEngine.Object.FindFirstObjectByType<ZoneBindings>().arrival.position):Pos(node.lon,node.lat);var s=Snap(p);if(!s.HasValue)throw new InvalidOperationException("No dry geographic anchor: "+node.name);Cell(s.Value,out var point);var tr=new GameObject(node.name).transform;tr.SetParent(root,false);tr.position=point;anchors[node.name]=s.Value;sites.Add(new CountryMap.Region{label=node.name,description=node.description,longitude=node.lon,latitude=node.lat,anchor=tr});}
  var routes=new List<CountryMap.Route>();var failures=new List<string>();int land=0,sea=0;
  foreach(var route in data.routes){string name=route.origin+"_"+route.destination;
   if(route.mode=="sea"){Cell(anchors[route.origin],out var a);Cell(anchors[route.destination],out var b);routes.Add(new CountryMap.Route{origin=route.origin,destination=route.destination,bySea=true,centerline=new[]{a,b}});sea++;continue;}
   var keys=new List<Vector2Int>{anchors[route.origin]};foreach(var p in route.points.Skip(1).Take(route.points.Length-2)){var s=Snap(Pos(p.lon,p.lat));if(s.HasValue&&s.Value!=keys.Last())keys.Add(s.Value);}if(keys.Last()!=anchors[route.destination])keys.Add(anchors[route.destination]);
   Cell(keys[0],out var start);var path=new List<Vector3>{start};bool ok=true;for(int i=1;i<keys.Count;i++){if(Connect(keys[i-1],keys[i],path))continue;
    int j=i+1;for(;j<Mathf.Min(keys.Count,i+5);j++)if(Connect(keys[i-1],keys[j],path))break;
    if(j<Mathf.Min(keys.Count,i+5)){i=j;continue;}failures.Add(name+" at "+keys[i-1]+" to "+keys[i]);ok=false;break;}if(!ok)continue;
   Render("Country_road_"+name,path);routes.Add(new CountryMap.Route{origin=route.origin,destination=route.destination,centerline=path.ToArray()});land++;
  }
  map.regions=sites.ToArray();map.routes=routes.ToArray();map.zoneRaster=AssetDatabase.LoadAssetAtPath<TextAsset>(Art+"Geography/GreeceRegionZones.bytes");EditorUtility.SetDirty(map);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return $"{sites.Count} regional anchors; {land} continuous physical land routes, {sea} future maritime connections. Unresolved: {string.Join("; ",failures)}";
 }
 }
}
