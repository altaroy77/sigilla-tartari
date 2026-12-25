using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools {
 public static class HavenArtPass {
 const string Dir="Assets/Sigilla/Art/";
 static Material Mat(string n,Color c,float rough=.1f) {
  string p=Dir+"Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
  if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
  m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",rough);EditorUtility.SetDirty(m);return m;
 }
 static GameObject Group(string name,Transform p,Vector3 pos=default){var g=new GameObject(name);g.transform.SetParent(p,false);g.transform.localPosition=pos;return g;}
 static GameObject Shape(string name,PrimitiveType kind,Transform p,Vector3 pos,Vector3 scale,Material m,Quaternion q=default){
  var g=GameObject.CreatePrimitive(kind);g.name=name;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;if(q!=default)g.transform.localRotation=q;g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());return g;
 }
 static GameObject Box(string n,Transform p,Vector3 pos,Vector3 s,Material m,Quaternion q=default)=>Shape(n,PrimitiveType.Cube,p,pos,s,m,q);
 static GameObject Ball(string n,Transform p,Vector3 pos,Vector3 s,Material m)=>Shape(n,PrimitiveType.Sphere,p,pos,s,m);
 static GameObject Limb(string n,Transform p,Vector3 a,Vector3 b,float width,Material m){var d=b-a;return Shape(n,PrimitiveType.Capsule,p,(a+b)*.5f,new Vector3(width,d.magnitude*.5f+width*.15f,width),m,Quaternion.FromToRotation(Vector3.up,d));}
 static Mesh MakeMesh(string name,List<Vector3> v,List<int>[] tri) {
  var mesh=new Mesh{name=name};mesh.SetVertices(v);var uv=new List<Vector2>();foreach(var x in v)uv.Add(new Vector2(x.x*.17f,x.z*.17f));mesh.SetUVs(0,uv);mesh.subMeshCount=tri.Length;
  for(int i=0;i<tri.Length;i++)mesh.SetTriangles(tri[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
  var path=Dir+"Models/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;
 }
 static GameObject MeshObj(string n,Transform p,Mesh mesh,params Material[] mat){var g=Group(n,p);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterials=mat;return g;}
 static float Shore(float a)=>1+.105f*Mathf.Sin(3*a+.7f)+.115f*Mathf.Cos(2*a-.9f)+.045f*Mathf.Sin(7*a+1.6f)+.03f*Mathf.Cos(13*a);
 static float Height(float r,float a){
  if(r<.50f)return .72f;
  float hill=.35f+2.7f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(a+.35f)),6)+2.25f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(a*2+.4f)),5);
  if(Mathf.Sin(a)<-.45f && Mathf.Abs(Mathf.Cos(a))<.55f)hill*=.14f;
  hill*=.82f+.18f*Mathf.Sin(a*5+.9f); var q=Point(r,a,0);float clearance=Mathf.Max(Mathf.Abs(q.x)-3.20f,Mathf.Abs(q.z-1f)-4.65f);if(r<.78f)hill*=Mathf.SmoothStep(0,1,Mathf.Clamp01(clearance/1.35f));
  if(r<.76f){float t=Mathf.SmoothStep(0,1,(r-.50f)/.26f);return .72f+hill*t;}
  return Mathf.Lerp(.72f+hill,-1.10f,Mathf.Pow((r-.76f)/.24f,.83f));
 }
 static Vector3 Point(float r,float a,float y){float k=Shore(a);return new Vector3(Mathf.Cos(a)*11.8f*k*r+.8f*r*r,y,Mathf.Sin(a)*9.4f*k*r+.3f*r*r);}
 static Mesh Island(){
  var v=new List<Vector3>();var t=new List<int>[] {new(),new(),new(),new(),new()};
  float[] rings={.001f,.30f,.50f,.60f,.68f,.76f,.83f,.89f,.94f,.98f,1f,1.055f};
  const int N=96;
  for(int j=0;j<rings.Length;j++)for(int i=0;i<N;i++){float a=i*2*Mathf.PI/N;float r=rings[j];float y=j==rings.Length-1?-1.35f:Height(r,a);if(j>=3 && j<rings.Length-1)y+=.13f*Mathf.Sin(i*2.7f+j)*Mathf.Clamp01((r-.50f)/.18f);v.Add(Point(r,a,y));}
  for(int j=0;j<rings.Length-1;j++)for(int i=0;i<N;i++){
   int a=j*N+i,b=j*N+(i+1)%N,c=(j+1)*N+i,d=(j+1)*N+(i+1)%N;
   float angle=i*2*Mathf.PI/N; int m=j<2?0:j<5?(Mathf.Sin(angle*6+j*.9f)>.1f?1:2):j<9?(Mathf.Sin(angle*10+j*.6f)>.45f?3:2):4;
   t[m].AddRange(new[]{a,b,c,b,d,c});
  }
  return MakeMesh("Haven_Coast",v,t);
 }
 static Mesh RockMesh(){
  var v=new List<Vector3>();var t=new List<int>{0,2,1,0,3,2,0,4,3,0,5,4,0,1,5,6,1,2,6,2,3,6,3,4,6,4,5,6,5,1};
  v.Add(new(.15f,.6f,-.08f));v.Add(new(.55f,.08f,.02f));v.Add(new(.2f,.17f,.49f));v.Add(new(-.39f,.04f,.36f));v.Add(new(-.51f,-.12f,-.11f));v.Add(new(.03f,.06f,-.50f));v.Add(new(-.06f,-.48f,.07f));
  var flatV=new List<Vector3>();var flatT=new List<int>();foreach(var o in t){flatT.Add(flatV.Count);flatV.Add(v[o]);}
  return MakeMesh("Haven_Fractured_Rock",flatV,new List<int>[] {flatT});
 }
 static void Grain(Material m,string name,float amount){
   string path=Dir+"Materials/"+name+".asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
   if(!tex){tex=new Texture2D(128,128,TextureFormat.RGBA32,true);tex.name=name;tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;
    var pix=new Color[128*128];var rng=new System.Random(58);for(int y=0;y<128;y++)for(int x=0;x<128;x++){float n=Mathf.PerlinNoise(x*.11f,y*.11f)*.55f+Mathf.PerlinNoise(x*.31f+12,y*.28f)*.3f+(float)rng.NextDouble()*.15f;float f=1-amount*n;pix[y*128+x]=new(f,f,f,1);}
    tex.SetPixels(pix);tex.Apply();AssetDatabase.CreateAsset(tex,path);}
   m.SetTexture("_BaseMap",tex);EditorUtility.SetDirty(m);
 }
 static void WaterTexture(Material m){
  string path=Dir+"Materials/T_Aegean_water.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  bool fresh=!tex;if(fresh){tex=new Texture2D(256,256,TextureFormat.RGBA32,true);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;} {
   var pix=new Color[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++){float u=x/256f*2*Mathf.PI,v=y/256f*2*Mathf.PI;float n=Mathf.Sin(v*14+Mathf.Sin(u*3)*3.8f+Mathf.Sin(u*7+v*2)*2.7f);float b=.88f+.035f*Mathf.Sin(u*2+v*1)+.022f*Mathf.Sin(u*7+v*5)+.018f*n;float highlight=Mathf.Pow(Mathf.Max(0,n),18)*.035f;pix[y*256+x]=new(b+highlight,b+highlight,b+highlight,1);}
   tex.SetPixels(pix);tex.Apply();if(fresh)AssetDatabase.CreateAsset(tex,path);else EditorUtility.SetDirty(tex);}
   m.SetTexture("_BaseMap",tex);m.SetTextureScale("_BaseMap",new(4,4));EditorUtility.SetDirty(m);
 }
 static Mesh Pediment(){
  var v=new List<Vector3>{new(-3.98f,0,-.24f),new(3.98f,0,-.24f),new(0,1.39f,-.24f),new(-3.98f,0,.24f),new(3.98f,0,.24f),new(0,1.39f,.24f)};
  return MakeMesh("Haven_Pediment",v,new List<int>[] {new(){0,2,1,3,4,5,0,3,5,0,5,2,1,2,5,1,5,4,0,1,4,0,4,3}});
 }
 static Mesh FlutedShaft(){
  const int count=80;var v=new List<Vector3>();var t=new List<int>();float[] yy={0,.12f,1.8f,3.6f,5.25f,5.4f};float[] rr={.58f,.57f,.55f,.49f,.43f,.43f};
  for(int j=0;j<yy.Length;j++)for(int i=0;i<=count;i++){float a=i*2*Mathf.PI/count;float groove=i%4==2?.048f:i%4==1||i%4==3?.020f:0;float r=rr[j]-groove;v.Add(new(Mathf.Cos(a)*r,yy[j],Mathf.Sin(a)*r));}
  for(int j=0;j<yy.Length-1;j++)for(int i=0;i<count;i++){int a=j*(count+1)+i,b=a+1,c=a+count+1,d=c+1;t.AddRange(new[]{a,c,b,b,c,d});}
  // Capital covers upper edge, stylobate covers lower edge.
  var mesh=MakeMesh("Doric_fluted_shaft",v,new List<int>[] {t});var uv=new List<Vector2>();for(int j=0;j<yy.Length;j++)for(int i=0;i<=count;i++)uv.Add(new(i/(float)count,yy[j]/5.4f));mesh.SetUVs(0,uv);EditorUtility.SetDirty(mesh);return mesh;
 }
 static void LargeColumn(Transform parent,Vector3 pos,Mesh shaft,Material stone,Material plaster){
  var c=Group("Fluted Doric column",parent,pos).transform;
  MeshObj("Tapered fluted limestone shaft",c,shaft,stone);
  var cc=c.gameObject.AddComponent<CapsuleCollider>();cc.center=new(0,2.7f,0);cc.radius=.56f;cc.height=5.4f;
  Shape("Echinus",PrimitiveType.Cylinder,c,new(0,5.47f,0),new(1.38f,.16f,1.38f),plaster);
  Box("Abacus",c,new(0,5.68f,0),new(1.50f,.20f,1.50f),plaster);
  for(int k=0;k<2;k++)Shape("Neck ring",PrimitiveType.Cylinder,c,new(0,5.19f+k*.075f,0),new(.94f,.035f,.94f),plaster);
 }
 static void LargeTemple(Transform t,Material stone,Material plaster,Material clay,Material tile,Material red,Material blue,Material bronze,Material wood){
  // Stylobate 14.5 x 27.1m. Doric peripteral plan with 6 x 12 columns.
  for(int i=0;i<3;i++){var step=Box("Three-step stylobate",t,new(0,.125f+i*.25f,0),new(14.5f-i*.47f,.25f,27.1f-i*.47f),i==0?stone:plaster);step.AddComponent<BoxCollider>();}
  var shaft=FlutedShaft();float xx=5.87f,zz=12.07f;
  for(int i=0;i<6;i++)for(int side=-1;side<=1;side+=2)LargeColumn(t,new(-xx+i*(2*xx/5),.75f,side*zz),shaft,stone,plaster);
  for(int i=1;i<11;i++)for(int side=-1;side<=1;side+=2)LargeColumn(t,new(side*xx,.75f,-zz+i*(2*zz/11)),shaft,stone,plaster);
  // Enclosed cella with full three-dimensional walls and open central doorway.
  var walls=Group("Cella and nave",t).transform;
  foreach(int side in new[]{-1,1}){var sideWall=Box("Limestone cella long wall",walls,new(side*3.85f,3.48f,1.15f),new(.55f,5.46f,17.1f),plaster);sideWall.AddComponent<BoxCollider>();}
  var back=Box("Rear cella wall",walls,new(0,3.48f,9.52f),new(7.7f,5.46f,.55f),plaster);back.AddComponent<BoxCollider>();
  for(int s=-1;s<=1;s+=2){var arch=Box("Front cella pier",walls,new(s*2.7f,3.48f,-7.2f),new(2.7f,5.46f,.55f),plaster);arch.AddComponent<BoxCollider>();}
  Box("Lintel above cella doorway",walls,new(0,5.72f,-7.2f),new(2.9f,1.04f,.6f),stone);
  // Main altar on axis in the cella.
  Box("Sacred altar base",walls,new(0,.93f,6.6f),new(2.7f,.36f,1.9f),stone).AddComponent<BoxCollider>();
  Box("Sacred altar body",walls,new(0,1.56f,6.6f),new(2.15f,.90f,1.45f),plaster).AddComponent<BoxCollider>();
  Box("Sacred altar cap",walls,new(0,2.07f,6.6f),new(2.7f,.18f,1.95f),stone);
  Shape("Bronze offering vessel",PrimitiveType.Cylinder,walls,new(0,2.28f,6.6f),new(.88f,.16f,.88f),bronze);
  var e=Group("Painted entablature",t).transform;
  for(int side=-1;side<=1;side+=2){
    Box("Long architrave",e,new(side*xx,6.73f,0),new(1.55f,.54f,25.9f),plaster);
    Box("Long painted frieze",e,new(side*xx,7.18f,0),new(1.51f,.41f,25.9f),red);
    Box("Long cornice",e,new(side*xx,7.49f,0),new(1.94f,.22f,26.5f),plaster);
    for(int i=0;i<32;i++)Box("Doric triglyph",e,new(side*6.66f,7.18f,-12.3f+i*.79f),new(.1f,.35f,.31f),blue);
    Box("End architrave",e,new(0,6.73f,side*zz),new(13.45f,.54f,1.55f),plaster);
    Box("End painted frieze",e,new(0,7.18f,side*zz),new(13.45f,.41f,1.51f),red);
    Box("End cornice",e,new(0,7.49f,side*zz),new(13.9f,.22f,1.94f),plaster);
    for(int i=0;i<17;i++)Box("Doric triglyph",e,new(-6.3f+i*.79f,7.18f,side*12.86f),new(.31f,.35f,.10f),blue);
  }
  var roof=Group("Roof and pediments",t).transform;
  for(int sign=-1;sign<=1;sign+=2){
   var ped=MeshObj("Triangular limestone pediment",roof,Pediment(),plaster);ped.transform.localPosition=new(0,7.60f,sign*12.62f);ped.transform.localScale=new(1.68f,1.48f,1.4f);
   Box("Painted pediment base",roof,new(0,7.76f,sign*13.0f),new(12.75f,.15f,.12f),blue);
   for(int side=-1;side<=1;side+=2)Box("Raking stone cornice",roof,new(side*3.5f,8.69f,sign*13.13f),new(7.45f,.25f,.40f),plaster,Quaternion.Euler(0,0,-side*17f));
  }
  for(int side=-1;side<=1;side+=2){
    var rot=Quaternion.Euler(0,0,-side*17f);
    Box("Terracotta roof",roof,new(side*3.58f,8.77f,0),new(7.70f,.20f,26.85f),clay,rot);
    for(int i=0;i<65;i++)Box("Raised terracotta cover tile",roof,new(side*3.58f,8.89f,-13.22f+i*.412f),new(7.7f,.09f,.13f),i%5==0?clay:tile,rot);
  }
  Shape("Ceramic ridge cap",PrimitiveType.Cylinder,roof,new(0,9.94f,0),new(.30f,13.50f,.30f),tile,Quaternion.Euler(90,0,0));
 }
 public static string Apply(){
  if(EditorApplication.isPlaying)return "Stop Play mode first.";
  var s=SceneManager.GetActiveScene();if(s.name!="Haven")return "Open Haven first";
  var island=GameObject.Find("Haven - island layout").transform;var oldTemple=island.Find("Temple of the returned");if(oldTemple)Object.DestroyImmediate(oldTemple.gameObject);
  island.localScale=new(2.6f,2f,3.2f);
  var temple=Group("Temple of the returned",island,new(0,.72f,1f)).transform;
  // Architectural dimensions are metres, not scaled art proxies.
  temple.localScale=new(1f/2.6f,1f/2f,1f/3.2f);
  var spawn=island.Find("Player spawn");spawn.localPosition=new(0,.72f,-4.1f);spawn.localScale=new(1f/2.6f,1f/2f,1f/3.2f);
  foreach(var child in island.GetComponentsInChildren<Transform>())if(child && child.parent==island && child.name=="Path slab")Object.DestroyImmediate(child.gameObject);
  foreach(var n in new[]{"Island limestone foundation","Island walking surface","Playable surface","Coast and vegetation","Journey departure marker"}){var g=island.Find(n);if(g)Object.DestroyImmediate(g.gameObject);}
  foreach(var g in island.GetComponentsInChildren<Transform>())if(g && g.parent==island && (g.name=="Coastal stone"||g.name=="Olive tree"))Object.DestroyImmediate(g.gameObject);
  var soil=Mat("M_Dry_earth",new(.56f,.48f,.31f));var turf=Mat("M_Dry_grass",new(.43f,.48f,.26f));var stone=Mat("M_Weathered_limestone",new(.68f,.63f,.52f));var cliff=Mat("M_Cliff_ochre",new(.43f,.39f,.32f));var shore=Mat("M_Shore_sand",new(.83f,.73f,.52f));var white=Mat("M_Warm_plaster",new(.85f,.81f,.68f));var clay=Mat("M_Roof_terracotta",new(.52f,.22f,.13f));var tile=Mat("M_Roof_tile_light",new(.70f,.33f,.19f));var red=Mat("M_Frieze_red",new(.47f,.18f,.12f));var blue=Mat("M_Frieze_blue",new(.12f,.25f,.31f));var dark=Mat("M_Deep_bronze",new(.25f,.20f,.105f));var olive=Mat("M_Olive_leaf",new(.28f,.38f,.19f));var olivelight=Mat("M_Olive_leaf_sun",new(.43f,.52f,.25f));var wood=Mat("M_Olive_bark",new(.32f,.25f,.17f));
  Grain(soil,"T_Dry_ground",.36f);Grain(turf,"T_Grass",.32f);Grain(stone,"T_Limestone",.22f);Grain(cliff,"T_Cliff",.28f);Grain(shore,"T_Sand",.18f);var coast=Group("Coast and vegetation",island).transform;
  var terrain=MeshObj("Continuous rocky island",coast,Island(),soil,turf,stone,cliff,shore);terrain.AddComponent<MeshCollider>().sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;
  // Sea level intersects the irregular submerged skirts instead of exposing a floating disk.
  var sea=island.Find("Aegean sea");sea.localPosition=new(0,-.78f,0);var water=Mat("M_Aegean_water",new(.055f,.50f,.56f),.35f);WaterTexture(water);sea.GetComponent<Renderer>().sharedMaterial=water;
    var rng=new System.Random(481);var rockMesh=RockMesh();
  var foam=Mat("M_Sea_foam",new(.48f,.73f,.70f),.1f);
  var fv=new List<Vector3>();var ft=new List<int>();const int NN=96;
  for(int i=0;i<NN;i++){float a=i*2*Mathf.PI/NN;float r=1.003f+.014f*Mathf.Sin(i*.54f);fv.Add(Point(r,a,-.608f));fv.Add(Point(r+.010f,a,-.608f));}
  for(int i=0;i<NN;i++){if(Mathf.Sin(i*.21f)<-.4f)continue;int aa=i*2,bb=((i+1)%NN)*2;ft.AddRange(new[]{aa,bb,aa+1,bb,bb+1,aa+1});}
  MeshObj("Broken white surf",coast,MakeMesh("Haven_Foam",fv,new List<int>[] {ft}),foam);
  for(int i=0;i<48;i++){
   float a=(float)rng.NextDouble()*Mathf.PI*2;float r=.79f+(float)rng.NextDouble()*.15f;
   var pos=Point(r,a,Height(r,a)+.02f);if(pos.z<-5.5f&&Mathf.Abs(pos.x)<2.8f)continue;
   float k=.45f+(float)rng.NextDouble()*1.05f;var b=MeshObj("Jagged limestone outcrop",coast,rockMesh,i%3==0?cliff:stone);b.transform.localPosition=pos;b.transform.localScale=new(k*1.4f,k*.95f,k);b.transform.localRotation=Quaternion.Euler(12,i*73,15);
  }
    for(int sector=0;sector<3;sector++){
   float center=new float[]{0.18f,1.34f,3.10f}[sector];
   for(int i=0;i<10;i++){float a=center+(float)(rng.NextDouble()-.5)*.54f;float r=.72f+(float)rng.NextDouble()*.22f;
    var pp=Point(r,a,Height(r,a));float k=1.0f+(float)rng.NextDouble()*2.2f;
    var b=MeshObj("Layered bedrock face",coast,rockMesh,i%3==0?cliff:stone);b.transform.localPosition=pp-new Vector3(0,k*.19f,0);b.transform.localRotation=Quaternion.Euler(12+(float)rng.NextDouble()*18,a*57.3f,8);b.transform.localScale=new(k*1.35f,k*.7f,k*.82f);
   }
  }
  Vector3[] trees={new(-6,0,-2.4f),new(6.2f,0,-1.7f),new(-5.5f,0,4.2f),new(5.5f,0,4.2f)};
  for(int i=0;i<trees.Length;i++){
   var tp=trees[i];float angle=Mathf.Atan2(tp.z/9.4f,tp.x/11.8f);float rr=Mathf.Sqrt(tp.x*tp.x/(11.8f*11.8f)+tp.z*tp.z/(9.4f*9.4f))/Shore(angle);tp.y=Height(rr,angle);var g=Group("Wind-shaped olive",coast,tp).transform;
   Limb("Bent trunk",g,new(0,0,0),new(.16f,1.15f,-.06f),.24f,wood); 
   for(int j=0;j<4;j++){float a=j*1.57f+.6f*i;Vector3 tip=new(Mathf.Cos(a)*.56f,1.6f+(j%2)*.2f,Mathf.Sin(a)*.55f);
    Limb("Branch",g,new(.1f,.85f,0),tip,.12f,wood);
    for(int k=0;k<3;k++)Ball("Olive foliage cluster",g,tip+new Vector3(Mathf.Sin(k*2)*.23f,k*.13f,Mathf.Cos(k*2)*.22f),new(1.05f,.56f,1.02f),k%2==0?olive:olivelight);
   }
  }
  for(int i=0;i<55;i++){float a=i*2.39996f;float r=.66f+.18f*(float)rng.NextDouble();var p=Point(r,a,Height(r,a)+.04f);if(p.z<-4.8f&&Mathf.Abs(p.x)<2.8f)continue;Ball("Low thyme scrub",coast,p,new(.35f,.17f,.27f),i%3==0?olivelight:olive);}
  var dock=Group("Landing and ascent",coast).transform;
  // Front approach follows the slope down to a timber landing.
  for(int i=0;i<7;i++){float z=-6.55f-i*.40f;float y=.72f-i*.13f;var step=Box("Rough stone landing step",dock,new(0,y-.10f,z),new(2.0f,.20f,.43f),stone);step.AddComponent<BoxCollider>();}
  for(int i=0;i<8;i++){float z=-9.2f-i*.34f;Box("Weathered dock board",dock,new(0,-.18f,z),new(1.75f,.14f,.33f),wood);}
  for(int i=0;i<3;i++){for(int side=-1;side<=1;side+=2){Box("Dock post",dock,new(side*.78f,-.41f,-9.3f-i*1.1f),new(.15f,.95f,.16f),dark);}}
  // Localized flagstones break up the terrain around the temple, not a featureless uniform circle.
  for(int i=0;i<19;i++){float x=-4.1f+i*.46f;Box("Forecourt paving tile",coast,new(x,.735f,-1.5f),new(.43f,.035f,.48f),i%4==0?white:stone);}
  for(int i=0;i<4;i++){float x=-2.6f+i*1.75f;Box("Low funerary plinth",coast,new(x,.87f,-.95f),new(.43f,.30f,.43f),stone);}
  LargeTemple(temple,stone,white,clay,tile,red,blue,dark,wood);
  // Paved approach continues to the new, much deeper front porch.
  for(int i=0;i<9;i++){float z=-3.28f-i*.35f;float y=Height(Mathf.Abs(z)/9.4f/Shore(-Mathf.PI/2),-Mathf.PI/2);Box("Temple approach flagstone",coast,new(0,y+.016f,z),new(1.40f,.031f,.33f),i%4==0?white:stone);}
  // Original humanoid study: posed limbs, tunic, bronze belt, hair and short Greek sword.
  var old=spawn.Find("Player silhouette (temporary)");if(old)Object.DestroyImmediate(old.gameObject);old=spawn.Find("Returned hero");if(old)Object.DestroyImmediate(old.gameObject);
  var hero=Group("Returned hero",spawn).transform;hero.localRotation=Quaternion.Euler(0,155,0);
  var skin=Mat("M_Hero_warm_skin",new(.65f,.43f,.29f));var linen=Mat("M_Hero_linen",new(.78f,.72f,.57f));var teal=Mat("M_Hero_cloth",new(.10f,.29f,.30f));var hair=Mat("M_Hero_hair",new(.18f,.11f,.07f));var bronze=Mat("M_Hero_bronze",new(.67f,.46f,.20f),.22f);var blade=Mat("M_Hero_blade",new(.74f,.77f,.76f),.38f);
  Ball("Head",hero,new(0,1.69f,0),new(.29f,.34f,.27f),skin);Ball("Dark hair",hero,new(0,1.80f,-.04f),new(.31f,.20f,.30f),hair);Ball("Neck",hero,new(0,1.49f,0),new(.16f,.19f,.17f),skin);
  Ball("Chest and wrapped chiton",hero,new(0,1.22f,0),new(.53f,.63f,.32f),linen);Ball("Hip drapery",hero,new(0,.91f,0),new(.43f,.48f,.37f),teal);
  Box("Bronze belt",hero,new(0,1.01f,0),new(.43f,.10f,.35f),bronze);Box("Belt clasp",hero,new(0,1.01f,.19f),new(.13f,.13f,.05f),dark);
  for(int side=-1;side<=1;side+=2){
   var hip=new Vector3(side*.12f,.84f,0);var knee=new Vector3(side*.15f,.44f,side*.065f);var foot=new Vector3(side*.17f,.13f,side*.12f);
   Limb("Thigh",hero,hip,knee,.18f,skin);Limb("Shin",hero,knee,foot,.135f,skin);Ball("Leather sandal",hero,foot+new Vector3(0,-.06f,.06f),new(.19f,.12f,.31f),wood);
   var sh=new Vector3(side*.26f,1.39f,0);var elbow=new Vector3(side*.39f,1.13f,.06f);var hand=new Vector3(side*.42f,.91f,.15f);Limb("Upper arm",hero,sh,elbow,.15f,skin);Limb("Forearm",hero,elbow,hand,.13f,skin);Ball("Hand",hero,hand,new(.13f,.15f,.12f),skin);Ball("Bronze bracer",hero,elbow*.35f+hand*.65f,new(.16f,.17f,.14f),bronze);
  }
  Box("Xiphos grip",hero,new(.43f,.84f,.15f),new(.065f,.22f,.07f),dark);Box("Crossguard",hero,new(.43f,.76f,.15f),new(.23f,.065f,.08f),bronze);Box("Xiphos blade",hero,new(.43f,.49f,.15f),new(.095f,.50f,.035f),blade);
  var cam=Camera.main;cam.transform.position=new(38,36,-47);cam.transform.LookAt(new Vector3(1,2.8f,0));cam.orthographicSize=29f;var path=SceneManager.GetActiveScene().path;
  EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();EditorApplication.ExecuteMenuItem("Window/General/Game");return path;
 }
 }
}






