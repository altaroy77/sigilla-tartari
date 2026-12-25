using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Grade the approved expedition roads as narrow cut-and-fill footways, not flattened scenery.</summary>
 public static class LocalRoadGradePass {
  const string ScenePath="Assets/Sigilla/Scenes/Mainland.unity";
  class Profile { public string name;public MeshFilter filter;public Vector3[] samples;public float[] s,y;public bool needsGrade;}
  static MainlandWorld world;static Vector3[] old;
  static float OldY(float x,float z){
   float a=Mathf.Clamp(x+95,0,190),b=Mathf.Clamp(z+70,0,260);
   int i=Mathf.Min((int)a,189),j=Mathf.Min((int)b,259);float u=a-i,v=b-j;
   int k=j*191+i;return Mathf.Lerp(Mathf.Lerp(old[k].y,old[k+1].y,u),Mathf.Lerp(old[k+191].y,old[k+192].y,u),v);
  }
  static float FlatSq(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
  static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  static float Near(Profile p,Vector3 v,out float height){
   float best=float.MaxValue;height=0;for(int i=1;i<p.samples.Length;i++){
    var a=p.samples[i-1];var b=p.samples[i];var d=b-a;d.y=0;var r=v-a;r.y=0;float t=d.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector3.Dot(r,d)/d.sqrMagnitude);
    var q=a+d*t;float ds=FlatSq(v,q);if(ds<best){best=ds;height=Mathf.Lerp(p.y[i-1],p.y[i],t);}
   }return Mathf.Sqrt(best);
  }
  static Profile From(MeshFilter f){
   var v=f.sharedMesh.vertices;var p=new Profile{name=f.name,filter=f,samples=new Vector3[v.Length/7],s=new float[v.Length/7],y=new float[v.Length/7]};
   for(int i=0;i<p.samples.Length;i++){var q=f.transform.TransformPoint(v[i*7+3]);if(world.TryGround(q,out var hit))q=hit.point;p.samples[i]=q;p.y[i]=q.y;if(i>0)p.s[i]=p.s[i-1]+Mathf.Sqrt(FlatSq(p.samples[i-1],q));}
   return p;
  }
  static void GradeProfile(Profile p,float radius=3.1f){
   var smooth=new float[p.y.Length];for(int i=0;i<p.y.Length;i++){
    float sum=0,w=0;for(int j=0;j<p.y.Length;j++){float d=Mathf.Abs(p.s[j]-p.s[i]);if(d>radius)continue;float k=Mathf.Exp(-d*d/(radius*radius*.32f));sum+=p.y[j]*k;w+=k;}
    float fade=Smooth(0,3.8f,Mathf.Min(p.s[i],p.s.Last()-p.s[i]));
    smooth[i]=Mathf.Lerp(p.y[i],sum/Mathf.Max(.001f,w),fade);
   }
   // A narrow longitudinal grade, with endpoints retained where practical.
   const float maxGrade=.48f;for(int pass=0;pass<4;pass++){
    for(int i=1;i<smooth.Length;i++){float d=(p.s[i]-p.s[i-1])*maxGrade;smooth[i]=Mathf.Clamp(smooth[i],smooth[i-1]-d,smooth[i-1]+d);}
    smooth[smooth.Length-1]=p.y.Last();
    for(int i=smooth.Length-2;i>=0;i--){float d=(p.s[i+1]-p.s[i])*maxGrade;smooth[i]=Mathf.Clamp(smooth[i],smooth[i+1]-d,smooth[i+1]+d);}
    smooth[0]=p.y[0];
   }
   p.y=smooth;
  }
  static void RefitRoad(Profile p){var mesh=p.filter.sharedMesh;var v=mesh.vertices;for(int i=0;i<v.Length;i++){var q=p.filter.transform.TransformPoint(v[i]);if(world.TryGround(q,out var hit))v[i]=p.filter.transform.InverseTransformPoint(hit.point+Vector3.up*.055f);}mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);}
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene(ScenePath);world=Object.FindFirstObjectByType<MainlandWorld>();var mesh=world.ground.sharedMesh;old=mesh.vertices;
   if(old.Length!=191*261)throw new System.InvalidOperationException("Unexpected local terrain grid");
   var root=GameObject.Find("Continuous overland paths");var roads=root.GetComponentsInChildren<MeshFilter>().Select(From).ToArray();
   var targets=new HashSet<string>{"Mainland_Port_to_Shore","Mainland_Shore_to_Crossroads","Mainland_Crossroad_to_Cave"};
   foreach(var p in roads){p.needsGrade=targets.Contains(p.name);if(p.needsGrade)GradeProfile(p);}
   var grade=roads.Where(p=>p.needsGrade).ToArray();var verts=(Vector3[])old.Clone();int changed=0;
   // At the three approved paths, the center of the corridor follows a controlled grade.
   for(int i=0;i<verts.Length;i++){var p=verts[i];float nearest=999,target=p.y,weighted=0,ws=0;
    foreach(var r in grade){float d=Near(r,p,out var h);if(d>6.1f)continue;float weight=1/Mathf.Pow(.45f+d,3);weighted+=h*weight;ws+=weight;if(d<nearest){nearest=d;target=h;}}
    if(nearest>=6.1f)continue;target=weighted/Mathf.Max(ws,.000001f);
    // Keep the walkable cross-section broad enough for the controller; blend back to the existing hill beyond it.
    float influence=1-Smooth(1.75f,6.1f,nearest);float y=Mathf.Lerp(p.y,target,influence);if(Mathf.Abs(y-p.y)<.001f)continue;
    p.y=y;verts[i]=p;changed++;
   }
   mesh.vertices=verts;mesh.RecalculateNormals();mesh.RecalculateBounds();world.ground.sharedMesh=null;world.ground.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
   // Only terrain-rooted vegetation is moved; authored buildings and other models are left unchanged.
   var ecology=GameObject.Find("Ecology - pine hills and Mediterranean scrub");
   if(ecology)foreach(Transform child in ecology.transform){var q=child.position;if(grade.Any(r=>Near(r,q,out _)<6.4f)&&world.TryGround(q,out var h)){float dy=h.point.y-OldY(q.x,q.z);if(Mathf.Abs(dy)>.001f)child.position=q+Vector3.up*dy;}}
   var grass=GameObject.Find("Wild ground cover - varied hand-painted silhouettes");if(grass)foreach(var f in grass.GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;var v=m.vertices;bool dirty=false;for(int i=0;i<v.Length;i++){var q=f.transform.TransformPoint(v[i]);if(world.TryGround(q,out var h)){float dy=h.point.y-OldY(q.x,q.z);if(Mathf.Abs(dy)>.015f&&grade.Any(p=>Near(p,q,out _)<6.4f)){v[i]+=Vector3.up*dy;dirty=true;}}}if(dirty){m.vertices=v;m.RecalculateBounds();EditorUtility.SetDirty(m);}}
   foreach(var p in roads)RefitRoad(p);
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   return $"{changed} terrain vertices adapted only near the three approved road corridors; all nine paved meshes fitted to the resulting landform.";
  }
 }
}
