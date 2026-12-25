using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Refine the landform itself; buildings, boat, animations and existing routes are not authored here.</summary>
 public static class HavenLandscapeRefinementPass {
  static float G(float x,float z,float cx,float cz,float sx,float sz)=>Mathf.Exp(-((x-cx)*(x-cx)/(sx*sx)+(z-cz)*(z-cz)/(sz*sz)));
  static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  static float DistSegment(Vector2 p,Vector2 a,Vector2 b){var d=b-a;float t=d.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);return Vector2.Distance(p,a+d*t);}
  static float RectDistance(float x,float z,float cx,float cz,float rx,float rz)=>Mathf.Max(Mathf.Abs(x-cx)-rx,Mathf.Abs(z-cz)-rz);
  static List<Vector2[]> roads=new();
  static float RoadDist(float x,float z){var p=new Vector2(x,z);float d=999;foreach(var route in roads)for(int j=0;j<route.Length-1;j+=4)d=Mathf.Min(d,DistSegment(p,route[j],route[Mathf.Min(j+4,route.Length-1)]));return d;}
  static float Protect(float x,float z){
   float p=RectDistance(x,z,0,3.2f,11,16);p=Mathf.Min(p,RectDistance(x,z,-22,-5,8,7));p=Mathf.Min(p,RectDistance(x,z,22,-5,9,7));p=Mathf.Min(p,RectDistance(x,z,-15,17,6.6f,6.6f));p=Mathf.Min(p,RectDistance(x,z,30,17,7,7));p=Mathf.Min(p,RectDistance(x,z,0,-24,8,12));
   return S(0,7,p)*S(3.0f,9.0f,RoadDist(x,z));
  }
  static float Shape(float x,float z,float y){
   // A narrow northern limestone spine with irregular crests and a real saddle between them.
   float ridge=10.4f*G(x,z,-24,41,17,9.5f)+12.6f*G(x,z,25,43,15,12)+5.0f*G(x,z,-4,45,17,6.6f);
   float west=5.8f*G(x,z,-47,16,10,19),east=5.4f*G(x,z,47,19,9,17);
   float valleys=2.1f*G(x,z,-6,32,5.5f,14)+2.0f*G(x,z,11,24,7,13);
   float a=Mathf.Atan2((z-9)/51f,x/61f);float b=1+.09f*Mathf.Sin(3*a+.9f)+.06f*Mathf.Cos(5*a-.7f)+.03f*Mathf.Sin(11*a);
   float r=Mathf.Sqrt(x*x/(61*61)+(z-9)*(z-9)/(51*51))/b;
   // Raise shelves inland from the actual shoreline. Keep the waterline and bay untouched.
   float cliff=(S(.78f,.87f,r)*(1-S(.92f,.985f,r)))*(2.1f+.8f*Mathf.Cos(a*3+1));
   float exposed=(S(4,12,y+ridge*.6f));float folds=exposed*(Mathf.Sin((x+.38f*z)*.43f+Mathf.Sin(z*.19f)*1.6f)*.48f+Mathf.Sin((x-.27f*z)*.81f)*.16f);
   float d=(ridge+west+east-valleys+cliff+folds)*S(.65f,3.2f,y)*Protect(x,z);
   return y+d;
  }
  static float Habitat(float x,float z,float y,float slope){
   // Aegean scrub, olive groves and more sheltered northern slopes; avoid bright blotches.
   float lowland= S(.45f,3.1f,y)*(1-S(19,28,y));
   float sheltered=S(13,40,z)*.25f;float west=.42f*G(x,z,-34,11,21,20);float east=.42f*G(x,z,33,13,16,18);
   float terraces=G(x,z,0,-7,31,16)*.16f;
   return Mathf.Clamp01((.27f+sheltered+west+east+terraces)*lowland*(1-S(.30f,.82f,slope))*S(.25f,3.2f,RoadDist(x,z)));
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var terrain=GameObject.Find("Continuous sculpted limestone massif");var collider=terrain.GetComponent<MeshCollider>();var mesh=collider.sharedMesh;var v=mesh.vertices;var original=(Vector3[])v.Clone();
   roads.Clear();foreach(var n in new[]{"Haven_Market_lane","Haven_Smithy_lane","Haven_Priest_lane","Haven_Store_lane","Winding footpath to landing"}){var g=GameObject.Find(n);if(!g)continue;var m=g.GetComponent<MeshFilter>().sharedMesh;var a=m.vertices;roads.Add(Enumerable.Range(0,a.Length/11).Select(i=>{var p=g.transform.TransformPoint(a[i*11+5]);return new Vector2(p.x,p.z);}).ToArray());}
   int modified=0;float max=0;for(int i=0;i<v.Length;i++){var p=terrain.transform.TransformPoint(v[i]);float y=Shape(p.x,p.z,p.y);if(Mathf.Abs(y-p.y)>.001f){p.y=y;v[i]=terrain.transform.InverseTransformPoint(p);modified++;}max=Mathf.Max(max,y);}
   mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();var normals=mesh.normals;var colors=new Color[v.Length];for(int i=0;i<v.Length;i++){var p=terrain.transform.TransformPoint(v[i]);float slope=1-Mathf.Clamp01(terrain.transform.TransformDirection(normals[i]).y);float grass=Habitat(p.x,p.z,p.y,slope);colors[i]=new Color(0,grass,1,Mathf.Clamp01(.43f+.35f*S(5,40,p.z)));}mesh.colors=colors;
   collider.sharedMesh=null;collider.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
   // Relocate only pre-existing botanical roots to their newly shaped ground.
   var trees=Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(t=>t.name=="Wind-shaped olive"||t.name=="Wind-bent olive tree"||t.name=="Olive grove expansion"||t.name=="Sacred cypress"||t.name=="Thyme and lentisk on slope"||t.name.StartsWith("Landscape grove -")).ToArray();
   foreach(var t in trees){var p=t.position;if(collider.Raycast(new Ray(p+Vector3.up*40,Vector3.down),out var hit,100))t.position=new Vector3(p.x,hit.point.y,p.z);}
   // Conform the existing ground-cover mesh without making new foliage models.
   var grassObj=GameObject.Find("Hand-painted grasses and herbs");if(grassObj){var f=grassObj.GetComponent<MeshFilter>();if(f){var gm=f.sharedMesh;var a=gm.vertices;const int NX=137,NZ=126;
     float OldY(Vector3 q){float x=Mathf.Clamp(q.x+68,0,NX-1),z=Mathf.Clamp(q.z+48,0,NZ-1);int ix=Mathf.Min((int)x,NX-2),iz=Mathf.Min((int)z,NZ-2);float u=x-ix,fz=z-iz;int k=iz*NX+ix;float a0=terrain.transform.TransformPoint(original[k]).y,b0=terrain.transform.TransformPoint(original[k+1]).y,c0=terrain.transform.TransformPoint(original[k+NX]).y,d0=terrain.transform.TransformPoint(original[k+NX+1]).y;return u+fz<=1?a0+u*(b0-a0)+fz*(c0-a0):d0+(1-u)*(c0-d0)+(1-fz)*(b0-d0);}
     if(original.Length==NX*NZ){for(int i=0;i<a.Length;i++){var q=f.transform.TransformPoint(a[i]);float old=OldY(q);if(collider.Raycast(new Ray(q+Vector3.up*40,Vector3.down),out var hit,100))a[i]=f.transform.InverseTransformPoint(q+Vector3.up*(hit.point.y-old));}gm.vertices=a;gm.RecalculateBounds();EditorUtility.SetDirty(gm);}
   }}
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"Haven: {modified} terrain vertices refined; {max:F1}m highest crest, northern ridge, layered cliff shelves and natural olive habitats; temple, roads and pier protected.";
  }
 }
}
