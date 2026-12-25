using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Sigilla.EditorTools {
 /// <summary>Original historic city architecture in a native metric frame. Only documented dimensions are treated as measurements.</summary>
 public static class MesseneCityPass {
  const string Geo="Assets/Sigilla/Art/Geography/",Models="Assets/Sigilla/Art/Models/MesseneCity",Mats="Assets/Sigilla/Art/Materials/Realistic/";
  const float Angle=20;
  static HistoricalSiteReference site;static Transform city;static bool integrated;static string ActiveModels=Models;static Dictionary<string,Vector3> worldMarkers=new();static MeshCollider[] worldGround;static Material settlementRoad;static Vector3 placementOrigin=Vector3.zero;static System.Random rng;static Material stone,plaster,roof,wood,marble,paving,brick,water;
  [Serializable]sealed class P{public float x,z;public Vector3 V=>new(x,0,z);}
  [Serializable]sealed class Gate{public string label;public P point;}
  [Serializable]sealed class Layout{public P[] wall,urban;public Gate[] gates;}[Serializable]sealed class RoadLine{public Vector3[] points;}[Serializable]sealed class RoadLines{public RoadLine[] routes;}
  static Layout layout;static Vector3 E=Quaternion.Euler(0,Angle,0)*Vector3.right,N=Quaternion.Euler(0,Angle,0)*Vector3.forward;
  static Color activeTint=Color.white;static List<Vector4> protectedZones=new();static int houses,blocks,towers,wallSegments,streetSegments;static List<Vector3> roadPoints=new();
  static float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
  static Vector3 XZ(Vector3 p)=>new(p.x,0,p.z);
  static Vector3 At(Vector3 center,float x,float y,float z,float a=Angle)=>center+Quaternion.Euler(0,a,0)*new Vector3(x,y,z);
  static float Ground(Vector3 p){
   if(integrated){float best=float.MinValue;var wp=p+placementOrigin;var ray=new Ray(new Vector3(wp.x,5000,wp.z),Vector3.down);foreach(var mc in worldGround){var b=mc.bounds;if(wp.x<b.min.x-.01f||wp.x>b.max.x+.01f||wp.z<b.min.z-.01f||wp.z>b.max.z+.01f)continue;if(mc.Raycast(ray,out var hit,10000))best=Mathf.Max(best,hit.point.y);}if(best>float.MinValue)return best-placementOrigin.y;}else if(site.TryGround(p,out var h))return h.point.y;
   throw new InvalidOperationException("City point outside native terrain: "+p);
  }
  static bool Within(Vector3 p,P[] poly){bool inside=false;for(int i=0,j=poly.Length-1;i<poly.Length;j=i++){var a=poly[i];var b=poly[j];if((a.z>p.z)!=(b.z>p.z)&&p.x<(b.x-a.x)*(p.z-a.z)/(b.z-a.z)+a.x)inside=!inside;}return inside;}
  static bool Public(Vector3 p,float margin=0){foreach(var q in protectedZones){var d=Quaternion.Euler(0,-Angle,0)*(p-new Vector3(q.x,0,q.y));if(Mathf.Abs(d.x)<q.z+margin&&Mathf.Abs(d.z)<q.w+margin)return true;}return false;}
  static Vector3 Marker(string id)=>integrated?worldMarkers[id]:site.landmarks.Single(x=>x.id==id).marker.position;
  static void Protect(Vector3 p,float x,float z)=>protectedZones.Add(new Vector4(p.x,p.z,x,z));
    static Material Mat(string n){
   var original=AssetDatabase.LoadAssetAtPath<Material>(Mats+n+".mat");if(!original||n.Contains("Freshwater"))return original;
   string path=Mats+"Messene_"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(original);m.shader=Shader.Find("Sigilla/Realistic City Surface");AssetDatabase.CreateAsset(m,path);}return m;
  }
  // Batched geometry with physical-scale UVs and hard construction edges; no placeholder primitives in the scene.
  sealed class GeoBatch{
   public List<Vector3> v=new();public List<Vector2> uv=new();public List<Color32> colors=new();public List<int> ix=new();
   public void Tri(Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);for(int i=0;i<3;i++)colors.Add(activeTint);uv.Add(Vector2.zero);uv.Add(new(Vector3.Distance(a,b)/2,0));uv.Add(new(Vector3.Distance(a,c)/3,Vector3.Distance(b,c)/2));ix.Add(k);ix.Add(k+1);ix.Add(k+2);}
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);for(int i=0;i<4;i++)colors.Add(activeTint);float w=Vector3.Distance(a,b)/2,h=Vector3.Distance(a,d)/2;uv.Add(Vector2.zero);uv.Add(new(w,0));uv.Add(new(w,h));uv.Add(new(0,h));ix.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
  }
  sealed class Group{
   public string Name;public Dictionary<Material,GeoBatch> meshes=new();public Group(string n){Name=n;}
   public GeoBatch M(Material m){if(!meshes.TryGetValue(m,out var b))meshes[m]=b=new GeoBatch();return b;}
   public void Box(Material m,Vector3 pos,Vector3 size,float a=Angle){
    Vector3 P(float x,float y,float z)=>At(pos,x*size.x*.5f,y*size.y*.5f,z*size.z*.5f,a);
    var p0=P(-1,-1,-1);var p1=P(1,-1,-1);var p2=P(1,-1,1);var p3=P(-1,-1,1);var p4=P(-1,1,-1);var p5=P(1,1,-1);var p6=P(1,1,1);var p7=P(-1,1,1);
    var b=M(m);b.Quad(p0,p4,p5,p1);b.Quad(p1,p5,p6,p2);b.Quad(p2,p6,p7,p3);b.Quad(p3,p7,p4,p0);b.Quad(p4,p7,p6,p5);b.Quad(p0,p1,p2,p3);
   }
   public void Roof(Vector3 p,float w,float l,float eave,float rise,float a=Angle,bool ridgeX=true){
    if(!ridgeX){a+=90;float q=w;w=l;l=q;}Vector3 P(float x,float y,float z)=>At(p,x,y,z,a);float over=.35f;
    var a0=P(-w/2-over,eave,-l/2-over);var a1=P(w/2+over,eave,-l/2-over);var b0=P(-w/2-over,eave,l/2+over);var b1=P(w/2+over,eave,l/2+over);var r0=P(-w/2-over,eave+rise,0);var r1=P(w/2+over,eave+rise,0);
    var rm=M(roof);rm.Quad(a0,r0,r1,a1);rm.Quad(r0,b0,b1,r1);rm.Quad(a1,r1,r0,a0);rm.Quad(r1,b1,b0,r0);
    M(plaster).Tri(a0,b0,r0);M(plaster).Tri(a1,r1,b1);
    Box(wood,P(0,eave-.07f,-l/2-.28f),new(w+.7f,.18f,.18f),a);Box(wood,P(0,eave-.07f,l/2+.28f),new(w+.7f,.18f,.18f),a);Box(roof,P(0,eave+rise+.08f,0),new(w+.7f,.16f,.25f),a);
   }
   public void Column(Vector3 p,float height,float radius,bool corinth=false,float a=Angle){
    Box(stone,p+Vector3.up*.12f,new(radius*2.7f,.24f,radius*2.7f),a);
    var b=M(marble);const int S=24;int rings=4;float[] hs={.24f,.30f,height*.90f,height*.93f,height};float[] rs={radius*1.04f,radius,radius*.80f,radius*.86f,radius*1.29f};
    Vector3 P(int j,int k){float phi=2*Mathf.PI*k/S;float f=j==0||j>=3?1:(k%2==0?1:.94f);return p+new Vector3(Mathf.Cos(phi)*rs[j]*f,hs[j],Mathf.Sin(phi)*rs[j]*f);}
    for(int j=0;j<rings;j++)for(int k=0;k<S;k++)b.Quad(P(j,k),P(j+1,k),P(j+1,k+1),P(j,k+1));
    float cap=corinth?.25f:.16f;Box(marble,p+Vector3.up*(height+cap*.5f),new(radius*2.7f,cap,radius*2.7f),a);
    if(corinth)for(int j=0;j<8;j++){float phi=j*Mathf.PI/4;var cp=p+new Vector3(Mathf.Cos(phi)*radius*.84f,height-.16f,Mathf.Sin(phi)*radius*.84f);Box(marble,cp,new(radius*.48f,.30f,radius*.48f),j*45);}
   }
   public void Annulus(Material m,Vector3 p,float inner,float outer,float bottom,float top,float start,float end,int resolution){
    Vector3 P(float rad,float y,float t)=>At(p,Mathf.Cos(t)*rad,y,Mathf.Sin(t)*rad,0);var b=M(m);
    for(int k=0;k<resolution;k++){float t0=Mathf.Lerp(start,end,k/(float)resolution),t1=Mathf.Lerp(start,end,(k+1)/(float)resolution);
     b.Quad(P(inner,top,t0),P(inner,top,t1),P(outer,top,t1),P(outer,top,t0));
     b.Quad(P(inner,bottom,t0),P(inner,bottom,t1),P(inner,top,t1),P(inner,top,t0));
     b.Quad(P(outer,bottom,t1),P(outer,bottom,t0),P(outer,top,t0),P(outer,top,t1));}
   }
   public void Save(Transform parent,bool collision=true){
    var o=new GameObject(Name);o.transform.SetParent(parent,false);int i=0;foreach(var kv in meshes.OrderBy(x=>x.Key.name)){
     var b=kv.Value;if(b.ix.Count==0)continue;string nm=Name.Replace(" ","_").Replace("/","_").Replace("|","_")+"_"+i++;var mesh=new Mesh{name=nm,indexFormat=IndexFormat.UInt32};mesh.SetVertices(b.v);mesh.SetUVs(0,b.uv);mesh.SetColors(b.colors);mesh.SetTriangles(b.ix,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();string path=ActiveModels+"/"+nm+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(previous){previous.Clear();previous.indexFormat=IndexFormat.UInt32;previous.SetVertices(b.v);previous.SetUVs(0,b.uv);previous.SetColors(b.colors);previous.SetTriangles(b.ix,0);previous.RecalculateNormals();previous.RecalculateTangents();previous.RecalculateBounds();previous.UploadMeshData(false);EditorUtility.SetDirty(previous);UnityEngine.Object.DestroyImmediate(mesh);mesh=previous;}else AssetDatabase.CreateAsset(mesh,path);
     var child=new GameObject(kv.Key.name);child.transform.SetParent(o.transform,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;child.AddComponent<MeshRenderer>().sharedMaterial=kv.Key;
     if(collision&&(kv.Key==stone||kv.Key==plaster||kv.Key==marble||kv.Key==paving))child.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
   }
  }
  static float Level(Vector3 pos,float w,float l,float a=Angle){
   float max=float.MinValue;for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)max=Mathf.Max(max,Ground(At(pos,x*w*.5f,0,z*l*.5f,a)));return max+.10f;
  }
  static Vector3 Base(Vector3 p,float w,float l,float a=Angle){p.y=Level(p,w,l,a);return p;}
  static void Plinth(Group g,Vector3 p,float w,float l,float a=Angle,float top=.12f){
   float floor=float.MaxValue;for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)floor=Mathf.Min(floor,Ground(At(p,x*w*.5f,0,z*l*.5f,a)));
   float depth=Mathf.Max(.30f,p.y-floor+.18f);g.Box(stone,p+Vector3.up*(top-depth*.5f),new(w,depth,l),a);g.Box(paving,p+Vector3.up*top,new(w,.16f,l),a);
  }
  static void DoorWall(Group g,Vector3 p,float w,float wallH,float depth,float door,float a=Angle){
   float side=(w-door)*.5f;g.Box(plaster,At(p,-(door+side)*.5f,wallH*.5f,0,a),new(side,wallH,depth),a);g.Box(plaster,At(p,(door+side)*.5f,wallH*.5f,0,a),new(side,wallH,depth),a);g.Box(plaster,At(p,0,(wallH+2.25f)*.5f,0,a),new(door,wallH-2.25f,depth),a);g.Box(wood,At(p,0,2.25f,0,a),new(door+.20f,.22f,depth+.12f),a);
  }
  static void Temple(Group g,Vector3 p,float w,float l,float h,int front,int flank,float a=Angle,float foundation=float.NaN){
   p=Base(p,w+2,l+2,a);if(!float.IsNaN(foundation))p.y=foundation;Plinth(g,p,w+2,l+2,a);for(int i=0;i<3;i++)g.Box(marble,p+Vector3.up*(.18f+i*.29f),new(w+1.6f-i*.65f,.29f,l+1.6f-i*.65f),a);
   float y=.98f,ch=h*.54f,rad=w*.033f;for(int i=0;i<front;i++){float x=Mathf.Lerp(-w*.45f,w*.45f,i/(float)(front-1));g.Column(At(p,x,y,-l*.455f,a),ch,rad,false,a);g.Column(At(p,x,y,l*.455f,a),ch,rad,false,a);}
   for(int i=1;i<flank-1;i++){float z=Mathf.Lerp(-l*.455f,l*.455f,i/(float)(flank-1));g.Column(At(p,-w*.45f,y,z,a),ch,rad,false,a);g.Column(At(p,w*.45f,y,z,a),ch,rad,false,a);}
   float cellW=w*.58f,cellL=l*.67f,wallH=ch-.34f;var baseP=p+Vector3.up*y;g.Box(stone,At(baseP,-cellW*.5f,wallH*.5f,0,a),new(.6f,wallH,cellL),a);g.Box(stone,At(baseP,cellW*.5f,wallH*.5f,0,a),new(.6f,wallH,cellL),a);g.Box(stone,At(baseP,0,wallH*.5f,cellL*.5f,a),new(cellW,wallH,.6f),a);DoorWall(g,At(baseP,0,0,-cellL*.5f,a),cellW,wallH,.65f,2.2f,a);
   g.Box(marble,p+Vector3.up*(y+ch+.38f),new(w+.25f,.76f,l+.25f),a);for(int i=0;i<3;i++)g.Box(marble,p+Vector3.up*(y+ch+.8f+i*.13f),new(w+.4f+i*.10f,.13f,l+.4f+i*.10f),a);
   g.Roof(p,w+.3f,l+.3f,y+ch+1.1f,Mathf.Max(1.0f,h-(y+ch+1.1f)),a,false);
  }
  static void Stoa(Group g,Vector3 p,float l,float depth,float h,int count,float a=Angle,bool corinth=false,bool doubleRow=false,float foundation=float.NaN,bool passage=false){
   p=Base(p,l,depth,a);if(!float.IsNaN(foundation))p.y=foundation;Plinth(g,p,l,depth,a);g.Box(stone,p+Vector3.up*.12f,new(l,.25f,depth),a);
   for(int i=0;i<count;i++){float x=Mathf.Lerp(-l*.48f,l*.48f,i/(float)(count-1));g.Column(At(p,x,.27f,-depth*.38f,a),h*.70f,.36f,corinth,a);if(doubleRow&&i%2==0)g.Column(At(p,x,.27f,0,a),h*.66f,.32f,corinth,a);}
   if(!passage)g.Box(plaster,At(p,0,h*.36f,depth*.47f,a),new(l,h*.73f,.48f),a);else{float door=4.2f,half=(l-door)*.5f;for(int side=-1;side<=1;side+=2)g.Box(plaster,At(p,side*(door+half)*.5f,h*.36f,depth*.47f,a),new(half,h*.73f,.48f),a);g.Box(stone,At(p,0,(h*.73f+2.55f)*.5f,depth*.47f,a),new(door,Mathf.Max(.22f,h*.73f-2.55f),.52f),a);var q=At(p,0,0,depth*.5f+2.8f,a);float bottom=Ground(q);float rise=Mathf.Max(.05f,p.y+.13f-bottom);int steps=Mathf.Clamp(Mathf.CeilToInt(rise/.18f),1,15);for(int k=0;k<steps;k++){float t=(k+1)/(float)steps;var pt=At(p,0,0,depth*.5f+2.8f*(1-t),a);float yy=bottom+rise*t;pt.y=(bottom+yy)*.5f;g.Box(stone,pt,new(door,Mathf.Max(.10f,yy-bottom),2.8f/steps+.08f),a);}}
   g.Box(stone,At(p,-l*.49f,h*.28f,0,a),new(.44f,h*.55f,depth),a);g.Box(stone,At(p,l*.49f,h*.28f,0,a),new(.44f,h*.55f,depth),a);
   g.Box(marble,p+Vector3.up*(h*.76f),new(l+.20f,.50f,depth+.25f),a);g.Roof(p,l,depth,h*.82f,h*.18f,a);
  }
  static void GradeCivicTerraces(){
   // Preserve the measured terrain asset as the recoverable source. Build only local terraces
   // where public structures actually need a level floor; blend out in the existing slope.
   var raw=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Sigilla/Art/Models/MesseneHistoricalTerrain.asset");site.ground.sharedMesh=raw;Physics.SyncTransforms();
   var zones=new[]{("messene-theatre",55f,47f,22f),("messene-agora",105f,94f,27f),("52154983",52f,49f,22f),("278785543",56f,116f,29f),("287975074",13f,18f,9f),("messene-iseion",18f,22f,12f)};
   var targets=zones.Select(z=>{var p=Marker(z.Item1);p.y=Ground(p);return (center:p,hw:z.Item2,hl:z.Item3,blend:z.Item4);}).ToArray();
   var mesh=UnityEngine.Object.Instantiate(raw);mesh.name="MesseneCityTerracedGround";var v=mesh.vertices;
   for(int i=0;i<v.Length;i++){var p=v[i];float best=0,target=p.y;foreach(var z in targets){var d=Quaternion.Euler(0,-Angle,0)*(p-z.center);float outside=new Vector2(Mathf.Max(0,Mathf.Abs(d.x)-z.hw),Mathf.Max(0,Mathf.Abs(d.z)-z.hl)).magnitude;float w=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(outside/z.blend));if(w>best){best=w;target=z.center.y;}}
    v[i].y=Mathf.Lerp(p.y,target,best);
   }
   mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();string path="Assets/Sigilla/Art/Models/MesseneCityTerracedGround.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
   site.GetComponent<MeshFilter>().sharedMesh=mesh;site.ground.sharedMesh=null;site.ground.sharedMesh=mesh;Physics.SyncTransforms();
   foreach(var m in site.landmarks){var p=m.marker.position;p.y=Ground(p);m.marker.position=p;}
   foreach(var outline in site.referenceOutlines)for(int i=0;i<outline.points.Length;i++){var p=outline.points[i];p.y=Ground(p)+.25f;outline.points[i]=p;}
   var sc=site.streetCenter;sc.y=Ground(sc);site.streetCenter=sc;EditorUtility.SetDirty(site);
  }
  static void BuildCivic(){
   var tc=Marker("messene-theatre");Protect(tc,60,62);var g=new Group("Theatre of Messene");
   var p=tc;p.y=Level(p,26,26);g.Annulus(paving,p,0,11.78f,-.35f,.08f,0,Mathf.PI*2,72);
   for(int row=0;row<28;row++){float inner=12.4f+row*1.46f,outer=inner+1.46f;float y=.35f+row*.43f;for(int wedge=0;wedge<9;wedge++){float t0=Mathf.PI*wedge/9+.013f,t1=Mathf.PI*(wedge+1)/9-.013f;g.Annulus(stone,p,inner,outer,-.5f,y,t0,t1,10);g.Annulus(marble,p,inner,inner+.52f,y,y+.40f,t0,t1,10);} }
   g.Annulus(stone,p,53.42f,55.0f,-1,12.6f,0,Mathf.PI,80);
   var sk=At(p,0,0,-18,0);g.Box(stone,sk+Vector3.up*.6f,new(40,1.2f,9),0);g.Box(plaster,sk+new Vector3(0,3,-4.2f),new(39,5.2f,.65f),0);for(int i=0;i<8;i++)g.Column(sk+new Vector3(-17.5f+i*5,1.2f,-1.7f),3.7f,.37f,false,0);g.Box(stone,sk+Vector3.up*5.15f,new(40,.6f,9),0);g.Roof(sk,40,9,5.45f,1.45f,0);
   g.Save(city);
   var agora=Marker("messene-agora");Protect(agora,112,101);g=new Group("Agora and four market stoas");p=Base(agora,190,170);Plinth(g,p,190,170);
   Stoa(g,At(p,0,0,88),196,14,7.3f,45,Angle,false,true,p.y+.25f,true);Stoa(g,At(p,0,0,-88),185,9,6.1f,44,Angle+180,false,false,p.y+.25f,true);
   Stoa(g,At(p,-96,0,0),167,11,6.5f,40,Angle-90,false,false,p.y+.25f,true);Stoa(g,At(p,96,0,0),167,11,6.5f,40,Angle+90,false,false,p.y+.25f,true);
   var th=Marker("messene-queen-temple");Temple(g,th,12,23,9,6,11,Angle+90,p.y+.25f);
   var fountain=Marker("messene-arsinoe");fountain=Base(fountain,41,9);Plinth(g,fountain,42,10);g.Box(stone,fountain+Vector3.up*.45f,new(41,.8f,9));g.Box(water,fountain+Vector3.up*.90f,new(38,.05f,5.7f));g.Box(marble,At(fountain,0,2.4f,4.0f),new(41,4.2f,.8f));for(int i=0;i<12;i++)g.Column(At(fountain,-19+i*3.4f,.9f,2.7f),3.5f,.28f);g.Box(stone,At(fountain,0,4.5f,3.8f),new(41,.5f,4.2f));
   // Market tables, stone plinths and varied wooden awnings, not a row of identical buildings.
   for(int i=0;i<26;i++){float x=-78+i*6.1f,z=i%2==0?69:-69;var s=At(p,x,0,z);s.y=p.y+.28f;g.Box(wood,s+Vector3.up*.92f,new(R(2.2f,3.6f),.16f,1.35f));for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2)g.Box(wood,At(s,dx*.85f,.45f,dz*.49f),new(.16f,.9f,.16f));if(i%3==0){for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2)g.Box(wood,At(s,dx*1.5f,1.35f,dz*.8f),new(.14f,2.7f,.14f));g.Roof(s,3.5f,2.1f,2.75f,.45f);}}
   g.Save(city);
   var ascl=Marker("52154983");Protect(ascl,64,78);g=new Group("Asklepieion sanctuary");
   p=Base(ascl,95,90);Plinth(g,p,95,90);Stoa(g,At(p,0,0,39.4f),71.91f,10,6.3f,23,Angle,true,true,p.y+.25f);Stoa(g,At(p,0,0,-39.4f),71.91f,10,6.3f,23,Angle+180,true,true,p.y+.25f,true);
   Stoa(g,At(p,-41.8f,0,0),66.67f,10,6.3f,21,Angle-90,true,true,p.y+.25f,true);Stoa(g,At(p,41.8f,0,0),66.67f,10,6.3f,21,Angle+90,true,true,p.y+.25f,true);
   Temple(g,p,13.67f,27.94f,9,6,12,Angle+90,p.y+.25f);var altar=At(p,23,0,0);altar.y=p.y+.25f;g.Box(marble,altar+Vector3.up*.68f,new(4.5f,1.35f,6),Angle);g.Box(marble,altar+Vector3.up*1.42f,new(5,.25f,6.5f));
   for(int i=0;i<18;i++){float a=i*2*Mathf.PI/18;var pedestal=At(p,Mathf.Cos(a)*28,0,Mathf.Sin(a)*23);pedestal.y=p.y+.25f;g.Box(marble,pedestal+Vector3.up*.48f,new(.95f,.95f,.95f));}
   g.Save(city);
   var stadium=Marker("278785543");Protect(stadium,56,120);g=new Group("Stadium gymnasium and palaistra");
   p=Base(stadium,62,185,Angle);Plinth(g,p,62,185,Angle);g.Box(paving,p+Vector3.up*.2f,new(28,.18f,176),Angle);
   // Northern horseshoe seating with 18 rows; track extends south rather than a Roman closed arena.
   var north=At(p,0,.2f,69,Angle);for(int row=0;row<18;row++){float ri=14+row*.77f;for(int w=0;w<6;w++)g.Annulus(stone,north,ri,ri+.77f,-.2f,.25f+row*.36f,Mathf.PI*w/6+.012f,Mathf.PI*(w+1)/6-.012f,12);}
   Stoa(g,At(p,0,0,98),62,10,6.0f,20,Angle,false,true,p.y+.25f);Stoa(g,At(p,-33,0,12),128,7,5.5f,37,Angle+90,false,false,p.y+.25f);Stoa(g,At(p,33,0,4),166,7,5.5f,48,Angle-90,false,false,p.y+.25f);
   var palais=At(p,-54,0,-41);palais=Base(palais,34,34);Plinth(g,palais,34,34);for(int t=0;t<4;t++)Stoa(g,At(palais,0,0,17,Angle+t*90),30,4.5f,4.8f,12,Angle+t*90+180);
   g.Save(city);
   p=Marker("287975074");Protect(p,14,17);g=new Group("Artemis Limnatis hillside sanctuary");Temple(g,p,9,15,7,4,8,Angle+90);g.Save(city);
   p=Marker("messene-iseion");Protect(p,19,23);g=new Group("Isis sanctuary reconstructed court");p=Base(p,28,36);Plinth(g,p,28,36);Temple(g,p,8,14,6,4,7,Angle);g.Save(city);
  }
  static void Room(Group g,Vector3 center,float w,float l,float h,float a,bool ruined=false){
   float thick=.32f;g.Box(plaster,At(center,-w*.5f+thick*.5f,h*.5f,0,a),new(thick,h,l),a);g.Box(plaster,At(center,w*.5f-thick*.5f,h*.5f,0,a),new(thick,h,l),a);
   g.Box(plaster,At(center,0,h*.5f,l*.5f-thick*.5f,a),new(w,h,thick),a);
   DoorWall(g,At(center,0,0,-l*.5f+thick*.5f,a),w,h,thick,1.55f,a);
   if(!ruined)g.Roof(center,w,l,h,R(.75f,1.4f),a,R(0,1)>.38f);
   else {g.Box(wood,At(center,-w*.25f,h-.12f,0,a),new(.16f,.19f,l),a);g.Box(wood,At(center,w*.25f,h-.12f,0,a),new(.16f,.19f,l),a);}
  }
  static void House(Group g,Vector3 center,float w,float l,int variant){
   float a=Angle+(variant%2==0?0:180);var p=Base(center,w,l,a);activeTint=Color.Lerp(new Color(.82f,.72f,.60f,1),new Color(1,.98f,.89f,1),R(0,1));Plinth(g,p,w,l,a);
   float h=R(2.9f,3.55f);float rear=R(4.0f,5.9f),wing=R(3.0f,4.7f);bool upper=variant%7==0,ruin=variant==17||variant==19;int type=variant%6;
   var back=At(p,0,.15f,l*.5f-rear*.5f,a);
   if(type==2){float half=w*.53f;Room(g,At(back,-w*.23f,0,0,a),half,rear,h,a,ruin);Room(g,At(back,w*.245f,0,0,a),w-half,rear,h*.94f,a,false);}
   else Room(g,back,w,rear,h,a,ruin);
   if(upper&&!ruin){var up=back+Vector3.up*h;g.Box(plaster,up+Vector3.up*1.1f,new(w*.69f,2.2f,rear*.80f),a);g.Roof(up,w*.7f,rear*.82f,2.2f,1.1f,a);}
   // Pastas porch, courtyard and a varying number of accessible room wings.
   if(type!=4){int count=type==1?3:4;for(int i=0;i<count;i++){float px=Mathf.Lerp(-w*.35f,w*.35f,i/(float)(count-1));g.Column(At(p,px,.18f,l*.5f-rear-.6f,a),2.65f,.16f,false);}
    g.Box(wood,At(p,0,2.92f,l*.5f-rear-.65f,a),new(w-.8f,.17f,1.7f),a);g.Roof(At(p,0,0,l*.5f-rear-.68f,a),w-.7f,1.8f,3.03f,.35f,a);}
   float sideLen=l-rear-R(1.7f,3.2f),sideH=R(2.75f,3.35f);
   if(type!=1){var left=At(p,-w*.5f+wing*.5f,.14f,-l*.5f+sideLen*.5f,a);Room(g,left,sideLen,wing,sideH,a+90,ruin&&type==5);}
   if(type!=3&&type!=4){float rightW=R(2.9f,4.0f);float rightLen=sideLen*R(.50f,.94f);var right=At(p,w*.5f-rightW*.5f,.14f,-l*.5f+rightLen*.5f,a);Room(g,right,rightLen,rightW,sideH,a-90,false);}
   if(type==4){var shop=At(p,-w*.26f,.14f,-l*.32f,a);Room(g,shop,w*.42f,l*.28f,2.9f,a);}
   float frontH=R(2.45f,2.85f),door=R(1.4f,1.95f);DoorWall(g,At(p,0,.10f,-l*.5f+.18f,a),w,frontH,.42f,door,a);
   // Offset stone sill and open stairs into the court; never put a solid block across the doorway.
   g.Box(stone,At(p,-w*.29f,.22f,-l*.5f+.18f,a),new(w*.42f,.38f,.52f),a);g.Box(stone,At(p,w*.29f,.22f,-l*.5f+.18f,a),new(w*.42f,.38f,.52f),a);
   g.Box(wood,At(p,door*.5f+.09f,1.19f,-l*.5f-.05f,a),new(.18f,2.25f,.19f),a);g.Box(wood,At(p,-door*.5f-.09f,1.19f,-l*.5f-.05f,a),new(.18f,2.25f,.19f),a);
   var street=At(p,0,0,-l*.5f-1.6f,a);float bottom=Ground(street),change=Mathf.Max(0,p.y+.15f-bottom);int steps=Mathf.Clamp(Mathf.CeilToInt(change/.19f),1,11);
   for(int k=0;k<steps;k++){float t=(k+1)/(float)steps;var q=At(p,0,0,-l*.5f-1.6f+t*1.5f,a);float yy=bottom+change*t;q.y=(bottom+yy)*.5f;g.Box(stone,q,new(door,Mathf.Max(.08f,yy-bottom),1.6f/steps+.06f),a);}
   // Furnish different uses with restrained, unique external details; no repeated model copies.
   if(type==4||type==0){var q=At(p,-w*.22f,.15f,-l*.24f,a);g.Box(wood,q+Vector3.up*.92f,new(R(1.6f,2.4f),.14f,.72f),a);for(int k=-1;k<=1;k+=2)g.Box(wood,At(q,k*.65f,.45f,0,a),new(.15f,.90f,.65f),a);}
   if(variant%3==0){g.Box(brick,At(p,-w*.27f,.9f,-l*.5f+.12f,a),new(1.8f,1.35f,.23f),a);}
   activeTint=Color.white;houses++;
  }
  // Peripheral houses still have real courts, varied roof silhouettes, thresholds, and wall openings,
  // but no expensive interior furniture/column detailing. Keep the high-detail civic approaches.
  static void HouseShell(Group g,Vector3 center,float w,float l,int variant){
   float a=Angle+(variant%2==0?0:180);var p=Base(center,w,l,a);activeTint=Color.Lerp(new Color(.82f,.72f,.60f,1),new Color(1,.98f,.89f,1),R(0,1));Plinth(g,p,w,l,a);
   var rear=At(p,0,.12f,l*.27f,a);float h=R(2.85f,4.0f),depth=l*R(.31f,.42f);
   g.Box(plaster,rear+Vector3.up*h*.5f,new(w,h,depth),a);g.Roof(rear,w,depth,h,R(.7f,1.3f),a);
   float wing=w*R(.21f,.31f),length=l*.55f;
   if(variant%3!=1){var q=At(p,-w*.5f+wing*.5f,.12f,-l*.18f,a);g.Box(plaster,q+Vector3.up*1.5f,new(wing,3,length),a);g.Roof(q,wing,length,3,.8f,a,false);}
   if(variant%3!=2){var q=At(p,w*.5f-wing*.5f,.12f,-l*.17f,a);g.Box(plaster,q+Vector3.up*1.5f,new(wing,3,length*R(.6f,1)),a);g.Roof(q,wing,length*.88f,3,.8f,a,false);}
   DoorWall(g,At(p,0,.12f,-l*.5f+.18f,a),w,2.7f,.40f,R(1.5f,1.9f),a);
   activeTint=Color.white;houses++;
  }
  static bool LotOK(Vector3 p,float w,float l){
   if(!Within(p,layout.urban)||Public(p,12))return false;
   float lo=float.MaxValue,hi=float.MinValue;for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){var q=At(p,x*w*.48f,0,z*l*.48f);if(!Within(q,layout.urban)||Public(q,5))return false;float h=Ground(q);lo=Mathf.Min(lo,h);hi=Mathf.Max(hi,h);}return hi-lo<3.0f;
  }
  static void RoadStrip(Group g,Vector3 a,Vector3 b,float w){
   var d=(b-a);d.y=0;float len=d.magnitude;if(len<2)return;d/=len;var s=Vector3.Cross(Vector3.up,d);
   int n=Mathf.CeilToInt(len/3.5f);var batch=g.M(paving);
   for(int i=0;i<n;i++){Vector3 p=Vector3.Lerp(a,b,i/(float)n),q=Vector3.Lerp(a,b,(i+1)/(float)n);var mid=(p+q)*.5f;if(!Within(mid,layout.urban)||Public(mid,1))continue;
    Vector3 P(Vector3 x,float offset){var pt=x+s*offset;pt.y=Ground(pt)+.02f;return pt;}
    var v0=P(p,-w*.5f);var v1=P(p,w*.5f);var v2=P(q,w*.5f);var v3=P(q,-w*.5f);
    if(Vector3.Cross(v1-v0,v2-v0).y>0)batch.Quad(v0,v1,v2,v3);else batch.Quad(v3,v2,v1,v0);streetSegments++;roadPoints.Add(mid);
   }
  }
  static void ApplyRoadMask(Vector3 origin,float[] xs,float[] zs){
   if(integrated){var terrain=GameObject.Find("Greece | native authoring terrain");var m=terrain.GetComponentInChildren<MeshRenderer>().sharedMaterial;m.SetFloat("_SiteRoadMapStrength",1);EditorUtility.SetDirty(m);return;}
   const int W=2048;const float min=-1500,size=3000;var data=new Color32[W*W];
   for(int z=0;z<W;z++)for(int x=0;x<W;x++){var p=new Vector3(min+(x+.5f)*size/W,0,min+(z+.5f)*size/W);if(!Within(p,layout.urban)||Public(p,1))continue;
    var q=Quaternion.Euler(0,-Angle,0)*(p-origin);float dx=Mathf.Abs(q.x-Mathf.Round(q.x/105f)*105f),dz=Mathf.Abs(q.z-Mathf.Round(q.z/39f)*39f);
    float v=Mathf.Max(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,3.4f,dx)),1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,2.8f,dz)));byte b=(byte)Mathf.RoundToInt(v*255);data[z*W+x]=new Color32(b,b,b,255);if(b>120)streetSegments++;
   }
   var tex=new Texture2D(W,W,TextureFormat.RGBA32,false,true);tex.SetPixels32(data);tex.Apply();string path=Geo+"MesseneUrbanRoadMask.png";System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
   AssetDatabase.StopAssetEditing();AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();AssetDatabase.StartAssetEditing();
   var mat=site.GetComponent<MeshRenderer>().sharedMaterial;mat.SetTexture("_SiteRoadMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetFloat("_SiteRoadMapStrength",1);mat.SetVector("_SiteRoadRect",new Vector4(min,min,size,size));EditorUtility.SetDirty(mat);
  }
  static void BuildDistricts(){
   // Variable city blocks along the documented Hippodamian orientation, each with a 7 by 2 lot system.
   var origin=Marker("messene-agora");origin.y=0;
   float[] xs=Enumerable.Range(-11,23).Select(i=>i*105f).ToArray(),zs=Enumerable.Range(-20,41).Select(i=>i*39f).ToArray();
   int block=0;
   for(int iz=0;iz<zs.Length-1;iz++)for(int ix=0;ix<xs.Length-1;ix++){
    float bx=(xs[ix]+xs[ix+1])*.5f,bz=(zs[iz]+zs[iz+1])*.5f;var center=At(origin,bx,0,bz);if(!Within(center,layout.urban)&&!Within(At(center,-40,0,0),layout.urban)&&!Within(At(center,40,0,0),layout.urban))continue;
    var g=new Group("Residential_Block_"+block++);int start=houses;
    for(int row=0;row<2;row++)for(int col=0;col<7;col++){float offX=-45+15*col,offZ=(row==0?-1:1)*9;var p=At(center,offX,0,offZ);float w=R(11.9f,14.4f),l=R(12.2f,16.0f);if(!LotOK(p,w,l)||rng.NextDouble()<.045)continue;int variant=rng.Next(0,10)*2+(row==0?0:1);if(Vector2.Distance(new(p.x,p.z),new(origin.x,origin.z))<340)House(g,p,w,l,variant);else HouseShell(g,p,w,l,variant);}
    if(houses>start){g.Save(city);blocks++;}
   }
   ApplyRoadMask(origin,xs,zs);
  }
  static void BuildWalls(){
   // Approximate surveyed/source-reconstructed circuit; no claim that simplified trace is the complete 9.5 km original.
   var gatePts=layout.gates.Select(x=>x.point.V).ToArray();int group=0;var g=new Group("Fortification sector "+group);
   for(int i=1;i<layout.wall.Length;i++){
    var a=layout.wall[i-1].V;var b=layout.wall[i].V;float length=Vector3.Distance(a,b);int n=Mathf.CeilToInt(length/8);var d=(b-a).normalized;float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
    for(int j=0;j<n;j++){var p=Vector3.Lerp(a,b,(j+.5f)/n);if(gatePts.Any(x=>Vector2.Distance(new(x.x,x.z),new(p.x,p.z))<13))continue;float y0=Ground(Vector3.Lerp(a,b,j/(float)n)),y1=Ground(Vector3.Lerp(a,b,(j+1f)/n));float y=Mathf.Max(y0,y1);p.y=y;float depth=4.4f+Mathf.Abs(y1-y0);g.Box(stone,p+Vector3.up*(4.4f-depth*.5f),new(2.3f,depth,length/n+.07f),angle);
     for(int s=0;s<3;s++){var w=p+d*((s-1)*length/n/3);g.Box(stone,w+Vector3.up*4.85f,new(2.4f,.9f,length/n/6),angle);}
     wallSegments++;
    }
    if(i%4==0||i==layout.wall.Length-1){g.Save(city);g=new Group("Fortification sector "+(++group));}
    if(i%2==0&&!gatePts.Any(x=>Vector3.Distance(x,a)<17)){var t=new Group("Defensive tower "+i);var p=Base(a,9,9,angle);Plinth(t,p,9,9,angle);t.Box(stone,p+Vector3.up*3.5f,new(8.7f,7,8.7f),angle);for(int j=0;j<4;j++)for(int k=0;k<4;k++)if(j==0||j==3||k==0||k==3)t.Box(stone,At(p,-4.05f+j*2.7f,7.45f,-4.05f+k*2.7f,angle),new(1.2f,.9f,1.2f),angle);t.Save(city);towers++;}
   }
   foreach(var gate in layout.gates){var pt=gate.point.V;float best=float.MaxValue;Vector3 tang=Vector3.right;for(int i=1;i<layout.wall.Length;i++){var a=layout.wall[i-1].V;var dd=layout.wall[i].V-a;float k=Mathf.Clamp01(Vector3.Dot(pt-a,dd)/Mathf.Max(.001f,dd.sqrMagnitude));float dis=Vector3.Distance(pt,a+dd*k);if(dis<best){best=dis;tang=dd.normalized;}}float ga=Mathf.Atan2(-tang.z,tang.x)*Mathf.Rad2Deg;var p=Base(pt,21,20,ga);var gg=new Group(gate.label);Plinth(gg,p,24,17,ga);for(int side=-1;side<=1;side+=2){var q=At(p,side*10,0,0,ga);gg.Box(stone,q+Vector3.up*4,new(8,8,9),ga);gg.Box(stone,q+Vector3.up*8.15f,new(9,.3f,10),ga);for(int k=0;k<4;k++){gg.Box(stone,At(q,-3.6f+k*2.4f,8.7f,-4.4f,ga),new(1.1f,1.1f,1.2f),ga);gg.Box(stone,At(q,-3.6f+k*2.4f,8.7f,4.4f,ga),new(1.1f,1.1f,1.2f),ga);}}
    if(gate.label.Contains("Arcadian")){gg.Annulus(stone,p,9,10.5f,0,4.5f,0,Mathf.PI*.85f,28);gg.Annulus(stone,p,9,10.5f,0,4.5f,Mathf.PI*1.15f,Mathf.PI*2,28);}else gg.Box(stone,p+Vector3.up*5.6f,new(13,1.1f,3.3f),ga);
    for(int side=-1;side<=1;side+=2){var q=At(p,0,0,side*14,ga);float bottom=Ground(q),rise=Mathf.Max(0,p.y+.13f-bottom);int steps=Mathf.Clamp(Mathf.CeilToInt(rise/.19f),1,30);for(int k=0;k<steps;k++){float t=(k+1)/(float)steps;var r=At(p,0,0,side*(14-5.5f*t),ga);float yy=bottom+rise*t;r.y=(bottom+yy)*.5f;gg.Box(stone,r,new(7.4f,Mathf.Max(.10f,yy-bottom),5.5f/steps+.06f),ga);}}
    gg.Save(city);if(integrated){var normal=Quaternion.Euler(0,ga,0)*Vector3.forward;if(Vector3.Dot(normal,pt)<0)normal=-normal;var anchor=new GameObject(gate.label+" exterior approach");anchor.transform.SetParent(city,false);var q=pt+normal*24;q.y=Ground(q);anchor.transform.localPosition=q;}
   }
  }
  public static string RepairCivic(){integrated=false;ActiveModels=Models;
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/MesseneTerrain.unity");site=UnityEngine.Object.FindFirstObjectByType<HistoricalSiteReference>();city=GameObject.Find("Messene historic urban fabric").transform;rng=new System.Random(73041);protectedZones.Clear();activeTint=Color.white;
   stone=Mat("Real_Weathered_Stone_city");plaster=Mat("Real_Plaster_city");roof=Mat("Real_Weathered_Terracotta");wood=Mat("Real_Old_Cedar");marble=Mat("Real_Temple_Marble");paving=Mat("Real_Limestone_Walkway");brick=Mat("Real_Plaster_market");water=Mat("Real_M_Inland_Freshwater");
   foreach(string n in new[]{"Theatre of Messene","Agora and four market stoas","Asklepieion sanctuary","Stadium gymnasium and palaistra","Artemis Limnatis hillside sanctuary","Isis sanctuary reconstructed court"}){var t=city.Find(n);if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);}
   AssetDatabase.StartAssetEditing();try{BuildCivic();}finally{AssetDatabase.StopAssetEditing();}AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Public structures rebuilt on unified compound floor elevations.";
  }
  static void InitSettlementMaterials(){stone=Mat("Real_Weathered_Stone_city");plaster=Mat("Real_Plaster_city");roof=Mat("Real_Weathered_Terracotta");wood=Mat("Real_Old_Cedar");marble=Mat("Real_Temple_Marble");paving=Mat("Real_Limestone_Walkway");brick=Mat("Real_Plaster_market");water=Mat("Real_M_Inland_Freshwater");}
  static float LotGrade(Vector3 p,float w,float l,float a){float lo=float.MaxValue,hi=float.MinValue;for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){float y=Ground(At(p,x*w*.5f,0,z*l*.5f,a));lo=Mathf.Min(lo,y);hi=Mathf.Max(hi,y);}return hi-lo;}
  static void HillsideHouse(Group g,Vector3 center,float w,float l,float a,bool coastal,int variant){
   var p=Base(center,w,l,a);Plinth(g,p,w,l,a);float back=R(.35f,.48f)*l,h=R(2.6f,3.8f);float width=R(.70f,1f)*w;activeTint=Color.Lerp(new Color(.72f,.62f,.48f,1),new Color(1,.98f,.90f,1),R(0,1));var rear=At(p,R(-w*.1f,w*.1f),.14f,l*.27f,a);g.Box(stone,rear+Vector3.up*.39f,new(width,.74f,back),a);g.Box(plaster,rear+Vector3.up*(.74f+(h-.74f)*.5f),new(width,h-.74f,back),a);g.Roof(rear,width,back,h,R(.45f,1.05f),a);
   float wing=w*R(.25f,.40f),length=R(.40f,.63f)*l,side=variant%2==0?1:-1;var q=At(p,side*(w*.5f-wing*.5f),.12f,-l*.13f,a);if(variant%4!=3){float wh=R(2.4f,3.1f);g.Box(stone,q+Vector3.up*.32f,new(wing,.64f,length),a);g.Box(plaster,q+Vector3.up*(.64f+(wh-.64f)*.5f),new(wing,wh-.64f,length),a);g.Roof(q,wing,length,wh,R(.45f,.85f),a,false);}
   for(int s=-1;s<=1;s+=2){if(s!=side||variant%4==3)g.Box(stone,At(p,s*(w*.5f-.16f),.84f,-l*.13f,a),new(.32f,1.65f,l*.67f),a);g.Box(stone,At(p,s*w*.31f,.83f,-l*.5f+.18f,a),new(w*.35f,1.6f,.37f),a);}
   var door=At(p,0,.15f,-l*.5f-.15f,a);float gy=Ground(door);g.Box(stone,new Vector3(door.x,(p.y+gy)*.5f,door.z),new(1.7f,Mathf.Max(.18f,p.y-gy+.12f),.82f),a);if(variant%3==0){var q2=At(p,-side*w*.25f,.12f,-l*.13f,a);g.Box(wood,q2+Vector3.up*.70f,new(1.9f,.16f,.72f),a);for(int k=-1;k<=1;k+=2)g.Box(wood,At(q2,k*.7f,.36f,0,a),new(.14f,.72f,.60f),a);}if(coastal&&variant%5==0){var store=At(p,0,.15f,-l*.17f,a);g.Box(wood,store+Vector3.up*1.16f,new(w*.56f,.17f,2.4f),a);for(int k=-1;k<=1;k+=2)g.Box(wood,At(store,k*w*.23f,.58f,0,a),new(.18f,1.16f,.18f),a);}activeTint=Color.white;houses++;
  }
  static Vector3[] SmoothLane(Vector3[] control){var list=new List<Vector3>();for(int i=1;i<control.Length;i++){var a=control[i-1];var b=control[i];int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/3f));for(int j=0;j<n;j++)list.Add(Vector3.Lerp(a,b,j/(float)n));}list.Add(control.Last());return list.ToArray();}
  static void RoadOpen(Group g,Vector3[] path,float width){var batch=g.M(settlementRoad?settlementRoad:paving);for(int i=1;i<path.Length;i++){var a=path[i-1];var b=path[i];var d=(b-a).normalized;var s=Vector3.Cross(Vector3.up,d);Vector3 P(Vector3 p,float d){var q=p+s*d;q.y=Ground(q)+.055f;return q;}Vector3 p0=P(a,-width*.5f),p1=P(a,width*.5f),p2=P(b,width*.5f),p3=P(b,-width*.5f);if(Vector3.Cross(p1-p0,p2-p0).y>0)batch.Quad(p0,p1,p2,p3);else batch.Quad(p3,p2,p1,p0);}}
  static Vector3[] TerrainLane(Vector3[] controls){var pts=new List<Vector3>();foreach(var p in controls){float best=float.MaxValue;Vector3 choose=p;for(int dx=-2;dx<=2;dx++)for(int dz=-2;dz<=2;dz++){var q=p+new Vector3(dx*8,0,dz*8);float g=LotGrade(q,8,8,0),cost=g*5+Vector3.Distance(q,p)*.2f;if(cost<best){best=cost;choose=q;}}pts.Add(choose);}return SmoothLane(pts.ToArray());}
  static string MakeRegionalSettlement(bool thouria){var root=GameObject.Find("Greece | native authoring terrain");var name=thouria?"Thouria | ridge settlement and sanctuary":"Pharai | coastal hill settlement";var old=GameObject.Find(name);if(old)UnityEngine.Object.DestroyImmediate(old);placementOrigin=thouria?LivingWorldAuthoringPass.GeoWorld(22.0506864,37.1100352):LivingWorldAuthoringPass.GeoWorld(22.110939,37.037758);city=new GameObject(name).transform;city.position=placementOrigin;integrated=true;ActiveModels="Assets/Sigilla/Art/Models/"+(thouria?"ThouriaLivingWorld":"PharaiLivingWorld");if(!AssetDatabase.IsValidFolder(ActiveModels))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models",thouria?"ThouriaLivingWorld":"PharaiLivingWorld");worldGround=root.GetComponentsInChildren<MeshCollider>().Where(m=>{var b=m.bounds;return b.max.x>=placementOrigin.x-2500&&b.min.x<=placementOrigin.x+2500&&b.max.z>=placementOrigin.z-2500&&b.min.z<=placementOrigin.z+2500;}).ToArray();Physics.SyncTransforms();rng=new System.Random(thouria?357733:570596);houses=0;activeTint=Color.white;InitSettlementMaterials();
   var main=new List<Vector3[]>();Vector3 Q(float x,float z)=>new Vector3(x,0,z);
   if(thouria){main.Add(TerrainLane(new[]{Q(-20,-470),Q(-45,-345),Q(-12,-210),Q(-35,-93),Q(0,35),Q(25,160),Q(5,270),Q(35,392),Q(10,480)}));main.Add(TerrainLane(new[]{Q(-105,-390),Q(-120,-255),Q(-125,-100),Q(-110,30),Q(-92,180),Q(-115,320)}));main.Add(TerrainLane(new[]{Q(76,-318),Q(65,-160),Q(100,-15),Q(92,138),Q(98,257),Q(84,355)}));main.Add(TerrainLane(new[]{Q(-230,-170),Q(-160,-135),Q(-96,-85),Q(-25,-70),Q(75,-50),Q(165,-24)}));}
   else{main.Add(TerrainLane(new[]{Q(-25,-380),Q(12,-265),Q(-35,-170),Q(20,-68),Q(0,20),Q(34,150),Q(-12,260),Q(42,365)}));main.Add(TerrainLane(new[]{Q(-165,-270),Q(-140,-155),Q(-115,-40),Q(-138,85),Q(-94,210),Q(-135,345)}));main.Add(TerrainLane(new[]{Q(148,-260),Q(117,-145),Q(146,-20),Q(126,110),Q(112,234),Q(155,318)}));main.Add(TerrainLane(new[]{Q(-270,-83),Q(-178,-110),Q(-70,-70),Q(10,-10),Q(105,-1),Q(225,45)}));main.Add(TerrainLane(new[]{Q(-230,155),Q(-135,130),Q(-45,98),Q(45,133),Q(140,173),Q(220,162)}));}
   var civic=thouria?Q(-195,-95):Q(15,35);var g=new Group(thouria?"Western hillside Asklepieion | approximate setting":"Hill agora and sanctuary | representative reconstruction");var p=Base(civic,thouria?41:47,thouria?31:38);Plinth(g,p,thouria?41:47,thouria?31:38);Temple(g,At(p,4,0,3,0),thouria?8.5f:10,thouria?14:17,6.1f,4,8,0,p.y+.13f);Stoa(g,At(p,0,0,thouria?12:15,0),thouria?36:43,6,4.7f,9,0,false,false,p.y+.15f,true);g.Save(city);
   string roadPath=Mats+"Real_LivingWorld_WornEarth.mat";settlementRoad=AssetDatabase.LoadAssetAtPath<Material>(roadPath);if(!settlementRoad){settlementRoad=new Material(paving);var land=AssetDatabase.LoadAssetAtPath<Material>(Mats+"Real_Mainland_Terrain.mat");settlementRoad.SetTexture("_BaseMap",land.GetTexture("_Earth"));settlementRoad.SetTexture("_BumpMap",land.GetTexture("_EarthN"));settlementRoad.SetColor("_BaseColor",new Color(.74f,.64f,.49f));AssetDatabase.CreateAsset(settlementRoad,roadPath);}
   var road=new Group("Terrain-following lanes and approaches");foreach(var route in main)RoadOpen(road,route,thouria?3.5f:4f);void Anchor(string label,Vector3 q){var o=new GameObject(label);o.transform.SetParent(city,false);q.y=Ground(q);o.transform.localPosition=q;}if(thouria){Anchor("Approach to Messene",main[3][0]);Anchor("Approach to Pharai",main[0][0]);}else{Anchor("Approach to Thouria",main[0].Last());Anchor("Approach to port",main[0][0]);}var placed=new List<Vector3>();int district=0;foreach(var route in main){var block=new Group("Distinct ridge and courtyard quarter "+district++);for(int i=3;i<route.Length-4;i+=5){var along=(route[i+2]-route[i-2]).normalized;var side=Vector3.Cross(Vector3.up,along);float angle=Mathf.Atan2(along.x,along.z)*Mathf.Rad2Deg+90;for(int s=-1;s<=1;s+=2){var q=route[i]+side*s*R(10,16)+along*R(-2,2);if(Vector3.Distance(q,civic)<35||placed.Any(x=>Vector3.Distance(x,q)<11)||main.Any(path=>path.Any(x=>Vector3.Distance(x,q)<5)))continue;float w=R(8.5f,13.8f),l=R(9f,15f);float a=angle+(s>0?180:0)+R(-7,7);if(LotGrade(q,w,l,a)>3.6f)continue;HillsideHouse(block,q,w,l,a,!thouria,rng.Next(0,13));placed.Add(q);}}block.Save(city);}
   // Infill around short branch alleys creates actual neighbourhoods rather than rows of identical street frontage.
   int pockets=thouria?21:34;for(int z=0;z<pockets;z++){var route=main[rng.Next(main.Count)];int at=rng.Next(12,route.Length-12);var origin=route[at];var dir=(route[at+2]-route[at-2]).normalized;var side=Vector3.Cross(Vector3.up,dir)*(rng.NextDouble()<.5?-1:1);var cp=origin+side*R(32,57)+dir*R(-14,14);if(Vector3.Distance(cp,civic)<45||placed.Any(x=>Vector3.Distance(x,cp)<11)||LotGrade(cp,16,16,0)>5)continue;var alley=SmoothLane(new[]{origin,Vector3.Lerp(origin,cp,.53f)+dir*R(-5,5),cp});RoadOpen(road,alley,R(1.8f,2.7f));var block=new Group("Secondary courtyard cluster "+z);int count=rng.Next(5,10);for(int i=0;i<count;i++){float angle=i*360f/count+R(-28,28);var q=cp+Quaternion.Euler(0,angle,0)*Vector3.forward*R(10,25);if(Vector3.Distance(q,civic)<38||placed.Any(x=>Vector3.Distance(x,q)<11)||main.Any(path=>path.Any(x=>Vector3.Distance(x,q)<6))||alley.Any(x=>Vector3.Distance(x,q)<4.5f))continue;float w=R(7.5f,13.2f),l=R(9f,15f);if(LotGrade(q,w,l,angle)>3.4f)continue;HillsideHouse(block,q,w,l,angle,!thouria,rng.Next(0,13));placed.Add(q);}block.Save(city);}road.Save(city,false);
   // Distinct hilltop fortifications, not the rectangular Messene circuit. Short defensive stretches follow the ridge/contours.
   var walls=new Group(thouria?"Northern acropolis retaining wall":"Hilltop enceinte fragments");var roadsAsset=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaNativeRoads.json");var intercity=roadsAsset?JsonUtility.FromJson<RoadLines>(roadsAsset.text).routes.SelectMany(r=>r.points).Where(v=>Vector2.Distance(new(v.x,v.z),new(placementOrigin.x,placementOrigin.z))<650).Select(v=>v-placementOrigin).ToArray():Array.Empty<Vector3>();var outline=thouria?new[]{Q(-105,358),Q(-80,435),Q(0,487),Q(80,450),Q(115,370),Q(95,310)}:new[]{Q(-158,215),Q(-145,310),Q(-72,358),Q(8,390),Q(109,340),Q(155,248)};for(int i=1;i<outline.Length;i++){var a=outline[i-1];var b=outline[i];int n=Mathf.CeilToInt(Vector3.Distance(a,b)/6f);var d=(b-a).normalized;float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;for(int j=0;j<n;j++){var q=Vector3.Lerp(a,b,(j+.5f)/n);if(main.Any(path=>path.Any(x=>Vector3.Distance(x,q)<10))||intercity.Any(x=>Vector2.Distance(new(x.x,x.z),new(q.x,q.z))<6.8f))continue;float y=Ground(q);q.y=y+1.35f;walls.Box(stone,q,new(1.8f,3.3f,Vector3.Distance(a,b)/n+.1f),angle);}}walls.Save(city);
   return $"{name}: {houses} varied native courtyard and hill houses, sanctuary/agora, {main.Count} terrain-following lanes, natural ridge fortifications";
  }
  public static string BuildRegionalSettlements(){var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/GreeceLivingWorld.unity",OpenSceneMode.Single);string a=MakeRegionalSettlement(true),b=MakeRegionalSettlement(false);Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);var v=SceneView.lastActiveSceneView;v.cameraSettings.nearClip=.2f;v.cameraSettings.farClip=30000;v.LookAtDirect(placementOrigin+new Vector3(0,85,0),Quaternion.Euler(43,-28,0),340);v.Focus();v.Repaint();placementOrigin=Vector3.zero;return a+"; "+b;}
  static void DistinctDoric(Group g,Vector3 c,float w,float l,float h,int front,int flank,float a){Temple(g,c,w,l,h,front,flank,a);var p=Base(c,w+2,l+2,a);float y=.98f+h*.54f+.44f;activeTint=new Color(.79f,.38f,.25f,1);for(int sign=-1;sign<=1;sign+=2){for(int i=0;i<flank*2-1;i++){float z=Mathf.Lerp(-l*.46f,l*.46f,i/(float)(flank*2-2));g.Box(i%2==0?brick:marble,At(p,sign*(w*.5f+.18f),y,z,a),new(.25f,.53f,l/(flank*2)*.74f),a);}for(int i=0;i<front*2-1;i++){float x=Mathf.Lerp(-w*.46f,w*.46f,i/(float)(front*2-2));g.Box(i%2==0?brick:marble,At(p,x,y,sign*(l*.5f+.18f),a),new(w/(front*2)*.74f,.53f,.25f),a);}}activeTint=Color.white;for(int sign=-1;sign<=1;sign+=2){g.Box(marble,At(p,0,h*.54f+1.25f,sign*l*.5f,a),new(w+.45f,.34f,.45f),a);}}
  static void SpartanHouse(Group g,Vector3 c,float a,int variant){float w=R(8.5f,14f),l=R(10f,16f),h=R(2.4f,3.3f);var p=Base(c,w,l,a);Plinth(g,p,w,l,a);activeTint=Color.Lerp(new Color(.68f,.57f,.44f),new Color(.92f,.86f,.73f),R(0,1));var rear=At(p,0,.13f,l*.24f,a);float back=l*R(.38f,.46f);g.Box(stone,rear+Vector3.up*.39f,new(w,.72f,back),a);g.Box(plaster,rear+Vector3.up*(.72f+(h-.72f)*.5f),new(w,h-.72f,back),a);g.Roof(rear,w,back,h,R(.42f,.80f),a);float side=variant%2==0?1:-1;var wing=At(p,side*w*.33f,.12f,-l*.13f,a);if(variant%4!=3){g.Box(stone,wing+Vector3.up*.43f,new(w*.30f,.84f,l*.53f),a);g.Box(plaster,wing+Vector3.up*1.58f,new(w*.30f,1.52f,l*.53f),a);g.Roof(wing,w*.30f,l*.53f,2.4f,.55f,a,false);}for(int k=-1;k<=1;k+=2){g.Box(stone,At(p,k*w*.31f,.70f,-l*.5f+.16f,a),new(w*.34f,1.42f,.32f),a);if(k!=side)g.Box(stone,At(p,k*(w*.5f-.16f),.75f,-l*.12f,a),new(.32f,1.5f,l*.72f),a);}if(variant%3==0){var q=At(p,-side*w*.25f,.12f,-l*.24f,a);g.Box(wood,q+Vector3.up*.64f,new(1.7f,.13f,.64f),a);for(int k=-1;k<=1;k+=2)g.Box(wood,At(q,k*.62f,.35f,0,a),new(.12f,.70f,.55f),a);}activeTint=Color.white;houses++;}
  public static string BuildSpartaSettlement(){var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/GreeceLivingWorld.unity",OpenSceneMode.Single);var terrain=GameObject.Find("Greece | native authoring terrain");placementOrigin=LivingWorldAuthoringPass.GeoWorld(22.42366,37.082132);integrated=true;ActiveModels="Assets/Sigilla/Art/Models/SpartaLivingWorld";if(!AssetDatabase.IsValidFolder(ActiveModels))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","SpartaLivingWorld");worldGround=terrain.GetComponentsInChildren<MeshCollider>().Where(m=>{var b=m.bounds;return b.max.x>=placementOrigin.x-3700&&b.min.x<=placementOrigin.x+3700&&b.max.z>=placementOrigin.z-3000&&b.min.z<=placementOrigin.z+3000;}).ToArray();var old=GameObject.Find("Sparta | dispersed Laconian city and shrines");if(old)UnityEngine.Object.DestroyImmediate(old);city=new GameObject("Sparta | dispersed Laconian city and shrines").transform;city.position=placementOrigin;Physics.SyncTransforms();rng=new System.Random(570685);InitSettlementMaterials();settlementRoad=AssetDatabase.LoadAssetAtPath<Material>(Mats+"Real_LivingWorld_WornEarth.mat");activeTint=Color.white;houses=0;Vector3 Q(float x,float z)=>new Vector3(x,0,z);AssetDatabase.StartAssetEditing();try{
   var g=new Group("Athena Chalkioikos bronze sanctuary on the acropolis");var ap=Q(-23.15f,61.86f);Temple(g,ap,5.34f,15.46f,5.7f,4,8,-97.83f);var p=Base(ap,6,16,-97.83f);string bronzePath=Mats+"Sparta_Weathered_Bronze.mat";var bronze=AssetDatabase.LoadAssetAtPath<Material>(bronzePath);if(!bronze){bronze=new Material(Shader.Find("Sigilla/Realistic City Surface"));bronze.SetColor("_BaseColor",new Color(.28f,.22f,.11f));bronze.SetFloat("_Metallic",.72f);bronze.SetFloat("_Smoothness",.29f);AssetDatabase.CreateAsset(bronze,bronzePath);}for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<9;j++)g.Box(bronze,At(p,sign*1.59f,2.3f,-3.6f+j*.9f,-97.83f),new(.055f,2.1f,.76f),-97.83f);g.Save(city);
   // The agora's exact Classical location is debated: a representative open civic focus, not a purported surveyed plan.
   g=new Group("Open civic square and communal hall | approximate location");var agora=Base(Q(35,-125),57,50,5);Plinth(g,agora,57,50,5);Stoa(g,At(agora,0,0,20,5),52,7,5.6f,12,5,false,false,agora.y+.15f,true);var hall=At(agora,0,0,-18,5);g.Box(stone,hall+Vector3.up*.28f,new(32,.53f,8));g.Box(plaster,hall+Vector3.up*1.65f,new(32,3.3f,.6f));for(int j=0;j<9;j++){var q=At(hall,-14+j*3.5f,.50f,-3.1f,5);g.Column(q,2.8f,.23f,false,5);}g.Roof(hall,32,8,3.8f,.9f,5);g.Save(city);
   var training=new Group("Open Laconian exercise courtyard");var tr=Base(Q(-145,-240),76,48,8);Plinth(training,tr,76,48,8);training.Box(paving,tr+Vector3.up*.12f,new(71,.17f,43),Quaternion.Euler(0,8,0).eulerAngles.y);Stoa(training,At(tr,0,0,22,8),70,6,4.7f,15,8,false,false,tr.y+.1f,true);training.Save(city);
   var orth=LivingWorldAuthoringPass.GeoWorld(22.4350,37.0830)-placementOrigin;orth.y=0;g=new Group("Archaic Artemis Orthia sanctuary by Eurotas");Temple(g,orth,8.0f,15.5f,6.1f,4,8,90);var altar=Base(orth+new Vector3(17,0,0),12,4,0);Plinth(g,altar,12,4);g.Box(marble,altar+Vector3.up*.62f,new(10.5f,1.2f,3.1f),0);g.Save(city);
   var main=new List<Vector3[]>();main.Add(TerrainLane(new[]{Q(-620,-125),Q(-410,-110),Q(-215,-80),Q(20,-110),Q(250,-70),Q(450,-40),Q(750,0),orth}));main.Add(TerrainLane(new[]{Q(-30,430),Q(-70,260),Q(0,155),Q(20,-20),Q(65,-185),Q(40,-380),Q(110,-650),Q(90,-850)}));main.Add(TerrainLane(new[]{Q(-410,260),Q(-430,120),Q(-385,-20),Q(-350,-180),Q(-410,-330),Q(-355,-500),Q(-310,-650)}));main.Add(TerrainLane(new[]{Q(365,225),Q(335,95),Q(340,-95),Q(405,-255),Q(355,-423),Q(440,-585)}));main.Add(TerrainLane(new[]{Q(-560,-430),Q(-370,-405),Q(-210,-435),Q(0,-400),Q(230,-390),Q(460,-440),Q(630,-385)}));
   var paths=new Group("Spartan organic routes and civic approaches");foreach(var route in main)RoadOpen(paths,route,4.1f);var placed=new List<Vector3>();var centers=new[]{Q(-345,160),Q(290,160),Q(-370,-370),Q(260,-425),Q(600,-120)};int district=0;foreach(var center in centers){var group=new Group("Representative dispersed Laconian neighborhood "+district++);var stems=new List<Vector3[]>();for(int k=0;k<4;k++){var baseP=center+new Vector3(R(-140,140),0,R(-150,150));var dir=Quaternion.Euler(0,R(-45,45),0)*Vector3.forward;var route=TerrainLane(new[]{baseP-dir*80,baseP-dir*20+new Vector3(R(-12,12),0,R(-12,12)),baseP+dir*70});stems.Add(route);RoadOpen(paths,route,2.8f);for(int i=2;i<route.Length-2;i+=5){var along=(route[i+1]-route[i-1]).normalized;var side=Vector3.Cross(Vector3.up,along);float angle=Mathf.Atan2(along.x,along.z)*Mathf.Rad2Deg+90;for(int s=-1;s<=1;s+=2){var q=route[i]+side*s*R(10,15);if(placed.Any(z=>Vector3.Distance(z,q)<11)||main.Any(path=>path.Any(z=>Vector3.Distance(z,q)<7))||Vector3.Distance(q,Q(20,-125))<55||Vector3.Distance(q,Q(-145,-240))<52||Vector3.Distance(q,ap)<45||Vector3.Distance(q,orth)<45)continue;if(LotGrade(q,13,15,angle)>3.4f)continue;SpartanHouse(group,q,angle+(s>0?180:0)+R(-9,9),rng.Next(0,12));placed.Add(q);}}}for(int k=0;k<85;k++){var q=center+new Vector3(R(-155,155),0,R(-145,145));if(placed.Any(z=>Vector3.Distance(z,q)<13)||main.Any(path=>path.Any(z=>Vector3.Distance(z,q)<6))||stems.Any(path=>path.Any(z=>Vector3.Distance(z,q)<5))||Vector3.Distance(q,Q(20,-125))<55||Vector3.Distance(q,Q(-145,-240))<52||Vector3.Distance(q,ap)<45||Vector3.Distance(q,orth)<45)continue;float angle=R(0,360);if(LotGrade(q,13,15,angle)>3.0f)continue;SpartanHouse(group,q,angle,rng.Next(0,12));placed.Add(q);}group.Save(city);}
   paths.Save(city,false);
   // Menelaion is a separate hill sanctuary across the Eurotas, with a modest reconstructed raised shrine instead of copying the city temple.
   var me=LivingWorldAuthoringPass.GeoWorld(22.4534818,37.0657435)-placementOrigin;me.y=0;g=new Group("Menelaion hill shrine of Helen and Menelaos | representative form");var mp=Base(me,16,14,12);Plinth(g,mp,16,14,12);for(int j=0;j<5;j++)g.Box(stone,mp+Vector3.up*(.25f+j*.37f),new(14-j*1.5f,.39f,12-j*1.15f),12);Temple(g,At(mp,0,0,0,12),5,7.5f,4.5f,2,5,12,mp.y+2.0f);g.Save(city);
   }finally{AssetDatabase.StopAssetEditing();}Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);var rs=city.GetComponentsInChildren<MeshRenderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);var v=SceneView.lastActiveSceneView;v.LookAtDirect(placementOrigin+new Vector3(0,230,-100),Quaternion.Euler(43,-28,0),1000);v.Focus();v.Repaint();placementOrigin=Vector3.zero;return $"Sparta and Menelaion on shared native terrain: {houses} varied modest courtyard compounds in five reconstructed neighborhoods, open civic square, communal hall, exercise courtyard, Athena Chalkioikos, archaic Orthia and Menelaion shrines. No invented Roman theater or monumental city walls.";}
  static int GradeOlympiaGround(){string folder="Assets/Sigilla/Art/Models/OlympiaLocalTerraces";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","OlympiaLocalTerraces");foreach(var c in worldGround){var raw=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Sigilla/Art/Models/OlympiaTerrainRefined/"+c.gameObject.name+"_olympia.asset")??AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Sigilla/Art/Models/NativeAdditionalRegionalTerrain/"+c.gameObject.name+"_historic.asset");if(raw){c.GetComponent<MeshFilter>().sharedMesh=raw;c.sharedMesh=raw;}}Physics.SyncTransforms();var zlist=new[]{(new Vector3(265.59f,0,120.30f),16f,101f,22f,67.41f),(new Vector3(-22.68f,0,-35.84f),16f,35f,14f,-97.02f),(new Vector3(-62.14f,0,66.71f),12f,28f,13f,-93.51f),(new Vector3(-169.42f,0,31.65f),36f,36f,18f,-7.33f)};var targets=zlist.Select(z=>{var p=z.Item1;p.y=Ground(p);return(p,hw:z.Item2,hl:z.Item3,blend:z.Item4,angle:z.Item5);}).ToArray();float Grade(Vector3 world){var p=world-placementOrigin;float best=0,level=world.y;foreach(var z in targets){var d=Quaternion.Euler(0,-z.angle,0)*(p-z.p);float outside=new Vector2(Mathf.Max(0,Mathf.Abs(d.x)-z.hw),Mathf.Max(0,Mathf.Abs(d.z)-z.hl)).magnitude;float w=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(outside/z.blend));if(w>best){best=w;level=z.p.y+placementOrigin.y;}}return Mathf.Lerp(world.y,level,best);}
   int count=0;foreach(var c in worldGround){var src=c.sharedMesh;var v=src.vertices;var n=src.normals;bool dirty=false;for(int i=0;i<v.Length;i++){var p=c.transform.TransformPoint(v[i]);float y=Grade(p);if(Mathf.Abs(y-p.y)<.00001f)continue;dirty=true;var wn=c.transform.worldToLocalMatrix.transpose.MultiplyVector(n[i]).normalized;float nx=-wn.x/Mathf.Max(.08f,wn.y),nz=-wn.z/Mathf.Max(.08f,wn.y);const float d=1;float l=Grade(p+new Vector3(-d,-nx*d,0)),r=Grade(p+new Vector3(d,nx*d,0)),s=Grade(p+new Vector3(0,-nz*d,-d)),t=Grade(p+new Vector3(0,nz*d,d));n[i]=c.transform.localToWorldMatrix.transpose.MultiplyVector(new Vector3(l-r,2*d,s-t).normalized).normalized;p.y=y;v[i]=c.transform.InverseTransformPoint(p);}if(!dirty)continue;string path=folder+"/"+c.gameObject.name+"_terrace.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name=c.gameObject.name+" Olympia local terrace",indexFormat=IndexFormat.UInt32};AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=v;mesh.normals=n;mesh.colors=src.colors;mesh.triangles=src.triangles;mesh.RecalculateBounds();mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);c.GetComponent<MeshFilter>().sharedMesh=mesh;c.sharedMesh=null;c.sharedMesh=mesh;count++;}Physics.SyncTransforms();return count;}
  public static string BuildOlympiaSanctuary(){var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/GreeceLivingWorld.unity",OpenSceneMode.Single);var terrain=GameObject.Find("Greece | native authoring terrain");placementOrigin=LivingWorldAuthoringPass.GeoWorld(21.630566,37.63825);integrated=true;ActiveModels="Assets/Sigilla/Art/Models/OlympiaLivingWorld";if(!AssetDatabase.IsValidFolder(ActiveModels))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","OlympiaLivingWorld");worldGround=terrain.GetComponentsInChildren<MeshCollider>().Where(m=>{var b=m.bounds;return b.max.x>=placementOrigin.x-900&&b.min.x<=placementOrigin.x+900&&b.max.z>=placementOrigin.z-900&&b.min.z<=placementOrigin.z+900;}).ToArray();if(worldGround.Length==0)throw new InvalidOperationException("Olympian common terrain missing");var old=GameObject.Find("Olympia | Altis sanctuary and stadium");if(old)UnityEngine.Object.DestroyImmediate(old);city=new GameObject("Olympia | Altis sanctuary and stadium").transform;city.position=placementOrigin;Physics.SyncTransforms();rng=new System.Random(517316);InitSettlementMaterials();int terraces=GradeOlympiaGround();activeTint=Color.white;Vector3 Q(float x,float z)=>new Vector3(x,0,z);AssetDatabase.StartAssetEditing();try{
   var g=new Group("Olympian Zeus temple 64 by 28 metres");var typicalRoof=roof;roof=marble;DistinctDoric(g,Q(-22.68f,-35.84f),28,64,20,6,13,-97.02f);roof=typicalRoof;g.Save(city);
   g=new Group("Heraion archaic Doric temple");DistinctDoric(g,Q(-62.14f,66.71f),18.76f,50.01f,10.6f,6,16,-93.51f);g.Save(city);
   g=new Group("Metroon small sanctuary");DistinctDoric(g,Q(20.14f,62.47f),9.5f,17.6f,6.8f,6,11,-80.38f);g.Save(city);
   // DAI measured 66.35 x 66.75 m outer palaestra; 41 m inner open square. Buildings on perimeter, not a copied market town.
   g=new Group("Olympia palaestra and training rooms");var pa=Base(Q(-169.42f,31.65f),66.35f,66.75f,-7.33f);Plinth(g,pa,66.35f,66.75f,-7.33f);float aa=-7.33f;Stoa(g,At(pa,0,0,24,aa),48,6.5f,5.5f,12,aa,false,false,pa.y+.12f,true);Stoa(g,At(pa,0,0,-24,aa),48,6.5f,5.5f,12,aa+180,false,false,pa.y+.12f,true);Stoa(g,At(pa,-24,0,0,aa),48,6.5f,5.5f,12,aa-90,false,false,pa.y+.12f,true);Stoa(g,At(pa,24,0,0,aa),48,6.5f,5.5f,12,aa+90,false,false,pa.y+.12f,true);for(int k=0;k<8;k++){float x=-28+k*8;g.Box(plaster,At(pa,x,1.8f,31.4f,aa),new(7.5f,3.6f,5.2f),aa);g.Roof(At(pa,x,.14f,31.4f,aa),7.6f,5.4f,3.7f,.80f,aa);if(k%2==0){g.Box(plaster,At(pa,x,1.8f,-31.2f,aa),new(7.5f,3.6f,4.7f),aa);g.Roof(At(pa,x,.14f,-31.2f,aa),7.6f,4.9f,3.7f,.7f,aa);}}g.Save(city);
   g=new Group("Long training stoa of Olympia gymnasium");var gym=Q(-176,184);Stoa(g,gym,204,11.8f,6.4f,45,78.43f,false,true,float.NaN,true);g.Save(city);
   // The Olympic stadion was an earthen track and grassy embankments, not a Roman oval of stone seats.
   g=new Group("Classical stadium earthen track and judge platforms");float sa=67.41f;var stad=Q(265.59f,120.30f);var track=SmoothLane(new[]{At(stad,0,0,-96.135f,sa),At(stad,0,0,96.135f,sa)});settlementRoad=AssetDatabase.LoadAssetAtPath<Material>(Mats+"Real_LivingWorld_WornEarth.mat");RoadOpen(g,track,28f);var stoneMark=At(stad,0,0,-96.135f,sa);stoneMark.y=Ground(stoneMark)+.1f;g.Box(marble,stoneMark,new(28,.18f,.45f),sa);stoneMark=At(stad,0,0,96.135f,sa);stoneMark.y=Ground(stoneMark)+.1f;g.Box(marble,stoneMark,new(28,.18f,.45f),sa);for(int side=-1;side<=1;side+=2){var bench=Base(At(stad,side*20,0,side>0?-18:18,sa),6,17,sa);Plinth(g,bench,6,17,sa);for(int i=0;i<4;i++)g.Box(stone,At(bench,side*i*.75f,.30f+i*.30f,0,sa),new(.82f,.40f+i*.30f,16),sa);}g.Save(city);
   var banks=new Group("Olympian low earthen spectator embankments");string bankPath=Mats+"Real_Olympia_EarthenBanks.mat";var bankMat=AssetDatabase.LoadAssetAtPath<Material>(bankPath);if(!bankMat){bankMat=new Material(settlementRoad?settlementRoad:paving);var land=AssetDatabase.LoadAssetAtPath<Material>(Mats+"Real_Mainland_Terrain.mat");bankMat.SetTexture("_BaseMap",land.GetTexture("_Grass"));bankMat.SetTexture("_BumpMap",land.GetTexture("_GrassN"));bankMat.SetColor("_BaseColor",new Color(.75f,.81f,.58f));AssetDatabase.CreateAsset(bankMat,bankPath);}var bank=banks.M(bankMat);for(int side=-1;side<=1;side+=2)for(int z=-34;z<34;z++)for(int x=0;x<8;x++){Vector3 B(int xx,int zz){float cross=xx/8f;var q=At(stad,side*Mathf.Lerp(15,42,cross),0,zz*3.1f,sa);float along=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(85,106,Mathf.Abs(zz*3.1f)));q.y=Ground(q)+.025f+Mathf.Sin(cross*Mathf.PI)*along*2.15f;return q;}var a=B(x,z);var b=B(x+1,z);var c=B(x+1,z+1);var d=B(x,z+1);if(Vector3.Cross(b-a,c-a).y>0)bank.Quad(a,b,c,d);else bank.Quad(d,c,b,a);}banks.Save(city,false);foreach(var f in city.Find("Olympian low earthen spectator embankments").GetComponentsInChildren<MeshFilter>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
   // A rural sacred precinct, no fabricated mass residential city. Approximate treasury row beneath Kronion, informed by UNESCO plan.
   g=new Group("Altis votive treasuries and sacred courtyards");for(int k=0;k<10;k++){var pos=Q(-75+k*13,91+R(-2.2f,3.8f));float w=R(5.2f,8.0f),l=R(8.7f,12.0f);Temple(g,pos,w,l,R(4.5f,5.6f),2,5,-95); }var altar=Base(Q(6,23),12,10,0);Plinth(g,altar,12,10,0);for(int i=0;i<4;i++)g.Box(stone,altar+Vector3.up*(i*.36f+.18f),new(10-i*1.3f,.36f,8-i*.8f),0);for(int k=0;k<8;k++){var q=Q(-48+k*12,-76);q.y=Ground(q);g.Box(stone,q+Vector3.up*.63f,new(2.1f,1.26f,2),0);}g.Save(city);
   var walks=new Group("Altis footpaths connecting the historical monuments");RoadOpen(walks,SmoothLane(new[]{Q(-145,-65),Q(-105,-32),Q(-70,-12),Q(-18,10),Q(40,25),Q(95,55),Q(151,95)}),3.7f);RoadOpen(walks,SmoothLane(new[]{Q(-155,84),Q(-118,45),Q(-85,26),Q(-12,10),Q(60,40),Q(146,95)}),3.0f);walks.Save(city,false);
   }finally{AssetDatabase.StopAssetEditing();}Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);var v=SceneView.lastActiveSceneView;v.cameraSettings.nearClip=.2f;v.cameraSettings.farClip=30000;v.LookAtDirect(placementOrigin+new Vector3(45,180,35),Quaternion.Euler(43,-28,0),360);v.Focus();v.Repaint();placementOrigin=Vector3.zero;return $"Olympia sacred sanctuary directly placed on native common terrain: monumental Zeus temple, Heraion, Metroon, palaestra, gymnasium, measured stadion, treasuries and site paths; {terraces} common surface tiles locally graded, archaeological anchors/source-derived dimensions, no Roman replacements or living actors.";
  }
  static int GradeLivingCivic(){
   // Grade only the six archaeological building sites on the existing connected landscape.
   // This creates local terraces with continuous transitions, not a city-sized mesh or height-field insert.
   string folder="Assets/Sigilla/Art/Models/MesseneCivicTerrain";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","MesseneCivicTerrain");
   foreach(var c in worldGround){var raw=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Sigilla/Art/Models/UnifiedGreece/"+c.gameObject.name+".asset");if(raw){c.GetComponent<MeshFilter>().sharedMesh=raw;c.sharedMesh=raw;}}Physics.SyncTransforms();
   var zones=new[]{("messene-theatre",20f,20f,24f),("messene-agora",110f,100f,63f),("52154983",53f,54f,37f),("278785543",43f,106f,47f),("287975074",11f,14f,12f),("messene-iseion",18f,23f,15f),("messene-arsinoe",24f,7f,15f)};
   var targets=zones.Select(z=>{var p=Marker(z.Item1);p.y=Ground(p);return (center:p,hw:z.Item2,hl:z.Item3,blend:z.Item4);}).ToArray();
   float Terrace(Vector3 p){float best=0,level=p.y;foreach(var z in targets){var d=Quaternion.Euler(0,-Angle,0)*(p-z.center);float outside=new Vector2(Mathf.Max(0,Mathf.Abs(d.x)-z.hw),Mathf.Max(0,Mathf.Abs(d.z)-z.hl)).magnitude;float w=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(outside/z.blend));if(w>best){best=w;level=z.center.y;}}return Mathf.Lerp(p.y,level,best);}
   int changed=0;foreach(var c in worldGround){var filter=c.GetComponent<MeshFilter>();var raw=c.sharedMesh;var v=raw.vertices;var n=raw.normals;bool dirty=false;for(int i=0;i<v.Length;i++){var p=c.transform.TransformPoint(v[i]);float y=Terrace(p);if(Mathf.Abs(y-p.y)<.00001f)continue;dirty=true;var wn=c.transform.worldToLocalMatrix.transpose.MultiplyVector(n[i]).normalized;float nx=-wn.x/Mathf.Max(.08f,wn.y),nz=-wn.z/Mathf.Max(.08f,wn.y);const float d=1f;float l=Terrace(p+new Vector3(-d,-nx*d,0)),r=Terrace(p+new Vector3(d,nx*d,0)),s=Terrace(p+new Vector3(0,-nz*d,-d)),t=Terrace(p+new Vector3(0,nz*d,d));var worldNormal=new Vector3(l-r,2*d,s-t).normalized;n[i]=c.transform.localToWorldMatrix.transpose.MultiplyVector(worldNormal).normalized;p.y=y;v[i]=c.transform.InverseTransformPoint(p);}
    if(!dirty)continue;string path=folder+"/"+c.gameObject.name+"_civic.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name=c.gameObject.name+" civic terrain",indexFormat=IndexFormat.UInt32};AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=v;mesh.normals=n;mesh.colors=raw.colors;mesh.triangles=raw.triangles;mesh.RecalculateBounds();mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);filter.sharedMesh=mesh;c.sharedMesh=null;c.sharedMesh=mesh;changed++;}Physics.SyncTransforms();return changed;
  }
  public static string BuildOnUnifiedWorld(){
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/GreeceLivingWorld.unity",OpenSceneMode.Single);var root=GameObject.Find("Greece | native authoring terrain");if(!root)throw new InvalidOperationException("Native common terrain missing");
   integrated=true;placementOrigin=Vector3.zero;ActiveModels="Assets/Sigilla/Art/Models/MesseneLivingWorld";if(!AssetDatabase.IsValidFolder(ActiveModels))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","MesseneLivingWorld");
   worldGround=root.GetComponentsInChildren<MeshCollider>().Where(m=>{var b=m.bounds;return b.max.x>=-1800&&b.min.x<=1800&&b.max.z>=-1800&&b.min.z<=1800;}).ToArray();if(worldGround.Length==0)throw new InvalidOperationException("No actual terrain at Messene");Physics.SyncTransforms();
   var study=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/MesseneTerrain.unity",OpenSceneMode.Additive);site=study.GetRootGameObjects().Select(x=>x.GetComponent<HistoricalSiteReference>()).FirstOrDefault(x=>x);if(!site)throw new InvalidOperationException("Missing documented reference positions");worldMarkers=site.landmarks.ToDictionary(x=>x.id,x=>site.transform.InverseTransformPoint(x.marker.position));EditorSceneManager.CloseScene(study,true);EditorSceneManager.SetActiveScene(scene);site=null;
   layout=JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseneUrbanLayout.json").text);rng=new System.Random(73041);protectedZones.Clear();roadPoints.Clear();houses=blocks=towers=wallSegments=streetSegments=0;
   stone=Mat("Real_Weathered_Stone_city");plaster=Mat("Real_Plaster_city");roof=Mat("Real_Weathered_Terracotta");wood=Mat("Real_Old_Cedar");marble=Mat("Real_Temple_Marble");paving=Mat("Real_Limestone_Walkway");brick=Mat("Real_Plaster_market");water=Mat("Real_M_Inland_Freshwater");
   var old=GameObject.Find("Messene | directly grounded historic city");if(old)UnityEngine.Object.DestroyImmediate(old);city=new GameObject("Messene | directly grounded historic city").transform;
   int terraceTiles=GradeLivingCivic();AssetDatabase.StartAssetEditing();try{BuildCivic();BuildDistricts();BuildWalls();}finally{AssetDatabase.StopAssetEditing();}Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);LivingWorldAuthoringPass.ShowMessene();return $"Messene on the common physical terrain: {blocks} blocks, {houses} native-scale houses, {wallSegments} wall sections and {towers} towers, civic monuments. No separate city ground; sampled {worldGround.Length} real terrain colliders; {terraceTiles} shared surface tile variants graded only at civic sites. Further visual QA required.";
  }
  public static string Build(){integrated=false;ActiveModels=Models;
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/MesseneTerrain.unity");site=UnityEngine.Object.FindFirstObjectByType<HistoricalSiteReference>();layout=JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseneUrbanLayout.json").text);rng=new System.Random(73041);protectedZones.Clear();roadPoints.Clear();houses=blocks=towers=wallSegments=streetSegments=0;
   stone=Mat("Real_Weathered_Stone_city");plaster=Mat("Real_Plaster_city");roof=Mat("Real_Weathered_Terracotta");wood=Mat("Real_Old_Cedar");marble=Mat("Real_Temple_Marble");paving=Mat("Real_Limestone_Walkway");brick=Mat("Real_Plaster_market");water=Mat("Real_M_Inland_Freshwater");
   if(new[]{stone,plaster,roof,wood,marble,paving,brick,water}.Any(m=>!m))throw new InvalidOperationException("Missing materials");
   if(!AssetDatabase.IsValidFolder(Models))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","MesseneCity");var old=GameObject.Find("Messene historic urban fabric");if(old)UnityEngine.Object.DestroyImmediate(old);city=new GameObject("Messene historic urban fabric").transform;city.SetParent(site.transform,false);
   GradeCivicTerraces();AssetDatabase.StartAssetEditing();try{BuildCivic();BuildDistricts();BuildWalls();}finally{AssetDatabase.StopAssetEditing();}
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);var sv=SceneView.lastActiveSceneView;sv.orthographic=true;sv.LookAtDirect(Marker("570479")+new Vector3(0,35,0),Quaternion.Euler(45,-25,0),700f);sv.Focus();sv.Repaint();
   return $"Public monuments and market, {blocks} residential blocks / {houses} individually varied courtyard houses, {wallSegments} wall sections and {towers} towers, {streetSegments} painted street-map samples. Native-scale city authoring only; integration and visual/walking QA pending.";
  }
 }
}


