using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static class VisualFinishPass
 {
  const string Art="Assets/Sigilla/Art/";
  static Texture2D Tex(string n,bool normal=false){
   string p=Art+"Textures/CC0/"+n+".jpg";
   var importer=AssetImporter.GetAtPath(p) as TextureImporter;
   if(importer && normal&&importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.sRGBTexture=false;importer.SaveAndReimport();}
   return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static void ApplyMaterial(string material,string texture,Color tint,Vector2 tiling,float normalStrength=.55f){
   var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+material+".mat");if(!m)return;
   m.SetColor("_BaseColor",tint);m.SetTexture("_BaseMap",Tex(texture+"_Diffuse"));m.SetTextureScale("_BaseMap",tiling);m.SetTexture("_BumpMap",Tex(texture+"_nor_gl",true));
   m.SetTextureScale("_BumpMap",tiling);m.SetFloat("_BumpScale",normalStrength);m.EnableKeyword("_NORMALMAP");m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);
  }
  static Mesh RockVariant(int index){
   string path=Art+$"Models/Aegean_Bedrock_{index:D2}.fbx";var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset)return null;var obj=(GameObject)PrefabUtility.InstantiatePrefab(asset);
   var mf=obj.GetComponentInChildren<MeshFilter>();var m=Object.Instantiate(mf.sharedMesh);
   // Normalize imported FBX scale and coordinate convention to a one-metre centred mesh.
   var v=m.vertices;var normal=m.normals;Matrix4x4 mat=mf.transform.localToWorldMatrix;Matrix4x4 nmat=mat.inverse.transpose;
   for(int i=0;i<v.Length;i++){v[i]=mat.MultiplyPoint3x4(v[i]);normal[i]=nmat.MultiplyVector(normal[i]).normalized;}
   m.vertices=v;m.normals=normal;m.RecalculateBounds();var b=m.bounds;float k=1.16f/Mathf.Max(b.size.x,b.size.z);
   for(int i=0;i<v.Length;i++)v[i]=(v[i]-new Vector3(b.center.x,0,b.center.z))*k;
   m.vertices=v;m.RecalculateBounds();m.name="Aegean_bedrock_runtime_"+index;Object.DestroyImmediate(obj);
   string target=Art+"Models/"+m.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(target);if(old){EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);return old;}AssetDatabase.CreateAsset(m,target);return m;
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var active=SceneManager.GetActiveScene().path;
   foreach(string s in new[]{"M_Coast_limestone","M_Ruins_dark_limestone","M_Ruins_warm_limestone","M_Ruins_pale_limestone"})ApplyMaterial(s,"sandstone_cracks",new(.98f,.95f,.84f),new(1.2f,1.2f),.42f);
   foreach(string s in new[]{"M_Coast_plaster"})ApplyMaterial(s,"white_plaster_rough_02",new(.96f,.92f,.83f),new(2.1f,2.1f),.42f);
   foreach(string s in new[]{"M_Coast_wood","M_Wood","M_Olive_bark","M_Boat_oak_light","M_Boat_oak","M_Boat_oak_dark","M_Boat_inner","M_Boat_tar"})ApplyMaterial(s,"weathered_planks",new(.76f,.63f,.50f),new(1.0f,1.0f),.40f);
   // Keep the subtle color differences of real oak planks and limestone layers.
   var tintDark=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Ruins_dark_limestone.mat");if(tintDark){tintDark.SetColor("_BaseColor",new(.62f,.60f,.55f));EditorUtility.SetDirty(tintDark);}
   var tintPale=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Ruins_pale_limestone.mat");if(tintPale){tintPale.SetColor("_BaseColor",new(1,.97f,.92f));EditorUtility.SetDirty(tintPale);}
   var rockTex=Tex("rock_08_Diffuse");var mats=AssetDatabase.FindAssets("t:Material",new[]{Art+"Materials"});
   foreach(var guid in mats){var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(m&&m.shader.name=="Sigilla/Aegean Terrain"){m.SetTexture("_RockTex",rockTex);EditorUtility.SetDirty(m);}}
   Mesh[] rocks={RockVariant(1),RockVariant(2),RockVariant(3)};if(rocks.Any(m=>!m))return "No imported rock mesh";
   int replaced=0;
   foreach(var entry in EditorBuildSettings.scenes){
    if(!entry.enabled)continue;var scene=EditorSceneManager.OpenScene(entry.path);
    foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf.sharedMesh||!(mf.sharedMesh.name=="Haven_Fractured_Rock"||mf.sharedMesh.name.StartsWith("Aegean_bedrock_runtime_")))continue;
      int i=Mathf.Abs(mf.transform.position.GetHashCode())%3;mf.sharedMesh=rocks[i];var r=mf.GetComponent<Renderer>();if(r){var rockMat=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Natural_Coastal_Rock.mat");if(!rockMat){rockMat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(rockMat,Art+"Materials/M_Natural_Coastal_Rock.mat");}rockMat.SetColor("_BaseColor",new(.98f,.94f,.84f));rockMat.SetTexture("_BaseMap",Tex("rock_08_Diffuse"));rockMat.SetTexture("_BumpMap",Tex("rock_08_nor_gl",true));rockMat.SetFloat("_BumpScale",.68f);rockMat.EnableKeyword("_NORMALMAP");rockMat.SetFloat("_Smoothness",.10f);r.sharedMaterial=rockMat;EditorUtility.SetDirty(rockMat);}replaced++;
    }
    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(active);return $"{replaced} rock instances updated; texture and normal maps applied.";
  }
 }
}


