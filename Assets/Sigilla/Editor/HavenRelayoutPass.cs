using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace Sigilla.EditorTools {
 /// <summary>Temple on the western ridge; individual resident sites follow the descending harbor road.</summary>
 public static class HavenRelayoutPass {
  const string Art="Assets/Sigilla/Art/";const float Scale=.055f,OffsetZ=16f,Sea=-1.26f;const int NX=331,NZ=141;
  [Serializable]class Grid{public int width,height;public float lonMin,lonMax,latMin,latMax;public float[] heights,centerMeters,majorAxis,minorAxis;}
  class Site{public string road;public Transform ruin,restored;public Vector3 pos;public Quaternion rot;public float width,depth;public Vector3 door;public List<Vector3> branch;}
  static Grid grid;static MeshCollider terrain;static Transform tr;static Quaternion templeRot;static Vector3 templePos;static List<Site> sites;static List<Vector3> main;
  static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  static float Raw(float x,float z){float v=x/Scale,u=(z-OffsetZ)/Scale;float east=grid.centerMeters[0]+grid.majorAxis[0]*v+grid.minorAxis[0]*u,north=grid.centerMeters[1]+grid.majorAxis[1]*v+grid.minorAxis[1]*u;float lon=23.92611f+east/(111320*Mathf.Cos(37.47389f*Mathf.Deg2Rad)),lat=37.47389f+north/111320;if(lon<grid.lonMin||lon>grid.lonMax||lat<grid.latMin||lat>grid.latMax)return -10;float u0=Mathf.Clamp((lon-grid.lonMin)/(grid.lonMax-grid.lonMin)*(grid.width-1),0,grid.width-1.001f),v0=Mathf.Clamp((lat-grid.latMin)/(grid.latMax-grid.latMin)*(grid.height-1),0,grid.height-1.001f);int a=(int)u0,b=(int)v0,k=b*grid.width+a;return Mathf.Lerp(Mathf.Lerp(grid.heights[k],grid.heights[k+1],u0-a),Mathf.Lerp(grid.heights[k+grid.width],grid.heights[k+grid.width+1],u0-a),v0-b);}
  static float Dist(Vector3 p,List<Vector3> curve,out float y){float best=1e9f;y=0;for(int i=1;i<curve.Count;i++){var a=curve[i-1];var d=curve[i]-a;d.y=0;var r=p-a;r.y=0;float t=d.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector3.Dot(r,d)/d.sqrMagnitude);float dd=(r-d*t).sqrMagnitude;if(dd<best){best=dd;y=Mathf.Lerp(curve[i-1].y,curve[i].y,t);}}return Mathf.Sqrt(best);}
  static float Rect(Vector3 p,Vector3 c,Quaternion q,float w,float d){var a=Quaternion.Inverse(q)*(p-c);return Mathf.Max(Mathf.Abs(a.x)-w*.5f,Mathf.Abs(a.z)-d*.5f);}
  static Vector3 Nearest(Vector3 p,List<Vector3> curve){float y=0,d=Dist(p,curve,out y);var best=curve[0];float m=1e9f;for(int i=1;i<curve.Count;i++){var a=curve[i-1];var q=curve[i]-a;q.y=0;var r=p-a;r.y=0;float t=q.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector3.Dot(q,r)/q.sqrMagnitude);var b=Vector3.Lerp(curve[i-1],curve[i],t);var x=p-b;x.y=0;if(x.sqrMagnitude<m){m=x.sqrMagnitude;best=b;}}return best;}
  static Site Create(string road,string ruin,string occupied,Vector3 p,float w,float d){
   var nearest=Nearest(p,main);var facing=nearest-p;facing.y=0;var rot=Quaternion.LookRotation(-facing.normalized,Vector3.up);var site=new Site{road=road,ruin=GameObject.Find("Haven settlement - future residents").transform.Find(ruin),restored=string.IsNullOrEmpty(occupied)?null:GameObject.Find("Haven settlement - future residents").transform.Find(occupied),pos=p,rot=rot,width=w,depth=d};site.door=p+rot*new Vector3(0,0,-d*.5f-.7f);site.branch=new List<Vector3>{nearest,site.door};return site;
  }
  static float Height(Vector3 p,float old){
   float e=Raw(p.x,p.z);float y=e>=0?Sea+e*.091f:Mathf.Min(old,Sea-.75f);
   // Keep the approved existing stone ramp, pier, and its graded land approach.
   float keep=(1-S(3.0f,9.0f,Mathf.Abs(p.x)))*(1-S(-13.1f,-8.5f,p.z));
   y=Mathf.Lerp(y,old,keep);
   float d=Rect(p,templePos,templeRot,16.9f,29.3f);y=Mathf.Lerp(y,templePos.y-.035f,1-S(0,5.8f,d));
   foreach(var site in sites){float dt=Rect(p,site.pos,site.rot,site.width+1.6f,site.depth+1.8f);y=Mathf.Lerp(y,site.pos.y,1-S(0,4.0f,dt));}
   float roadD=Dist(p,main,out var roadY);y=Mathf.Lerp(y,roadY,1-S(1.6f,5.2f,roadD));
   foreach(var site in sites){float branchD=Dist(p,site.branch,out var branchY);y=Mathf.Lerp(y,branchY,1-S(.9f,3.8f,branchD));}
   return y;
  }
  static List<Vector3> Densify(List<Vector3> points){var p=new List<Vector3>();for(int i=1;i<points.Count;i++){var a=points[i-1];var b=points[i];int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z))/.23f));for(int j=0;j<n;j++)p.Add(Vector3.Lerp(a,b,j/(float)n));}p.Add(points.Last());return p;}
  static void RoadMesh(GameObject obj,List<Vector3> path,float width,bool includeOldRamp=false,int joinRow=0,Vector3[] oldV=null,Vector2[] oldUV=null){
   var f=obj.GetComponent<MeshFilter>();var m=f.sharedMesh;const int cols=11;var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();float traveled=0;
   var points=Densify(path);for(int i=0;i<points.Count;i++){if(i>0)traveled+=Vector3.Distance(points[i-1],points[i]);var d=points[Mathf.Min(points.Count-1,i+1)]-points[Mathf.Max(0,i-1)];d.y=0;d.Normalize();var side=new Vector3(-d.z,0,d.x);
    if(includeOldRamp&&i==points.Count-1)break;
    for(int j=0;j<cols;j++){float u=j/(float)(cols-1);var p=points[i]+side*(u-.5f)*width;if(terrain.Raycast(new Ray(p+Vector3.up*35,Vector3.down),out var h,80))p=h.point+Vector3.up*.075f;v.Add(obj.transform.InverseTransformPoint(p));uv.Add(new Vector2(u*width/1.6f,traveled/1.8f));}
   }
   if(includeOldRamp)for(int i=joinRow*cols;i<oldV.Length;i++){v.Add(oldV[i]);uv.Add(oldUV.Length==oldV.Length?new Vector2(oldUV[i].x,oldUV[i].y-oldUV[joinRow*cols].y+traveled/1.8f):Vector2.zero);}
   for(int i=0;i<v.Count/cols-1;i++)for(int j=0;j<cols-1;j++){int a=i*cols+j,b=a+1,c=a+cols,d=c+1;foreach(var t in new[]{new[]{a,b,c},new[]{b,d,c}}){if(Vector3.Cross(v[t[1]]-v[t[0]],v[t[2]]-v[t[0]]).y<0){ix.Add(t[0]);ix.Add(t[2]);ix.Add(t[1]);}else ix.AddRange(t);}}
   m.Clear();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateBounds();EditorUtility.SetDirty(m);
  }
  static bool NewSettlement(Vector3 p){if(Rect(p,templePos,templeRot,17.5f,30.5f)<.6f)return true;foreach(var s in sites)if(Rect(p,s.pos,s.rot,s.width+1.6f,s.depth+1.6f)<.75f)return true;if(Dist(p,main,out _)<1.9f)return true;foreach(var s in sites)if(Dist(p,s.branch,out _)<1.15f)return true;return false;}
  static int MoveRetainingCourses(Transform temple,Vector3 original,Quaternion previousRotation){
  var coast=GameObject.Find("Coast and vegetation").transform;
  var blocks=coast.Cast<Transform>().Where(t=>t.name=="Terrace retaining limestone course").ToArray();
  var delta=temple.rotation*Quaternion.Inverse(previousRotation);
  foreach(var t in blocks){var p=temple.position+delta*(t.position-original);var rotation=delta*t.rotation;t.SetParent(temple,true);t.position=p;t.rotation=rotation;}
  return blocks.Length;
 }
 public static string RepairRetainingCourses(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var temple=GameObject.Find("Temple of the returned").transform;
  int n=MoveRetainingCourses(temple,new Vector3(0,7.3f,3.2f),Quaternion.identity);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return n+" original retaining stones moved with their temple terrace; old alley cleared.";
 }
 public static string GradeAccess(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");tr=GameObject.Find("Continuous sculpted limestone massif").transform;terrain=tr.GetComponent<MeshCollider>();var mesh=terrain.sharedMesh;var v=mesh.vertices;if(v.Length!=NX*NZ)throw new InvalidOperationException("Agios grid expected");
  var restoration=UnityEngine.Object.FindFirstObjectByType<HavenRestoration>();foreach(var pair in new[]{new[]{restoration.priestRuin,restoration.priestOccupied},new[]{restoration.marketRuin,restoration.marketOccupied},new[]{restoration.forgeRuin,restoration.forgeOccupied}}){pair[1].transform.position=pair[0].transform.position;pair[1].transform.rotation=pair[0].transform.rotation;}
  var roads=new[]{"Winding footpath to landing","Haven_Priest_lane","Haven_Market_lane","Haven_Smithy_lane","Haven_Store_lane"}.Select(GameObject.Find).ToArray();
  var curves=new List<List<Vector3>>();foreach(var road in roads){var a=road.GetComponent<MeshFilter>().sharedMesh.vertices;curves.Add(Enumerable.Range(0,a.Length/11).Select(i=>road.transform.TransformPoint(a[i*11+5])).Where(p=>p.z>-22.4f).ToList());}
  var dist=new float[v.Length];var y=new float[v.Length];for(int i=0;i<v.Length;i++){var p=tr.TransformPoint(v[i]);y[i]=p.y;dist[i]=p.z<-22.4f||p.y<Sea+.15f?999:curves.Min(c=>Dist(p,c,out _));}
  void Project(int a,int b,float len){if(Mathf.Min(dist[a],dist[b])>2.65f||Mathf.Max(dist[a],dist[b])>4.5f)return;float dh=y[b]-y[a],excess=Mathf.Abs(dh)-len*.45f;if(excess<=0)return;float wa=1-S(2.5f,4.7f,dist[a]),wb=1-S(2.5f,4.7f,dist[b]);float sum=wa+wb;if(sum<.001f)return;y[a]+=Mathf.Sign(dh)*excess*wa/sum;y[b]-=Mathf.Sign(dh)*excess*wb/sum;}
  for(int pass=0;pass<70;pass++)for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){int i=z*NX+x;if(x+1<NX)Project(i,i+1,1);if(z+1<NZ)Project(i,i+NX,1);if(x+1<NX&&z+1<NZ){Project(i,i+NX+1,1.414f);Project(i+1,i+NX,1.414f);}}
  int n=0;for(int i=0;i<v.Length;i++){var p=tr.TransformPoint(v[i]);if(Mathf.Abs(p.y-y[i])>.001f){p.y=y[i];v[i]=tr.InverseTransformPoint(p);n++;}}
  mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();terrain.sharedMesh=null;terrain.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
  foreach(var road in roads){var f=road.GetComponent<MeshFilter>();var rm=f.sharedMesh;var a=rm.vertices;for(int i=0;i<a.Length;i++){var p=road.transform.TransformPoint(a[i]);if(road.name=="Winding footpath to landing"&&p.z<-22.4f)continue;if(terrain.Raycast(new Ray(p+Vector3.up*35,Vector3.down),out var h,80))a[i]=road.transform.InverseTransformPoint(h.point+Vector3.up*.075f);}rm.vertices=a;rm.RecalculateNormals();rm.RecalculateBounds();EditorUtility.SetDirty(rm);}
  var zone=UnityEngine.Object.FindFirstObjectByType<ZoneBindings>();var hero=zone.hero.transform.position;if(terrain.Raycast(new Ray(hero+Vector3.up*40,Vector3.down),out var hh,80))zone.hero.transform.position=hh.point+Vector3.up*.12f;
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"{n} approach terrain vertices locally graded; restored resident variants moved to their exact respective ruins.";
 }
 public static string Build(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");tr=GameObject.Find("Continuous sculpted limestone massif").transform;terrain=tr.GetComponent<MeshCollider>();grid=JsonUtility.FromJson<Grid>(File.ReadAllText(Art+"Geography/AgiosGeorgios.height.json"));var m=terrain.sharedMesh;var v=m.vertices;if(v.Length!=NX*NZ)throw new InvalidOperationException("Run real island terrain pass first");
   var temple=GameObject.Find("Temple of the returned").transform;var oldTemple=temple.position;var oldRotation=temple.rotation;templePos=new Vector3(-59,13.2f,17);templeRot=Quaternion.Euler(0,-65,0);
   var foot=GameObject.Find("Winding footpath to landing");var oldV=foot.GetComponent<MeshFilter>().sharedMesh.vertices;var oldUV=foot.GetComponent<MeshFilter>().sharedMesh.uv;int join=Enumerable.Range(0,oldV.Length/11).OrderBy(i=>Mathf.Abs(foot.transform.TransformPoint(oldV[i*11+5]).z+13.12f)).First();var joinPoint=foot.transform.TransformPoint(oldV[join*11+5]);joinPoint.y-=.075f;
   var spawn=templePos+templeRot*new Vector3(0,0,-16.3f);spawn.y=templePos.y-.035f;
   main=new List<Vector3>{spawn,new Vector3(-38.5f,11.8f,5.2f),new Vector3(-30,10.15f,1.8f),new Vector3(-22.0f,8.7f,-3.0f),new Vector3(-13.4f,7.15f,-8.0f),new Vector3(-5.1f,6.65f,-11.1f),joinPoint};
   sites=new List<Site>{Create("Haven_Priest_lane","Ruin - priest's house","Occupied - priest's house",new Vector3(-40,12.25f,13),5.4f,4.5f),Create("Haven_Smithy_lane","Ruin - smithy","Occupied - smithy",new Vector3(-30,9.1f,-5.0f),7,5.3f),Create("Haven_Market_lane","Ruin - trading house","Occupied - trading house",new Vector3(-19,9.1f,3),8,5.3f),Create("Haven_Store_lane","Abandoned stone storeroom","",new Vector3(-9,6.95f,-6),6.5f,5.8f)};
   var zone=UnityEngine.Object.FindFirstObjectByType<ZoneBindings>();var priest=sites[0];var local=priest.ruin.InverseTransformPoint(zone.priest.position);
   var oldTerrain=(Vector3[])v.Clone();var grass=GameObject.Find("Hand-painted grasses and herbs");var gf=grass?grass.GetComponent<MeshFilter>():null;var gv=gf?gf.sharedMesh.vertices:null;float[] gh=gv==null?null:new float[gv.Length];
   if(gv!=null)for(int i=0;i<gv.Length;i++){var p=gf.transform.TransformPoint(gv[i]);gh[i]=terrain.Raycast(new Ray(p+Vector3.up*45,Vector3.down),out var h,100)?h.point.y:p.y;}
   for(int i=0;i<v.Length;i++){var p=tr.TransformPoint(v[i]);p.y=Height(p,p.y);if(p.y<Sea+.02f)p.y=Mathf.Min(p.y,Sea-.65f);v[i]=tr.InverseTransformPoint(p);}
   m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();var colors=m.colors;if(colors.Length!=v.Length)colors=new Color[v.Length];var normals=m.normals;
   for(int i=0;i<v.Length;i++){var p=tr.TransformPoint(v[i]);float slope=1-normals[i].y;var k=colors[i];k.g=NewSettlement(p)?0:Mathf.Clamp01(k.g*(1-S(.25f,.75f,slope)));colors[i]=k;}m.colors=colors;
   terrain.sharedMesh=null;terrain.sharedMesh=m;EditorUtility.SetDirty(m);Physics.SyncTransforms();
   temple.position=templePos;temple.rotation=templeRot;MoveRetainingCourses(temple,oldTemple,oldRotation);zone.hero.transform.position=spawn+Vector3.up*.12f;zone.hero.transform.rotation=templeRot;
   foreach(var s in sites){if(s.ruin){s.ruin.position=s.pos;s.ruin.rotation=s.rot;}if(s.restored){s.restored.position=s.pos;s.restored.rotation=s.rot;}}
   zone.priest.position=priest.ruin.TransformPoint(local);
   RoadMesh(foot,main,2.4f,true,join,oldV,oldUV);
   foreach(var s in sites){RoadMesh(GameObject.Find(s.road),s.branch,1.65f);}
   foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(t=>t.name=="Wind-shaped olive"||t.name=="Wind-bent olive tree"||t.name=="Olive grove expansion"||t.name=="Sacred cypress"||t.name=="Thyme and lentisk on slope"||t.name.StartsWith("Landscape grove -")).ToArray()){var p=t.position;if(NewSettlement(p)){t.gameObject.SetActive(false);continue;}if(terrain.Raycast(new Ray(p+Vector3.up*45,Vector3.down),out var h,100)&&h.point.y>.35f)t.position=h.point;else t.gameObject.SetActive(false);}
   if(gv!=null){var gm=gf.sharedMesh;var valid=new bool[gv.Length];for(int i=0;i<gv.Length;i++){var p=gf.transform.TransformPoint(gv[i]);if(!NewSettlement(p)&&terrain.Raycast(new Ray(p+Vector3.up*45,Vector3.down),out var h,100)&&h.point.y>.32f){valid[i]=true;gv[i]=gf.transform.InverseTransformPoint(p+Vector3.up*(h.point.y-gh[i]));}}var tris=gm.triangles;var good=new List<int>();for(int i=0;i<tris.Length;i+=3)if(valid[tris[i]]&&valid[tris[i+1]]&&valid[tris[i+2]])good.AddRange(new[]{tris[i],tris[i+1],tris[i+2]});gm.vertices=gv;gm.SetTriangles(good,0);gm.RecalculateBounds();EditorUtility.SetDirty(gm);}
   var cam=Camera.main;cam.transform.position=new Vector3(46,70,-92);cam.transform.LookAt(new Vector3(-35,8,7));cam.orthographicSize=58;
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Western temple terrace, four independent resident sites along the graded descent, original pier and ramp retained. No new environment model or animation created.";
  }
 }
}
