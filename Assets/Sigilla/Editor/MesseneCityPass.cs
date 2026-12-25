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
  static HistoricalSiteReference site;static Transform city;static System.Random rng;static Material stone,plaster,roof,wood,marble,paving,brick,water;
  [Serializable]sealed class P{public float x,z;public Vector3 V=>new(x,0,z);}
  [Serializable]sealed class Gate{public string label;public P point;}
  [Serializable]sealed class Layout{public P[] wall,urban;public Gate[] gates;}
  static Layout layout;static Vector3 E=Quaternion.Euler(0,Angle,0)*Vector3.right,N=Quaternion.Euler(0,Angle,0)*Vector3.forward;
  static Color activeTint=Color.white;static List<Vector4> protectedZones=new();static int houses,blocks,towers,wallSegments,streetSegments;static List<Vector3> roadPoints=new();
  static float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
  static Vector3 XZ(Vector3 p)=>new(p.x,0,p.z);
  static Vector3 At(Vector3 center,float x,float y,float z,float a=Angle)=>center+Quaternion.Euler(0,a,0)*new Vector3(x,y,z);
  static float Ground(Vector3 p){
   if(site.TryGround(p,out var h))return h.point.y;
   throw new InvalidOperationException("City point outside native terrain: "+p);
  }
  static bool Within(Vector3 p,P[] poly){bool inside=false;for(int i=0,j=poly.Length-1;i<poly.Length;j=i++){var a=poly[i];var b=poly[j];if((a.z>p.z)!=(b.z>p.z)&&p.x<(b.x-a.x)*(p.z-a.z)/(b.z-a.z)+a.x)inside=!inside;}return inside;}
  static bool Public(Vector3 p,float margin=0){foreach(var q in protectedZones){var d=Quaternion.Euler(0,-Angle,0)*(p-new Vector3(q.x,0,q.y));if(Mathf.Abs(d.x)<q.z+margin&&Mathf.Abs(d.z)<q.w+margin)return true;}return false;}
  static Vector3 Marker(string id)=>site.landmarks.Single(x=>x.id==id).marker.position;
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
     var b=kv.Value;if(b.ix.Count==0)continue;string nm=Name.Replace(" ","_").Replace("/","_").Replace("|","_")+"_"+i++;var mesh=new Mesh{name=nm,indexFormat=IndexFormat.UInt32};mesh.SetVertices(b.v);mesh.SetUVs(0,b.uv);mesh.SetColors(b.colors);mesh.SetTriangles(b.ix,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();string path=Models+"/"+nm+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(previous){EditorUtility.CopySerialized(mesh,previous);UnityEngine.Object.DestroyImmediate(mesh);mesh=previous;}else AssetDatabase.CreateAsset(mesh,path);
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
  static void Stoa(Group g,Vector3 p,float l,float depth,float h,int count,float a=Angle,bool corinth=false,bool doubleRow=false,float foundation=float.NaN){
   p=Base(p,l,depth,a);if(!float.IsNaN(foundation))p.y=foundation;Plinth(g,p,l,depth,a);g.Box(stone,p+Vector3.up*.12f,new(l,.25f,depth),a);
   for(int i=0;i<count;i++){float x=Mathf.Lerp(-l*.48f,l*.48f,i/(float)(count-1));g.Column(At(p,x,.27f,-depth*.38f,a),h*.70f,.36f,corinth,a);if(doubleRow&&i%2==0)g.Column(At(p,x,.27f,0,a),h*.66f,.32f,corinth,a);}
   g.Box(plaster,At(p,0,h*.36f,depth*.47f,a),new(l,h*.73f,.48f),a);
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
   Stoa(g,At(p,0,0,88),196,14,7.3f,45,Angle,false,true,p.y+.25f);Stoa(g,At(p,0,0,-88),185,9,6.1f,44,Angle+180,false,false,p.y+.25f);
   Stoa(g,At(p,-96,0,0),167,11,6.5f,40,Angle+90,false,false,p.y+.25f);Stoa(g,At(p,96,0,0),167,11,6.5f,40,Angle-90,false,false,p.y+.25f);
   var th=Marker("messene-queen-temple");Temple(g,th,12,23,9,6,11,Angle+90,p.y+.25f);
   var fountain=Marker("messene-arsinoe");fountain=Base(fountain,41,9);Plinth(g,fountain,42,10);g.Box(stone,fountain+Vector3.up*.45f,new(41,.8f,9));g.Box(water,fountain+Vector3.up*.90f,new(38,.05f,5.7f));g.Box(marble,At(fountain,0,2.4f,4.0f),new(41,4.2f,.8f));for(int i=0;i<12;i++)g.Column(At(fountain,-19+i*3.4f,.9f,2.7f),3.5f,.28f);g.Box(stone,At(fountain,0,4.5f,3.8f),new(41,.5f,4.2f));
   // Market tables, stone plinths and varied wooden awnings, not a row of identical buildings.
   for(int i=0;i<26;i++){float x=-78+i*6.1f,z=i%2==0?69:-69;var s=At(p,x,0,z);s.y=p.y+.28f;g.Box(wood,s+Vector3.up*.92f,new(R(2.2f,3.6f),.16f,1.35f));for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2)g.Box(wood,At(s,dx*.85f,.45f,dz*.49f),new(.16f,.9f,.16f));if(i%3==0){for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2)g.Box(wood,At(s,dx*1.5f,1.35f,dz*.8f),new(.14f,2.7f,.14f));g.Roof(s,3.5f,2.1f,2.75f,.45f);}}
   g.Save(city);
   var ascl=Marker("52154983");Protect(ascl,64,78);g=new Group("Asklepieion sanctuary");
   p=Base(ascl,95,90);Plinth(g,p,95,90);Stoa(g,At(p,0,0,39.4f),71.91f,10,6.3f,23,Angle,true,true,p.y+.25f);Stoa(g,At(p,0,0,-39.4f),71.91f,10,6.3f,23,Angle+180,true,true,p.y+.25f);
   Stoa(g,At(p,-41.8f,0,0),66.67f,10,6.3f,21,Angle+90,true,true,p.y+.25f);Stoa(g,At(p,41.8f,0,0),66.67f,10,6.3f,21,Angle-90,true,true,p.y+.25f);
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
   foreach(var gate in layout.gates){var p=Base(gate.point.V,21,20,0);var gg=new Group(gate.label);Plinth(gg,p,24,17,0);for(int s=-1;s<=1;s+=2){var q=p+new Vector3(s*10,0,0);gg.Box(stone,q+Vector3.up*4,new(8,8,9),0);gg.Box(stone,q+Vector3.up*8.15f,new(9,.3f,10),0);for(int k=0;k<4;k++){gg.Box(stone,q+new Vector3(-3.6f+k*2.4f,8.7f,-4.4f),new(1.1f,1.1f,1.2f),0);gg.Box(stone,q+new Vector3(-3.6f+k*2.4f,8.7f,4.4f),new(1.1f,1.1f,1.2f),0);}}
    if(gate.label.Contains("Arcadian")){gg.Annulus(stone,p,9,10.5f,0,4.5f,0,Mathf.PI*.85f,28);gg.Annulus(stone,p,9,10.5f,0,4.5f,Mathf.PI*1.15f,Mathf.PI*2,28);}else gg.Box(stone,p+Vector3.up*5.6f,new(13,1.1f,3.3f),0);
    gg.Save(city);
   }
  }
  public static string RepairCivic(){
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Authoring/MesseneTerrain.unity");site=UnityEngine.Object.FindFirstObjectByType<HistoricalSiteReference>();city=GameObject.Find("Messene historic urban fabric").transform;rng=new System.Random(73041);protectedZones.Clear();activeTint=Color.white;
   stone=Mat("Real_Weathered_Stone_city");plaster=Mat("Real_Plaster_city");roof=Mat("Real_Weathered_Terracotta");wood=Mat("Real_Old_Cedar");marble=Mat("Real_Temple_Marble");paving=Mat("Real_Limestone_Walkway");brick=Mat("Real_Plaster_market");water=Mat("Real_M_Inland_Freshwater");
   foreach(string n in new[]{"Theatre of Messene","Agora and four market stoas","Asklepieion sanctuary","Stadium gymnasium and palaistra","Artemis Limnatis hillside sanctuary","Isis sanctuary reconstructed court"}){var t=city.Find(n);if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);}
   AssetDatabase.StartAssetEditing();try{BuildCivic();}finally{AssetDatabase.StopAssetEditing();}AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Public structures rebuilt on unified compound floor elevations.";
  }
  public static string Build(){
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
