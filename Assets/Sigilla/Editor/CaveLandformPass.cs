using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Terrain-scale grotto with natural hillside, entrances and camera cutaway.</summary>
 public static class CaveLandformPass {
 const string Art="Assets/Sigilla/Art/";
 static Vector3 center;
 static float FlatDistance(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return Mathf.Sqrt(x*x+z*z);}
 static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
 static List<Vector3> road=new();static MainlandWorld world;
 static float Delta(Vector3 p){
  var d=p-center;float r=Mathf.Sqrt(d.x*d.x+(d.z*.92f)*(d.z*.92f));if(r<13.8f||r>27)return 0;
  float nearest=100;foreach(var q in road)nearest=Mathf.Min(nearest,FlatDistance(p,q));float corridor=Smooth(2.3f,5.6f,nearest);
  float a=Mathf.Atan2(d.z,d.x);
  float shape=4.8f+1.15f*Mathf.Sin(a*2.7f)+.55f*Mathf.Cos(a*5.2f);
  return shape*Smooth(13.8f,18.3f,r)*(1-Smooth(21.3f,27,r))*corridor;
 }
 static Mesh Save(string name,Mesh mesh){string p=Art+"Models/"+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(previous){EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);return previous;}AssetDatabase.CreateAsset(mesh,p);return mesh;}
 public static string Build(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=Object.FindFirstObjectByType<MainlandWorld>();center=world.cave.position;road.Clear();
  foreach(var mf in GameObject.Find("Continuous overland paths").GetComponentsInChildren<MeshFilter>()){var v=mf.sharedMesh.vertices;for(int i=3;i<v.Length;i+=21){var p=mf.transform.TransformPoint(v[i]);if(FlatDistance(p,center)<32)road.Add(p);}}
  var country=Object.FindFirstObjectByType<CountryMap>();if(country)foreach(var r in country.routes){if(r.bySea)continue;foreach(var p in r.centerline)if(FlatDistance(p,center)<32)road.Add(p);}
  var original=GameObject.Find("Grotto - unified rock massif and cutaway");if(original)throw new System.InvalidOperationException("Grotto already applied; reconstruct local terrain first if rebuilding.");
  var mesh=world.ground.sharedMesh;var vtx=mesh.vertices;int changed=0;for(int i=0;i<vtx.Length;i++){float dy=Delta(vtx[i]);if(dy>.001f){var p=vtx[i];p.y+=dy;vtx[i]=p;changed++;}}
  mesh.vertices=vtx;mesh.RecalculateNormals();mesh.RecalculateBounds();world.ground.sharedMesh=null;world.ground.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
  // Raise terrain-rooted vegetation with its ground, without changing its models.
  var ecology=GameObject.Find("Ecology - pine hills and Mediterranean scrub");if(ecology)foreach(Transform child in ecology.transform){var p=child.position;float dy=Delta(p);if(dy>.001f)child.position=p+Vector3.up*dy;}
  var grass=GameObject.Find("Wild ground cover - varied hand-painted silhouettes");if(grass)foreach(var f in grass.GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;var v=m.vertices;bool dirty=false;for(int i=0;i<v.Length;i++){float dy=Delta(f.transform.TransformPoint(v[i]));if(dy>.001f){v[i]+=Vector3.up*dy;dirty=true;}}if(dirty){m.vertices=v;m.RecalculateBounds();EditorUtility.SetDirty(m);}}
  var root=new GameObject("Grotto - unified rock massif and cutaway");var roof=new GameObject("Actual cavern ceiling");roof.transform.SetParent(root.transform,false);
  const int N=64,R=10;var verts=new List<Vector3>();var indices=new List<int>();var color=new List<Color>();float baseY=center.y;
  for(int shell=0;shell<2;shell++)for(int j=0;j<=R;j++){float f=j/(float)R;for(int i=0;i<N;i++){
   float a=2*Mathf.PI*i/N;float rough=1+.045f*Mathf.Sin(a*5)+.035f*Mathf.Cos(a*9);float radius=18.4f*f*rough;
   var p=new Vector3(center.x+Mathf.Cos(a)*radius,0,center.z+Mathf.Sin(a)*radius/ .92f);float roofY=baseY+4.65f+3.1f*(1-f*f)+.25f*Mathf.Sin(a*4+f*10)*f;
   if(f>.72f&&world.TryGround(p,out var h)){float touch=h.point.y+.35f;roofY=Mathf.Lerp(roofY,Mathf.Max(baseY+4.45f,touch),Smooth(.72f,1,f));}
   if(shell==1)roofY-=.55f;verts.Add(new Vector3(p.x,roofY,p.z));color.Add(new Color(.12f,.1f,.07f));
  }}
  int layer=(R+1)*N;
  for(int shell=0;shell<2;shell++)for(int j=0;j<R;j++)for(int i=0;i<N;i++){int a=shell*layer+j*N+i,b=shell*layer+j*N+(i+1)%N,c=a+N,d=b+N;indices.AddRange(shell==0?new[]{a,b,c,b,d,c}:new[]{a,c,b,b,c,d});}
  for(int i=0;i<N;i++){int a=R*N+i,b=R*N+(i+1)%N,c=layer+a,d=layer+b;indices.AddRange(new[]{a,c,b,b,c,d});}
  var rock=new Mesh{name="Cavern geological ceiling",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};rock.SetVertices(verts);rock.SetTriangles(indices,0);rock.RecalculateNormals();rock.RecalculateBounds();var mroof=Save("Cavern_Geological_Ceiling",rock);roof.AddComponent<MeshFilter>().sharedMesh=mroof;var rr=roof.AddComponent<MeshRenderer>();rr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Illustrated_Cave_Bedrock.mat");roof.AddComponent<MeshCollider>().sharedMesh=mroof;
  var cut=root.AddComponent<CaveCutaway>();cut.chamber=center;cut.roof=rr;cut.hideRadius=23;cut.showRadius=27;
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return $"Grotto terrain joined to surrounding hills: {changed} terrain vertices, both existing entrances retained, actual rock canopy with camera cutaway.";
 }
 }
}
