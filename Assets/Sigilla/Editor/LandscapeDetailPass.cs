using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static partial class CoastSceneBuilder
 {
  static Material TM(string n,Color c){return M(n,c);}
  static void DetailHouse(Transform h){
   var prior=h.Find("Architectural details");if(prior)Object.DestroyImmediate(prior.gameObject);
   var p=Group("Architectural details",h).transform;
   bool ruined=h.name.Contains("Burned");
   var dark=TM("M_Ruins_window_shadow",new(.09f,.12f,.135f));var frame=TM("M_Ruins_wood_frame",new(.29f,.19f,.105f));var band=TM("M_Ruins_ochre_plaster",new(.68f,.47f,.25f));
   // Real recessed window apertures, rather than black rectangles painted over walls.
   foreach(int side in new[]{-1,1}){
    var old=h.Find(side<0?"West wall":"East wall");
    if(old && !(ruined&&side>0)){
      Object.DestroyImmediate(old.gameObject);float x=side*2.51f;float z=.12f;float bay=1.04f;
      B("Side masonry below window",h,new(x,.72f,z),new(.38f,1.04f,bay),plaster,true);
      B("Side masonry above window",h,new(x,2.52f,z),new(.38f,.76f,bay),plaster,true);
      B("Side wall flank",h,new(x,1.55f,-1.15f),new(.38f,2.7f,1.48f),plaster,true);
      B("Side wall flank",h,new(x,1.55f,1.27f),new(.38f,2.7f,1.26f),plaster,true);
      B("Deep recessed window",p,new(x-side*.085f,1.65f,z),new(.065f,.83f,.83f),dark);
      foreach(int s in new[]{-1,1})B("Window wooden upright",p,new(x+side*.17f,1.65f,z+s*.43f),new(.12f,.98f,.10f),frame);
      B("Cut stone sill",p,new(x+side*.16f,1.18f,z),new(.45f,.13f,1.06f),stone);
      B("Wooden lintel",p,new(x+side*.14f,2.12f,z),new(.22f,.13f,.98f),frame);
      if(!ruined)for(int j=0;j<3;j++)B("Wood window planks",p,new(x+side*.10f,1.66f,z-.29f+j*.14f),new(.09f,.79f,.13f),frame);
    }
    for(int i=0;i<5;i++)B("Exposed foundation block",p,new(side*2.58f,.33f,-1.58f+i*.79f),new(.19f,.36f,.75f),i%3==0?rockPale:stone);
    B("Lower painted plaster band",p,new(side*2.72f,.60f,0),new(.065f,.18f,3.8f),band);
   }
   for(int s=-1;s<=1;s+=2){
    B("Entrance timber jamb",p,new(s*.64f,1.31f,-1.97f),new(.14f,2.24f,.16f),frame);
    B("Entrance stone base",p,new(s*.80f,.37f,-1.94f),new(.38f,.34f,.20f),stone);
   }
   B("Doorway upper ornament",p,new(0,2.44f,-2.0f),new(1.43f,.15f,.24f),frame);
   if(!ruined){for(int j=0;j<6;j++)B("Closed timber door plank",p,new(-.50f+j*.19f,1.34f,-1.87f),new(.178f,2.16f,.12f),frame,j==2);S("Bronze door pull",PrimitiveType.Cylinder,p,new(.29f,1.36f,-1.96f),new(.09f,.035f,.09f),bronze,false,Quaternion.Euler(90,0,0));}
   else{B("Burnt beam remnant",p,new(1.69f,.28f,-.2f),new(2.6f,.19f,.25f),ash,false,Quaternion.Euler(0,47,10));}
   B("Ridge timber and cover",p,new(0,3.76f,0),new(.20f,.21f,4.3f),clay);
   for(int i=0;i<11;i++){float z=-1.98f+i*.39f;foreach(int s in new[]{-1,1}){if(ruined&&s==1)continue;B("Terracotta antefix",p,new(s*2.67f,2.75f,z),new(.15f,.19f,.19f),clay);}}
   // Foundation around the front, divided at the true doorway.
   for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)B("Front footing face",p,new(s*(.90f+i*.62f),.34f,-1.97f),new(.60f,.34f,.15f),i%2==0?rockPale:stone);
  }
  static Mesh Scrub(){
   var v=new List<Vector3>();var f=new List<int>();var rng=new System.Random(223);
   for(int i=0;i<36;i++){float a=(float)rng.NextDouble()*2*Mathf.PI;float r=(float)rng.NextDouble()*.40f;Vector3 at=new(Mathf.Cos(a)*r,.01f+(float)rng.NextDouble()*.30f,Mathf.Sin(a)*r);Vector3 d=new(Mathf.Cos(a),.25f,Mathf.Sin(a));Vector3 side=Vector3.Cross(d,Vector3.up).normalized;int n=v.Count;v.Add(at-d*.12f);v.Add(at+side*.07f);v.Add(at+d*.16f);v.Add(at-side*.07f);v.Add(at+Vector3.up*.04f);f.AddRange(new[]{n,n+4,n+1,n+1,n+4,n+2,n+2,n+4,n+3,n+3,n+4,n});}
   return SaveRegionMesh("Aegean_Scrub_leaf_clusters",v,f);
  }
  static void PlantMaterial(Material m){m.SetFloat("_Cull",0);m.SetFloat("_Smoothness",.09f);EditorUtility.SetDirty(m);}
  static void DetailTrees(Scene scene){
   var models=new[]{AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Models/Aegean_Olive_01.fbx"),AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Models/Aegean_Olive_02.fbx")};
   var bark=TM("Aegean_Olive_Bark",new(.30f,.27f,.22f));var leaf0=TM("Aegean_Leaf_Shadow",new(.20f,.30f,.14f));var leaf1=TM("Aegean_Leaf_Mid",new(.34f,.43f,.23f));var leaf2=TM("Aegean_Leaf_Silver",new(.51f,.57f,.34f));foreach(var m in new[]{leaf0,leaf1,leaf2})PlantMaterial(m);
   var matMap=new[]{bark,leaf0,leaf1,leaf2}.ToDictionary(x=>x.name);
   var treeRoots=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="Wind-shaped olive"||t.name=="Wind-bent olive tree").ToArray();
   int index=0;
   foreach(var root in treeRoots){
    if(!root)continue;var oldChildren=new List<GameObject>();foreach(Transform child in root)oldChildren.Add(child.gameObject);
    foreach(var child in oldChildren)Object.DestroyImmediate(child);
    var asset=models[(index++)%2];if(!asset)continue;var o=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);o.transform.SetParent(root,false);o.transform.localRotation=Quaternion.Euler(0,index*37,0);
    // Keep the intended size while correcting the island's non-uniform inherited world scale.
    float height=scene.name=="Haven"?4.7f:3.3f+.35f*(index%3);
    var rs=o.GetComponentsInChildren<Renderer>();Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);float scalar=height/Mathf.Max(.01f,b.size.y);o.transform.localScale*=scalar;
    foreach(var rr in rs){var mm=rr.sharedMaterials;for(int i=0;i<mm.Length;i++)if(mm[i]&&matMap.TryGetValue(mm[i].name,out var m))mm[i]=m;rr.sharedMaterials=mm;}
   }
   var scrub=Scrub();
   foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
    if(mf.name=="Thyme and lentisk on slope"||mf.name=="Lentisk shrub"||mf.name=="Low thyme scrub"){
      mf.sharedMesh=scrub;mf.GetComponent<Renderer>().sharedMaterial=(mf.GetInstanceID()%2==0?leaf0:leaf1);
      // Old sphere was half as tall as the foliage. Restore plausible height without moving the base.
      var s=mf.transform.localScale;s.y=Mathf.Max(s.y,s.x*.80f);mf.transform.localScale=s;
    }
   }
  }
  static void TerrainMaterials(){
   var ground=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Textures/CC0/dry_ground_rocks_Diffuse.jpg");var forest=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Textures/CC0/forest_ground_04_Diffuse.jpg");
   foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Art+"Materials"})){
     var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(m&&m.shader.name=="Sigilla/Aegean Terrain"){m.SetTexture("_GroundTex",ground);m.SetTexture("_ForestTex",forest);EditorUtility.SetDirty(m);}
   }
  }
  [MenuItem("Sigilla Tartari/Architectural and vegetation finish")]
  public static string ApplyDetails(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var active=SceneManager.GetActiveScene().path;
   // Load existing material assets; never reset the artist's tuned textures.
   stone=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Coast_limestone.mat");plaster=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Coast_plaster.mat");clay=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Coast_terracotta.mat");wood=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Coast_wood.mat");bronze=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Coast_bronze.mat");rockPale=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Ruins_pale_limestone.mat");ash=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Harbor_scorched_cloth.mat");
   TerrainMaterials();
   foreach(var s in EditorBuildSettings.scenes){
     if(!s.enabled)continue;var scene=EditorSceneManager.OpenScene(s.path);
     var houses=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="Burned fisher house"||t.name=="Limestone house").ToArray();
     foreach(var h in houses)DetailHouse(h);
     DetailTrees(scene);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(active);return "Recessed windows, masonry, doors, roof details and authored olive trees applied.";
  }
 }
}
