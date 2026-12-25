using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Arrange existing botanical assets as geographically motivated groves, not new model creation.</summary>
 public static class LandscapeEcologyPass {
  const string Art="Assets/Sigilla/Art/";
  static System.Random rng;static MeshCollider ground;static Transform root;
  static List<Vector3> roads=new(),occupied=new();static readonly Collider[] hits=new Collider[20];static GameObject[] pines,olives,scrub;
  static float G(float x,float z,float cx,float cz,float sx,float sz)=>Mathf.Exp(-((x-cx)*(x-cx)/(sx*sx)+(z-cz)*(z-cz)/(sz*sz)));
  static float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
  static float FlatSq(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
  static float Dist(Vector3 p,List<Vector3> points){float d=999999;foreach(var q in points)d=Mathf.Min(d,FlatSq(p,q));return Mathf.Sqrt(d);}
  static GameObject[] Load(string name,int count){return Enumerable.Range(1,count).Select(i=>AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Models/"+name+"_0"+i+".fbx")).Where(o=>o).ToArray();}
  static GameObject Pick(GameObject[] arr)=>arr[rng.Next(arr.Length)];
  static Vector3 Scatter(float cx,float cz,float sx,float sz){float a=R(0,2*Mathf.PI),r=Mathf.Sqrt(R(0,1));return new Vector3(cx+Mathf.Cos(a)*sx*r,0,cz+Mathf.Sin(a)*sz*r);}
  static bool HavenClear(Vector3 p){
   float x=p.x,z=p.z;bool temple=Mathf.Abs(x)<12&&z>-15&&z<21;bool west=Mathf.Abs(x+22)<9&&Mathf.Abs(z+5)<8;bool east=Mathf.Abs(x-22)<10&&Mathf.Abs(z+5)<8;
   bool priest=Mathf.Abs(x+15)<7&&Mathf.Abs(z-17)<7;bool store=Mathf.Abs(x-30)<8&&Mathf.Abs(z-17)<7;
   return !temple&&!west&&!east&&!priest&&!store&&!(Mathf.Abs(x)<9&&z<-13);
  }
  static bool Place(Vector3 q,bool tree,bool haven,List<Vector3> arenas,out Vector3 p){
   p=default;if(!ground.Raycast(new Ray(q+Vector3.up*50,Vector3.down),out var h,120)||h.point.y<(haven?1.5f:.65f)||h.normal.y<(tree?.69f:.62f))return false;p=h.point;
   if(haven&&(p.y>23||!HavenClear(p)))return false;if(!haven&&Dist(p,arenas)<(tree?17.5f:13.8f))return false;
   if(Dist(p,roads)<(tree?3.5f:2.0f)||Dist(p,occupied)<(tree?3.45f:1.55f))return false;
   int count=Physics.OverlapSphereNonAlloc(p+Vector3.up*.7f,tree?.35f:.23f,hits,~0,QueryTriggerInteraction.Ignore);for(int i=0;i<count;i++)if(hits[i]&&hits[i]!=ground&&!(hits[i] is CharacterController))return false;
   return true;
  }
  static void Spawn(GameObject prefab,Vector3 p,bool tree,float scale){
   var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);o.name="Landscape grove - "+prefab.name;o.transform.position=p;o.transform.rotation=Quaternion.Euler(0,R(0,360),0)*prefab.transform.localRotation;o.transform.localScale=prefab.transform.localScale*scale;
   foreach(var rr in o.GetComponentsInChildren<Renderer>()){var a=rr.sharedMaterials;for(int i=0;i<a.Length;i++){var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+a[i].name+".mat");if(m)a[i]=m;}rr.sharedMaterials=a;}
   if(tree){var wind=o.AddComponent<TreeWind>();wind.amplitude=R(.42f,.85f);var c=o.AddComponent<CapsuleCollider>();c.center=new Vector3(0,.82f,0);c.height=1.64f;c.radius=.20f;var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.008f,o.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();occupied.Add(p);}
  }
  static void Begin(bool haven){
   rng=new System.Random(haven?62281:48103);roads.Clear();occupied.Clear();var prior=GameObject.Find("Terrain ecology - geographic groves");if(prior)Object.DestroyImmediate(prior);root=new GameObject("Terrain ecology - geographic groves").transform;
   pines=Load("Aegean_StonePine",4);olives=Load("Aegean_Olive",2);scrub=Load("Aegean_Scrub",3);
   foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
    if(tr.name=="Wind-shaped olive"||tr.name=="Wind-bent olive tree"||tr.name=="Olive grove expansion"||tr.name=="Sacred cypress"||tr.name.StartsWith("Aegean_StonePine")||tr.name.StartsWith("Aegean_Olive"))occupied.Add(tr.position);
   if(haven){foreach(var n in new[]{"Haven_Market_lane","Haven_Smithy_lane","Haven_Priest_lane","Haven_Store_lane","Winding footpath to landing"}){var g=GameObject.Find(n);if(!g)continue;var f=g.GetComponent<MeshFilter>();var v=f.sharedMesh.vertices;for(int i=5;i<v.Length;i+=33)roads.Add(f.transform.TransformPoint(v[i]));}}
   else {var rr=GameObject.Find("Continuous overland paths");foreach(var f in rr.GetComponentsInChildren<MeshFilter>()){var v=f.sharedMesh.vertices;for(int i=3;i<v.Length;i+=21)roads.Add(f.transform.TransformPoint(v[i]));}var c=Object.FindFirstObjectByType<CountryMap>();if(c)foreach(var r in c.routes)if(!r.bySea)foreach(var p in r.centerline)if(p.x>-100&&p.x<100&&p.z>-75&&p.z<195)roads.Add(p);}
  }
  public static string ApplyHaven(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");ground=GameObject.Find("Continuous sculpted limestone massif").GetComponent<MeshCollider>();Begin(true);var arenas=new List<Vector3>();int trees=0,shrubs=0;
   // Groves on the sheltered slopes; bare high rocky crests and ceremonial clearing intentionally remain open.
   var clusters=new[]{(-35f,13f,15f,11f,9,false),(31f,23f,15f,10f,9,false),(-57f,21f,13f,10f,7,false),(53f,19f,12f,9f,6,false),(-32f,-7f,11f,10f,5,false),(32f,-5f,11f,9f,5,false)};
   foreach(var g in clusters){int n=0;for(int i=0;i<g.Item5*30&&n<g.Item5;i++){if(!Place(Scatter(g.Item1,g.Item2,g.Item3,g.Item4),true,true,arenas,out var p))continue;Spawn(Pick(g.Item6?pines:olives),p,true,R(.68f,1.08f));n++;trees++;}}
   for(int i=0;i<1700&&shrubs<160;i++){var q=new Vector3(R(-130,157),0,R(-32,62));if(!Place(q,false,true,arenas,out var p))continue;float clump=G(p.x,p.z,-35,7,24,30)+G(p.x,p.z,34,11,22,28)+.4f*G(p.x,p.z,-76,22,36,13)+.4f*G(p.x,p.z,105,19,30,11);if(R(0,1)>.26f+clump*.38f)continue;Spawn(Pick(scrub),p,false,R(.65f,1.14f));occupied.Add(p);shrubs++;}
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"Haven: {trees} additional established trees in distinct natural groves and {shrubs} small scrub clusters, reusing existing botanical variants. Paths and settlement protected.";
  }
  public static string ApplyMainland(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");var world=Object.FindFirstObjectByType<MainlandWorld>();ground=world.ground;Begin(false);
   var arenas=new List<Vector3>{world.harbor.position,world.city.position,world.shore.position,world.grove.position,world.cave.position,world.boss.position};int trees=0,shrubs=0;
   // Sheltered inland valleys and established pine stands form several substantial canopies, not a grid of lone trees.
   var clusters=new[]{(-62f,70f,15f,26f,45),(37f,82f,22f,24f,48),(-62f,137f,21f,19f,37),(50f,131f,20f,23f,43),(-24f,118f,20f,17f,29),(25f,167f,21f,16f,29),(56f,29f,17f,21f,25),(-59f,21f,16f,17f,18)};
   foreach(var g in clusters){int n=0;for(int i=0;i<g.Item5*28&&n<g.Item5;i++){if(!Place(Scatter(g.Item1,g.Item2,g.Item3,g.Item4),true,false,arenas,out var p))continue;Spawn(Pick(p.y>3.7f?pines:olives),p,true,R(.74f,1.20f));n++;trees++;}}
   for(int i=0;i<2300&&shrubs<210;i++){var q=new Vector3(R(-80,80),0,R(-50,178));if(!Place(q,false,false,arenas,out var p))continue;if(R(0,1)>.63f)continue;Spawn(Pick(scrub),p,false,R(.63f,1.15f));occupied.Add(p);shrubs++;}
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"Mainland: {trees} additional clustered mature trees and {shrubs} scrub clusters, with all authored route corridors and combat spaces protected.";
  }
 }
}
