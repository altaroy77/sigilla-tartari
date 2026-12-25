using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Constrain the full walkable road cross-section, not merely its center samples.</summary>
 public static class LocalRoadCorridorPass {
  const int NX=191,NZ=261;const float MaxGrade=.46f;
  static MainlandWorld world;static Vector3[] old;static float[] distances;static readonly Collider[] hits=new Collider[32];
  class Road{public MeshFilter f;public Vector3[] shape;public float width;}
  static float OldY(float x,float z){
   float a=Mathf.Clamp(x+95,0,190),b=Mathf.Clamp(z+70,0,260);
   int i=Mathf.Min((int)a,189),j=Mathf.Min((int)b,259);float u=a-i,v=b-j;
   int k=j*NX+i;float y0=old[k].y,y1=old[k+1].y,y2=old[k+NX].y,y3=old[k+NX+1].y;
   return u+v<=1?y0+u*(y1-y0)+v*(y2-y0):y3+(1-u)*(y2-y3)+(1-v)*(y1-y3);
  }
  static float FlatSq(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
  static float SegmentSq(Vector3 p,Vector3 a,Vector3 b){var d=b-a;d.y=0;var r=p-a;r.y=0;float t=d.sqrMagnitude<.000001f?0:Mathf.Clamp01(Vector3.Dot(r,d)/d.sqrMagnitude);return FlatSq(p,a+d*t);}
  static float Dist(Vector3 p,Road[] roads){float m=999999;foreach(var r in roads)for(int j=0;j<r.shape.Length-1;j+=3)m=Mathf.Min(m,SegmentSq(p,r.shape[j],r.shape[Mathf.Min(j+3,r.shape.Length-1)]));return Mathf.Sqrt(m);}
  static float Smooth(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
  static void Project(float[] y,int a,int b,float length){
   // The road has usable shoulders. Both vertices of triangles throughout this corridor must obey the grade.
   if(Mathf.Min(distances[a],distances[b])>3.2f||Mathf.Max(distances[a],distances[b])>5.0f)return;
   float dh=y[b]-y[a],excess=Mathf.Abs(dh)-length*MaxGrade;if(excess<=0)return;
   float wa=1-Smooth(3.1f,5.25f,distances[a]),wb=1-Smooth(3.1f,5.25f,distances[b]);float sum=wa+wb;if(sum<.0001f)return;
   float sign=Mathf.Sign(dh);y[a]+=excess*sign*wa/sum;y[b]-=excess*sign*wb/sum;
  }
  static bool Ground(Vector3 p,out Vector3 q,bool obstacles=true){
   q=p;if(!world.TryGround(p,out var h)||h.point.y<-.50f||h.normal.y<.65f)return false;q=h.point;
   if(world.countryLakes!=null)foreach(var l in world.countryLakes)if(l.Contains(q))return false;
   if(obstacles){int count=Physics.OverlapCapsuleNonAlloc(q+Vector3.up*.39f,q+Vector3.up*1.52f,.34f,hits,~0,QueryTriggerInteraction.Ignore);for(int i=0;i<count;i++){var c=hits[i];if(c&&c!=world.ground&&!(c is CharacterController)&&c.bounds.max.y>q.y+.35f)return false;}}
   return true;
  }
  static bool Segment(Vector3 a,Vector3 b,List<Vector3> samples){
   int n=Mathf.Max(1,Mathf.CeilToInt(Mathf.Sqrt(FlatSq(a,b))/.26f));var tmp=new List<Vector3>();Vector3 prev=a;
   for(int i=1;i<=n;i++){var p=Vector3.Lerp(a,b,i/(float)n);if(!Ground(p,out var q)||!world.CanWalk(prev,q,null))return false;tmp.Add(q);prev=q;}
   samples.AddRange(tmp);return true;
  }
  static void Refit(Road r,List<Vector3> path){
   var mesh=r.f.sharedMesh;const int cols=7;var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();float traveled=0;
   for(int i=0;i<path.Count;i++){
    if(i>0)traveled+=Vector3.Distance(path[i],path[i-1]);var d=path[Mathf.Min(path.Count-1,i+1)]-path[Mathf.Max(0,i-1)];d.y=0;d.Normalize();var side=new Vector3(-d.z,0,d.x);
    for(int j=0;j<cols;j++){float u=j/(float)(cols-1);var p=path[i]+side*(u-.5f)*r.width;if(world.TryGround(p,out var h))p=h.point;else p=path[i];v.Add(r.f.transform.InverseTransformPoint(p+Vector3.up*.055f));uv.Add(new Vector2(u*r.width/1.6f,traveled/1.8f));}
   }
   for(int i=0;i<path.Count-1;i++)for(int j=0;j<cols-1;j++){int a=i*cols+j,b=a+1,c=a+cols,d=c+1;ix.AddRange(new[]{a,b,c,b,d,c});}
   mesh.Clear();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
  }
  static void MoveWithTerrain(Transform t){if(!t)return;var p=t.position;float before=OldY(p.x,p.z);if(world.TryGround(p,out var hit)&&Mathf.Abs(p.y-before)<2.0f){float d=hit.point.y-before;if(Mathf.Abs(d)>.015f)t.position=p+Vector3.up*d;}}
  public static string RepairPortEntrance(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=Object.FindFirstObjectByType<MainlandWorld>();var f=GameObject.Find("Mainland_Port_to_City").GetComponent<MeshFilter>();var v=f.sharedMesh.vertices;var r=new Road{f=f,width=Vector2.Distance(new Vector2(v[0].x,v[0].z),new Vector2(v[6].x,v[6].z)),shape=Enumerable.Range(0,v.Length/7).Select(i=>f.transform.TransformPoint(v[i*7+3])).ToArray()};
   for(int end=24;end<Mathf.Min(r.shape.Length-1,70);end+=8){
    var replacement=CountryNetworkPass.FindLocalWalkablePath(world,r.shape[0],r.shape[end]);if(replacement==null)continue;var bridge=new List<Vector3>();if(!Segment(replacement.Last(),r.shape[end],bridge))continue;
    replacement.AddRange(bridge);for(int i=end+1;i<r.shape.Length;i++){if(world.TryGround(r.shape[i],out var h))replacement.Add(h.point);}
    Refit(r,replacement);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Port gate approach locally realigned around stone supports and gate piers; remainder retained.";
   }
   return "Port gate approach still unresolved";
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=Object.FindFirstObjectByType<MainlandWorld>();var mesh=world.ground.sharedMesh;old=mesh.vertices;if(old.Length!=NX*NZ)throw new System.Exception("Unexpected local terrain");
   var roads=GameObject.Find("Continuous overland paths").GetComponentsInChildren<MeshFilter>().Select(f=>{var a=f.sharedMesh.vertices;return new Road{f=f,width=Vector2.Distance(new Vector2(a[0].x,a[0].z),new Vector2(a[6].x,a[6].z)),shape=Enumerable.Range(0,a.Length/7).Select(i=>f.transform.TransformPoint(a[i*7+3])).ToArray()};}).ToArray();
   distances=new float[old.Length];var y=new float[old.Length];for(int i=0;i<old.Length;i++){distances[i]=Dist(old[i],roads);y[i]=old[i].y;}
   // Distribute steep triangles to adjacent terrain vertices while keeping every distant vertex unchanged.
   for(int pass=0;pass<70;pass++)for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){int i=z*NX+x;if(x+1<NX)Project(y,i,i+1,1);if(z+1<NZ)Project(y,i,i+NX,1);if(x+1<NX&&z+1<NZ){Project(y,i,i+NX+1,1.414214f);Project(y,i+1,i+NX,1.414214f);}}
   var v=(Vector3[])old.Clone();int changed=0;for(int i=0;i<v.Length;i++)if(Mathf.Abs(y[i]-v[i].y)>.0005f){v[i].y=y[i];changed++;}
   mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();world.ground.sharedMesh=null;world.ground.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
   var ecology=GameObject.Find("Ecology - pine hills and Mediterranean scrub");if(ecology)foreach(Transform child in ecology.transform)if(Dist(child.position,roads)<5.2f)MoveWithTerrain(child);
   var grass=GameObject.Find("Wild ground cover - varied hand-painted silhouettes");if(grass)foreach(var f in grass.GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;var a=m.vertices;bool dirty=false;for(int i=0;i<a.Length;i++){var p=f.transform.TransformPoint(a[i]);if(Dist(p,roads)>5.2f)continue;if(world.TryGround(p,out var h)){float d=h.point.y-OldY(p.x,p.z);if(Mathf.Abs(d)>.01f){a[i]+=Vector3.up*d;dirty=true;}}}if(dirty){m.vertices=a;m.RecalculateBounds();EditorUtility.SetDirty(m);}}
   var zone=Object.FindFirstObjectByType<ZoneBindings>();var markers=new[]{zone.arrival,zone.cityGate,zone.coastGate,zone.encounter,zone.coastalEncounter,zone.challengeRouteGate,zone.sanctuaryRouteGate,zone.challenge,zone.challengeExit,zone.sanctuary,zone.bossGate,zone.boss,world.harbor,world.city,world.shore,world.grove,world.cave,world.boss};foreach(var t in markers.Where(x=>x).Distinct())MoveWithTerrain(t);
   var log=new List<string>();
   foreach(var r in roads){
    if(!Ground(r.shape[0],out var first,false)){log.Add("Start unsafe: "+r.f.name);continue;}var path=new List<Vector3>{first};int failures=0;
    for(int i=0;i<r.shape.Length-1;){bool ok=false;int j;
     for(j=Mathf.Min(r.shape.Length-1,i+16);j>i;j--){if(Mathf.Sqrt(FlatSq(r.shape[i],r.shape[j]))>4.5f)continue;var tmp=new List<Vector3>();if(!Segment(path.Last(),r.shape[j],tmp))continue;path.AddRange(tmp);i=j;ok=true;break;}
     if(!ok){failures++;i++;if(world.TryGround(r.shape[i],out var h))path.Add(h.point);}
    }
    Refit(r,path);log.Add(r.f.name+": "+path.Count+" samples; "+failures+" unresolved physical segments");
   }
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return changed+" graded terrain vertices;\n"+string.Join("\n",log);
  }
 }
}
