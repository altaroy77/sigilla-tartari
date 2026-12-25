using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools{
 public static class HavenExpansionPass{
  const string Art="Assets/Sigilla/Art/";
  static MeshCollider ground;
  static Material stone,plaster,clay,wood,bronze,shadow,path;
  static float G(float x,float z,float cx,float cz,float sx,float sz)=>Mathf.Exp(-((x-cx)*(x-cx)/(sx*sx)+(z-cz)*(z-cz)/(sz*sz)));
  static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  static float Flat(float h,float x,float z,float cx,float cz,float rx,float rz,float y)=>Mathf.Lerp(y,h,S(0,4,Mathf.Max(Mathf.Abs(x-cx)-rx,Mathf.Abs(z-cz)-rz)));
  static float Height(float x,float z,MeshCollider previous){
   float a=Mathf.Atan2((z-9)/51f,x/61f);float b=1+.09f*Mathf.Sin(3*a+.9f)+.06f*Mathf.Cos(5*a-.7f)+.03f*Mathf.Sin(11*a);
   float r=Mathf.Sqrt(x*x/(61*61)+(z-9)*(z-9)/(51*51))/b;
   float n=(Mathf.PerlinNoise(x*.095f+9,z*.09f+29)-.5f)*1.5f+(Mathf.PerlinNoise(x*.31f+11,z*.28f+10)-.5f)*.39f;
   float h=4.8f+7.5f*G(x,z,-35,32,19,17)+10.5f*G(x,z,27,42,18,18)+4.2f*G(x,z,-44,-10,11,18)+3.6f*G(x,z,44,3,11,17)+n;
   h=Flat(h,x,z,-22,-5,7.5f,6,5.55f);h=Flat(h,x,z,22,-5,8,6,5.6f);h=Flat(h,x,z,-15,17,5,5,7.6f);h=Flat(h,x,z,30,17,5.5f,5.4f,6.6f);
   // The original temple platform, hill path and sheltered landing stay at their real elevations.
   float temple=1-S(0,5,Mathf.Max(Mathf.Abs(x)-9,Mathf.Abs(z-3.2f)-14.3f));
   float pier=1-S(2.6f,12,Mathf.Abs(x));if(z>-11)pier*=1-S(-11,-7,z);
   float keep=Mathf.Max(temple,z<-10?pier:0);if(keep>0&&previous.Raycast(new Ray(new Vector3(x,45,z),Vector3.down),out var hit,100))h=Mathf.Lerp(h,hit.point.y,keep);
   float cliff=1-S(.78f,1.015f,r);float y=Mathf.Lerp(-2.2f,h,cliff);
   if(r>.79f&&r<1.005f)y+=Mathf.Sin(r*58+Mathf.Sin(a*11)*.8f)*.38f*Mathf.Sin(Mathf.InverseLerp(.79f,1.005f,r)*Mathf.PI);
   // Inlet curves round the existing skiff. It does not get buried as the island grows.
   float bay=(1-S(4,17,Mathf.Abs(x)))*(1-S(-32,-22,z));y=Mathf.Lerp(y,Mathf.Min(y,-1.7f),bay);if(keep>.01f&&previous.Raycast(new Ray(new Vector3(x,45,z),Vector3.down),out hit,100))y=Mathf.Lerp(y,hit.point.y,keep);
   return y;
  }
  static Mesh Save(string name,List<Vector3> v,List<int> t){var m=new Mesh{name=name};m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,v.Select(q=>new Vector2(q.x*.1f,q.z*.1f)).ToList());m.RecalculateNormals();m.RecalculateBounds();var p=Art+"Models/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);return old;}AssetDatabase.CreateAsset(m,p);return m;}
  static Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+n+".mat");
  static Transform Group(string n,Transform p,Vector3 pos){var o=new GameObject(n).transform;if(p)o.SetParent(p,false);o.position=pos;return o;}
  static GameObject Box(string n,Transform root,Vector3 local,Vector3 size,Material m,bool coll=false,Quaternion rot=default){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(root,false);o.transform.localPosition=local;o.transform.localScale=size;if(rot!=default)o.transform.localRotation=rot;o.GetComponent<Renderer>().sharedMaterial=m;if(!coll)Object.DestroyImmediate(o.GetComponent<Collider>());o.isStatic=true;return o;}
  static float Y(float x,float z){return ground.Raycast(new Ray(new Vector3(x,45,z),Vector3.down),out var h,100)?h.point.y:-2.2f;}
  static Vector3 P(float x,float z,float off=0)=>new(x,Y(x,z)+off,z);
  static Transform CreateBuilding(Transform parent,string name,float x,float z,float w,float d,bool restored,string role){
   var g=Group(name,parent,P(x,z));
   Box("Raised limestone footing",g,new(0,.15f,0),new(w+.6f,.30f,d+.5f),stone,true);
   // Layers of rubble laid on the walls instead of a single unbroken cube.
   for(int side=-1;side<=1;side+=2){
    Box("Side masonry core",g,new(side*(w*.5f-.18f),1.6f,0),new(.36f,2.9f,d),plaster,true);
    for(int row=0;row<5;row++)for(int j=0;j<Mathf.FloorToInt(d/.82f);j++){float zz=-d*.5f+.45f+j*.82f+(row%2)*.13f;Box("Limestone rubble facing",g,new(side*(w*.5f+.02f),.51f+row*.43f,zz),new(.08f,.39f,.79f),stone);}
   }
   Box("Back masonry",g,new(0,1.62f,d*.5f-.18f),new(w,2.90f,.36f),plaster,true);
   float opening=role=="forge"?2.45f:1.75f;float pier=(w-opening)*.5f;
   for(int side=-1;side<=1;side+=2){Box("Door jamb wall",g,new(side*(opening*.5f+pier*.5f),1.54f,-d*.5f+.19f),new(pier,2.76f,.38f),plaster,true);Box("Door jamb ashlar",g,new(side*(opening*.5f+.12f),1.56f,-d*.5f-.04f),new(.23f,2.58f,.33f),stone);}
   Box("Limestone door lintel",g,new(0,2.98f,-d*.5f+.1f),new(w,.37f,.47f),stone,true);
   for(int i=0;i<Mathf.CeilToInt(w/.72f);i++){float xx=-w*.5f+.36f+i*.72f;if(i%4==0||restored)Box("Front stone lower course",g,new(xx,.40f,-d*.5f-.03f),new(.68f,.24f,.09f),stone);}
   float pitch=Mathf.Atan2(1.45f,w*.5f)*Mathf.Rad2Deg;float slope=Mathf.Sqrt(w*w*.25f+1.45f*1.45f)+.37f;
   foreach(int side in new[]{-1,1}){
    bool roof=restored||side==-1;var rot=Quaternion.Euler(0,0,-side*pitch);
    for(int i=0;i<Mathf.CeilToInt(d/.72f);i++){float zz=-d*.5f+i*.72f;Box("Roof rafter",g,new(side*w*.25f,3.54f,zz),new(slope,.16f,.14f),wood,false,rot);}
    if(roof){Box("Terracotta roofing",g,new(side*w*.25f,3.68f,0),new(slope,.11f,d+.32f),clay,false,rot);for(int i=0;i<Mathf.CeilToInt(d/.35f);i++){float zz=-d*.5f+i*.35f;if(!restored&&i>Mathf.CeilToInt(d/.35f)*.77f)continue;Box("Rounded roof tile ridge",g,new(side*w*.25f,3.77f,zz),new(slope,.075f,.105f),clay,false,rot);}}
   }
   if(!restored){var rng=new System.Random((int)(x*97+z*13));for(int i=0;i<13;i++){float xx=(float)(rng.NextDouble()-.5)*w;float zz=-d*.5f-.3f-(float)rng.NextDouble()*1.6f;Box("Fallen wall fragments",g,new(xx,.14f,zz),new(.35f+(float)rng.NextDouble()*.24f,.23f,.23f),i%3==0?clay:stone,false,Quaternion.Euler(0,(float)rng.NextDouble()*90,9));}}
   if(role=="forge"){
    Box("Stone forge hearth",g,new(-w*.26f,.65f,d*.24f),new(1.8f,1.0f,1.65f),stone,true);Box("Dark hearth mouth",g,new(-w*.26f,.78f,d*.24f-.83f),new(1.05f,.52f,.05f),shadow);Box("Forge chimney",g,new(-w*.26f,3.10f,d*.24f),new(.95f,3.6f,.92f),stone,true);Box("Chimney cap",g,new(-w*.26f,4.92f,d*.24f),new(1.16f,.18f,1.12f),stone);
    Box("Anvil block",g,new(w*.21f,.55f,-.27f),new(.8f,.95f,.8f),wood,true);Box("Iron anvil",g,new(w*.21f,1.10f,-.27f),new(.92f,.23f,.47f),bronze);Box("Anvil horn",g,new(w*.21f+.58f,1.08f,-.27f),new(.45f,.13f,.24f),bronze,false,Quaternion.Euler(0,0,-12));
    if(restored){var glow=M("M_Brazier_ember");Box("Glowing forge coals",g,new(-w*.26f,.80f,d*.24f-.79f),new(.85f,.18f,.12f),glow);var l=Group("Warm forge light",g,g.TransformPoint(new(-w*.26f,1.15f,d*.24f-.8f))).gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=5;l.intensity=2;l.color=new(1,.48f,.19f);}
   }else if(role=="market"){
    for(int i=0;i<3;i++){float xx=-w*.30f+i*w*.30f;Box("Market support post",g,new(xx,1.12f,-d*.5f-1.6f),new(.14f,2.15f,.14f),wood,true);}
    Box("Market counter",g,new(0,.89f,-d*.5f-.95f),new(w*.75f,.15f,.75f),wood,true);
    if(restored){var textile=M("M_Harbor_woven_linen");Box("Restored woven shade",g,new(0,2.22f,-d*.5f-1.1f),new(w*.87f,.1f,1.9f),textile,false,Quaternion.Euler(-8,0,0));for(int i=0;i<5;i++)Box("Cedar goods crate",g,new(-w*.3f+i*w*.15f,.33f,-d*.1f),new(.5f,.6f,.5f),wood);}
   }else if(role=="priest"){
    Box("Small sacred altar",g,new(0,.75f,d*.24f),new(1.5f,1.0f,.9f),stone,true);Box("Altar cap",g,new(0,1.30f,d*.24f),new(1.7f,.14f,1.05f),plaster);
    if(restored){Box("Golden votive tablet",g,new(0,1.52f,d*.24f),new(.45f,.30f,.24f),bronze);}
   }
   return g;
  }
  static void Road(Transform root,string name,Vector2[] points,float width){var v=new List<Vector3>();var idx=new List<int>();for(int s=0;s<points.Length-1;s++){Vector2 a=points[s],b=points[s+1];int n=Mathf.CeilToInt(Vector2.Distance(a,b)/.54f);var dir=(b-a).normalized;var side=new Vector2(-dir.y,dir.x);for(int i=0;i<n;i++){var p=Vector2.Lerp(a,b,i/(float)n);var q=Vector2.Lerp(a,b,(i+1)/(float)n);var l=p-side*width*.5f;var r=p+side*width*.5f;var ll=q-side*width*.5f;var rr=q+side*width*.5f;int k=v.Count;v.Add(P(l.x,l.y,.045f));v.Add(P(r.x,r.y,.045f));v.Add(P(ll.x,ll.y,.045f));v.Add(P(rr.x,rr.y,.045f));idx.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}}
   var m=Save(name,v,idx);var o=Group(name,root,Vector3.zero);o.gameObject.AddComponent<MeshFilter>().sharedMesh=m;o.gameObject.AddComponent<MeshRenderer>().sharedMaterial=path;
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var island=GameObject.Find("Haven - island layout").transform;var coast=island.Find("Coast and vegetation");var terrain=coast.Find("Continuous sculpted limestone massif");var mc=terrain.GetComponent<MeshCollider>();
   // Keep the original bedrock collider separately while building the larger contour.
   var old=GameObject.Find("Haven settlement - future residents");if(old)Object.DestroyImmediate(old);
   var oldFoam=coast.Find("Surf along actual tidal edge");if(oldFoam)oldFoam.gameObject.SetActive(false);
   var vertices=new List<Vector3>();var indices=new List<int>();const int NX=137,NZ=126;for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){float wx=-68+x,wz=-48+z;vertices.Add(coast.InverseTransformPoint(new(wx,Height(wx,wz,mc),wz)));}
   for(int z=0;z<NZ-1;z++)for(int x=0;x<NX-1;x++){int a=z*NX+x,b=a+1,c=a+NX,d=c+1;indices.AddRange(new[]{a,c,b,b,c,d});}
   var mesh=Save("Haven_Expanded_Landmass",vertices,indices);terrain.GetComponent<MeshFilter>().sharedMesh=mesh;terrain.GetComponent<MeshRenderer>().sharedMaterials=new[]{M("M_Aegean_blended_surface")};mc.sharedMesh=mesh;ground=mc;Physics.SyncTransforms();
   var root=Group("Haven settlement - future residents",null,Vector3.zero);stone=M("M_Weathered_limestone");plaster=M("M_Warm_plaster");clay=M("M_Roof_terracotta");wood=M("M_Wood");bronze=M("M_Gold");shadow=M("M_Shadow");path=M("M_Aegean_Path");
   var state=root.gameObject.AddComponent<HavenRestoration>();
   var pr=CreateBuilding(root,"Ruin - priest's house",-15,17,5.4f,4.5f,false,"priest");var po=CreateBuilding(root,"Occupied - priest's house",-15,17,5.4f,4.5f,true,"priest");state.priestRuin=pr.gameObject;state.priestOccupied=po.gameObject;
   var mar=CreateBuilding(root,"Ruin - trading house",22,-5,8.0f,5.3f,false,"market");var mao=CreateBuilding(root,"Occupied - trading house",22,-5,8.0f,5.3f,true,"market");state.marketRuin=mar.gameObject;state.marketOccupied=mao.gameObject;
   var fr=CreateBuilding(root,"Ruin - smithy",-22,-5,7.0f,5.3f,false,"forge");var fo=CreateBuilding(root,"Occupied - smithy",-22,-5,7.0f,5.3f,true,"forge");state.forgeRuin=fr.gameObject;state.forgeOccupied=fo.gameObject;
   var store=CreateBuilding(root,"Abandoned stone storeroom",30,17,6.5f,5.8f,false,"store");state.Apply(new PlayerProfile());
   Road(root,"Haven_Market_lane",new[]{new Vector2(0,-12.1f),new Vector2(8,-13.7f),new Vector2(16,-11),new Vector2(22,-9)},2.3f);
   Road(root,"Haven_Smithy_lane",new[]{new Vector2(0,-12.1f),new Vector2(-8,-13.7f),new Vector2(-16,-11),new Vector2(-22,-9)},2.3f);
   Road(root,"Haven_Priest_lane",new[]{new Vector2(-22,-9),new Vector2(-29,0),new Vector2(-25,11),new Vector2(-15,13)},1.8f);
   Road(root,"Haven_Store_lane",new[]{new Vector2(22,-9),new Vector2(32,-1),new Vector2(35,8),new Vector2(30,13)},1.8f);
   var foliage=coast.Cast<Transform>().Where(t=>t.name=="Wind-shaped olive").ToArray();var tree=foliage.FirstOrDefault();foreach(var tr in foliage){var p=tr.position;tr.position=P(p.x,p.z);}
   if(tree){var points=new[]{new Vector2(-35,-12),new Vector2(-30,9),new Vector2(-42,14),new Vector2(-34,28),new Vector2(-18,36),new Vector2(-7,43),new Vector2(15,35),new Vector2(27,30),new Vector2(39,14),new Vector2(39,-7),new Vector2(48,4),new Vector2(-44,-1),new Vector2(-32,-22),new Vector2(30,-23),new Vector2(13,17),new Vector2(-12,29)};int i=0;foreach(var p in points){if(Y(p.x,p.y)<1)continue;var copy=Object.Instantiate(tree.gameObject,coast);copy.name="Olive grove expansion";copy.transform.position=P(p.x,p.y);copy.transform.localRotation=Quaternion.Euler(0,i++*41,0);}}
   foreach(Transform t in coast)if(t.name=="Thyme and lentisk on slope"){var p=t.position;float y=Y(p.x,p.z);t.position=new(p.x,y,p.z);if((Mathf.Abs(p.x-22)<5&&Mathf.Abs(p.z+5)<4)||(Mathf.Abs(p.x+22)<5&&Mathf.Abs(p.z+5)<4))t.gameObject.SetActive(false);}
   var cam=Camera.main;cam.transform.position=new(70,62,-88);cam.transform.LookAt(new Vector3(0,3,9));cam.orthographicSize=61f;
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return $"Island extent {NX-1} x {NZ-1} m; three progressive buildings, roads, groves. Terrain mesh vertices {mesh.vertexCount}.";
  }
 }
}
