using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Naturalize the existing expedition's ground cover and trail surfaces without changing its geographic geometry or gameplay.</summary>
 public static class MainlandNaturalDetailPass {
  const string Art="Assets/Sigilla/Art/",Dir=Art+"Materials/Realistic/";
  static float FlatSq(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
  static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  // CountryTerrainPass shares exact boundary positions with the local grid, but painted these meshes
  // separately. Match that boundary's pigment and normals, with a smooth interior transition.
  static int BlendCountryBoundary(MainlandWorld world){
   var m=world.ground.sharedMesh;var v=m.vertices;var c=m.colors;var n=m.normals;
   if(v.Length!=191*261)throw new System.Exception("Unexpected Messenian terrain grid");
   var boundary=new Dictionary<Vector2Int,(Color pigment,Vector3 normal)>();
   foreach(var tile in world.countryTerrain){
    if(!tile)continue;var b=tile.bounds;
    if(b.max.x<-95.1f||b.min.x>95.1f||b.max.z<-70.1f||b.min.z>190.1f)continue;
    var tm=tile.sharedMesh;var tv=tm.vertices;var tc=tm.colors;var tn=tm.normals;
    for(int i=0;i<tv.Length;i++){
     var p=tile.transform.TransformPoint(tv[i]);int x=Mathf.RoundToInt(p.x),z=Mathf.RoundToInt(p.z);
     if(Mathf.Abs(p.x-x)>.001f||Mathf.Abs(p.z-z)>.001f||x<-95||x>95||z<-70||z>190)continue;
     if(x!=-95&&x!=95&&z!=-70&&z!=190)continue;
     boundary[new Vector2Int(x,z)]=(tc[i],tile.transform.TransformDirection(tn[i]).normalized);
    }
   }
   int changed=0,exact=0;
   for(int i=0;i<v.Length;i++){
    var p=v[i];int x=Mathf.RoundToInt(p.x),z=Mathf.RoundToInt(p.z);
    int left=x+95,right=95-x,bottom=z+70,top=190-z;
    int d=Mathf.Min(Mathf.Min(left,right),Mathf.Min(bottom,top));if(d>32)continue;
    var edge=d==left?new Vector2Int(-95,z):d==right?new Vector2Int(95,z):d==bottom?new Vector2Int(x,-70):new Vector2Int(x,190);
    if(!boundary.TryGetValue(edge,out var target))continue;
    float blend=1-S(0,32,d);
    // Low-frequency biome continuity, while keeping carved cave pigment and actual coast elevation.
    c[i].g=Mathf.Lerp(c[i].g,target.pigment.g,blend);c[i].a=Mathf.Lerp(c[i].a,target.pigment.a,blend);
    if(d==0){n[i]=target.normal;exact++;}else if(d<5)n[i]=Vector3.Lerp(n[i],target.normal,(1-S(0,5,d))*.45f).normalized;
    changed++;
   }
   m.colors=c;m.normals=n;EditorUtility.SetDirty(m);
   if(exact<700)throw new System.Exception("Incomplete country boundary: "+exact);
   return changed;
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");
   var world=Object.FindFirstObjectByType<MainlandWorld>();
   int blendCount=BlendCountryBoundary(world);var roadRoot=GameObject.Find("Continuous overland paths");
   var roads=roadRoot.GetComponentsInChildren<MeshFilter>();
   var roadPoints=roads.SelectMany(f=>f.sharedMesh.vertices.Where((v,i)=>i%7==3).Select(v=>f.transform.TransformPoint(v))).ToArray();
   int restored=0, moved=0;float smallest=float.MaxValue,largest=0;
   // Scrub FBXs have an imported centimetre-to-metre root conversion; the tree FBXs store it on child meshes.
   foreach(string rootName in new[]{"Ecology - pine hills and Mediterranean scrub","Terrain ecology - geographic groves"}){
    var root=GameObject.Find(rootName);foreach(Transform child in root.transform){
     var name=child.name.Replace("Landscape grove - ","");if(!name.StartsWith("Aegean_Scrub_"))continue;
     var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Models/"+name+".fbx");if(!prefab)throw new System.Exception("Missing scrub "+name);
     if(child.localScale.x<5){float scale=child.localScale.x;child.localRotation=child.localRotation*prefab.transform.localRotation;child.localScale=prefab.transform.localScale*scale;restored++;}
     var p=child.position;
     if(world.TryGround(p,out var hit)){
      child.position=hit.point; if(Mathf.Abs(p.y-hit.point.y)>.03f)moved++;
     }
     var rr=child.GetComponentInChildren<Renderer>();float size=Mathf.Max(rr.bounds.size.x,rr.bounds.size.z);
     float clearance=Mathf.Sqrt(roadPoints.Min(q=>FlatSq(q,p)));
     // Keep the new visible leaves outside the established road surface.
     float permitted=Mathf.Max(.20f,2*(clearance-1.10f));
     if(size>permitted){child.localScale*=permitted/size;size=permitted;}
     smallest=Mathf.Min(smallest,size);largest=Mathf.Max(largest,size);
    }
   }
   var foliage=Shader.Find("Sigilla/Realistic Foliage");var mats=new Dictionary<Material,Material>();
   foreach(var rr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
    var a=rr.sharedMaterials;bool change=false;
    for(int i=0;i<a.Length;i++){var old=a[i];if(!old||old.shader.name!="Sigilla/Foliage")continue;
     if(!mats.TryGetValue(old,out var mat)){string p=Dir+"Real_Mainland_"+old.name+".mat";mat=AssetDatabase.LoadAssetAtPath<Material>(p);if(!mat){mat=new Material(foliage);AssetDatabase.CreateAsset(mat,p);}
      var c=old.GetColor("_BaseColor");mat.SetColor("_BaseColor",new Color(c.r*.66f,c.g*.68f,c.b*.68f,1));mat.SetFloat("_Wind",.025f);EditorUtility.SetDirty(mat);mats.Add(old,mat);
     }a[i]=mat;change=true;
    }if(change)rr.sharedMaterials=a;
   }
   // The existing roads are graded meshes. Use the same physically lit ground material and the ground's
   // interpolated habitat pigment/normal at each edge, and smoothly wear the center. No geometry changes.
   var ground=world.ground.sharedMesh;var gc=ground.colors;var gn=ground.normals;var tris=ground.triangles;
   var material=world.ground.GetComponent<MeshRenderer>().sharedMaterial;
   string path=Dir+"Real_Mainland_Worn_Earth_Trail.mat";var trail=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!trail){trail=new Material(material);AssetDatabase.CreateAsset(trail,path);}trail.SetFloat("_TrailStrength",1);EditorUtility.SetDirty(trail);
   int count=0;
   foreach(var f in roads){
    var m=f.sharedMesh;var v=m.vertices;var c=new Color[v.Length];var n=m.normals;
    for(int i=0;i<v.Length;i++){
     var p=f.transform.TransformPoint(v[i]);if(world.ground.Raycast(new Ray(p+Vector3.up*25,Vector3.down),out var h,55)){
      int j=h.triangleIndex*3;var b=h.barycentricCoordinate;
      c[i]=gc[tris[j]]*b.x+gc[tris[j+1]]*b.y+gc[tris[j+2]]*b.z;
      n[i]=f.transform.InverseTransformDirection((gn[tris[j]]*b.x+gn[tris[j+1]]*b.y+gn[tris[j+2]]*b.z).normalized);
     }else c[i]=new Color(0,0,0,0);
     float u=Mathf.Abs(i%7-3)/3f;c[i].b=1-S(.12f,1f,u);count++;
    }
    m.colors=c;m.normals=n;EditorUtility.SetDirty(m);f.GetComponent<MeshRenderer>().sharedMaterial=trail;
   }
   var sea=GameObject.Find("Illustrated ocean surface").GetComponent<Renderer>().sharedMaterial;sea.SetFloat("_RockyCoast",.65f);EditorUtility.SetDirty(sea);
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   return $"{restored} scrub root transforms restored ({smallest:F2}-{largest:F2} m visual widths), {moved} re-grounded; {mats.Count} shaded foliage variants, {roads.Length} worn earth routes ({count} matched terrain vertices); {blendCount} border pigment vertices blended; geographic geometry and collision unchanged.";
  }
 }
}
