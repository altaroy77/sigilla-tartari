using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>A reversible, physically lit environment material trial; existing character and art geometry are untouched.</summary>
 public static class RealisticLandscapePass {
  const string Art="Assets/Sigilla/Art/",Dir=Art+"Materials/Realistic";
  static Dictionary<string,Texture2D> textures=new();static Dictionary<string,Material> materials=new();
  static Texture2D Tex(string name,bool normal=false,bool linear=false){
   if(textures.TryGetValue(name,out var t))return t;string p=Art+"Textures/CC0/"+name+".jpg";var im=AssetImporter.GetAtPath(p) as TextureImporter;
   if(im==null)return null;bool dirty=false;var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;if(im.textureType!=type){im.textureType=type;dirty=true;}if(!normal&&im.sRGBTexture==linear){im.sRGBTexture=!linear;dirty=true;}
   if(im.wrapMode!=TextureWrapMode.Repeat){im.wrapMode=TextureWrapMode.Repeat;dirty=true;}if(im.filterMode!=FilterMode.Trilinear){im.filterMode=FilterMode.Trilinear;dirty=true;}if(!im.mipmapEnabled){im.mipmapEnabled=true;dirty=true;}if(im.maxTextureSize!=1024){im.maxTextureSize=1024;dirty=true;}
   if(dirty)im.SaveAndReimport();textures[name]=AssetDatabase.LoadAssetAtPath<Texture2D>(p);return textures[name];
  }
  static Material Mat(string name,Shader shader){if(materials.TryGetValue(name,out var m))return m;string path=Dir+"/"+name+".mat";m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}else m.shader=shader;materials[name]=m;return m;}
  static void Layer(Material m,string slot,string asset){m.SetTexture("_"+slot,Tex(asset+"_Diffuse"));m.SetTexture("_"+slot+"N",Tex(asset+"_nor_gl",true));m.SetTexture("_"+slot+"R",Tex(asset+"_Rough",false,true));}
  static Material TerrainMat(string name,float region){var m=Mat(name,Shader.Find("Sigilla/Realistic Terrain"));m.SetFloat("_Region",region);m.SetFloat("_NormalStrength",.78f);m.SetColor("_BaseColor",Color.white);Layer(m,"Earth","dry_ground_rocks");Layer(m,"Grass","grass_ground");Layer(m,"Rock","marble_cliff_01");Layer(m,"Sand","coast_sand_01");EditorUtility.SetDirty(m);return m;}
  static Material SeaMat(Material source,string name){var m=Mat(name,Shader.Find("Sigilla/Realistic Sea"));m.SetTexture("_DepthMap",source.GetTexture("_DepthMap"));m.SetVector("_MapRect",source.GetVector("_MapRect"));m.SetFloat("_WaveHeight",source.GetFloat("_WaveHeight"));m.SetColor("_BaseColor",new Color(.025f,.145f,.22f));m.SetColor("_ShallowColor",new Color(.115f,.42f,.38f));EditorUtility.SetDirty(m);return m;}
  static Material Lit(string key,string asset,Color tint,float rough,float normal,float scale){
   var m=Mat(key,Shader.Find("Universal Render Pipeline/Lit"));m.SetTexture("_BaseMap",Tex(asset+"_Diffuse"));m.SetTexture("_BumpMap",Tex(asset+"_nor_gl",true));m.SetTextureScale("_BaseMap",new Vector2(scale,scale));m.SetTextureScale("_BumpMap",new Vector2(scale,scale));m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",1-rough);m.SetFloat("_BumpScale",normal);if(m.GetTexture("_BumpMap"))m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);return m;
  }
  static Material RealMaterial(Material old,string role){
   if(!old||old.shader.name.Contains("Character")||old.shader.name=="Sigilla/Foliage"||old.shader.name=="Sigilla/Grass Paint"||old.shader.name=="Sigilla/Aegean Water"||old.shader.name=="Sigilla/Aegean Terrain")return null;
   string n=old.name.ToLowerInvariant();if(n.StartsWith("real_"))return old;
   bool plaster=n.Contains("plaster"),limestone=n.Contains("limestone")||n.Contains("stone"),roof=n.Contains("roof")||n.Contains("terracotta")||n.Contains("clay"),wood=n.Contains("wood")||n.Contains("oak")||n.Contains("cedar")||n.Contains("boat_inner");
   if(n.Contains("paver")||n.Contains("path"))return Lit("Real_Limestone_Walkway","dry_ground_rocks",new Color(.84f,.79f,.70f),.88f,.70f,1);
   if(roof)return Lit("Real_Weathered_Terracotta","clay_roof_tiles_02",new Color(.90f,.83f,.77f),.83f,.52f,1);
   if(wood)return Lit("Real_Old_Cedar","weathered_planks",new Color(.76f,.67f,.54f),.84f,.65f,1);
   if(plaster){Color c=role=="priest"?new Color(.99f,.94f,.84f):role=="forge"?new Color(.70f,.68f,.63f):role=="market"?new Color(.88f,.77f,.60f):role=="store"?new Color(.78f,.77f,.70f):new Color(.96f,.91f,.82f);return Lit("Real_Plaster_"+role,"white_plaster_rough_02",c,.91f,.62f,2);}
   if(limestone){if(role=="temple")return Lit("Real_Temple_Marble","marble_01",new Color(.96f,.91f,.82f),.54f,.25f,1);return Lit("Real_Weathered_Stone_"+role,"marble_cliff_01",role=="forge"?new Color(.77f,.72f,.64f):new Color(.94f,.88f,.77f),.82f,.72f,2);}
   return null;
  }
  static int Convert(Transform root,string role){if(!root)return 0;int n=0;foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){var a=r.sharedMaterials;bool changed=false;for(int i=0;i<a.Length;i++){var m=RealMaterial(a[i],role);if(m&&m!=a[i]){a[i]=m;changed=true;n++;}}if(changed)r.sharedMaterials=a;}return n;}
  static void CalibrateArchitecture(){
   var marble=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Real_Temple_Marble.mat");if(marble){marble.SetTexture("_BaseMap",Tex("Adapted/PaleMarble_Diffuse"));marble.SetColor("_BaseColor",new Color(.97f,.96f,.91f));EditorUtility.SetDirty(marble);}
   foreach(string role in new[]{"priest","forge","market","store","temple","path","boat","city"}){var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Real_Plaster_"+role+".mat");if(m){m.SetTexture("_BaseMap",Tex("Adapted/LimePlaster_Diffuse"));EditorUtility.SetDirty(m);}}
  }
  static void Lighting(){
   var light=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
   if(light){light.transform.rotation=Quaternion.Euler(43,-48,0);light.color=new Color(1,.93f,.81f);light.intensity=1.35f;light.shadows=LightShadows.Soft;light.shadowStrength=.86f;}
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.53f,.63f,.78f);RenderSettings.ambientEquatorColor=new Color(.43f,.47f,.49f);RenderSettings.ambientGroundColor=new Color(.28f,.24f,.20f);
   var volume=Object.FindFirstObjectByType<Volume>();if(volume){string p=Dir+"/Realistic_Aegean_Look.asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,p);}if(!profile.TryGet<Tonemapping>(out var tone))tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);if(!profile.TryGet<ColorAdjustments>(out var color))color=profile.Add<ColorAdjustments>(true);color.postExposure.Override(.05f);color.contrast.Override(5);color.saturation.Override(-4);if(!profile.TryGet<Bloom>(out var bloom))bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.11f);bloom.threshold.Override(1.2f);volume.sharedProfile=profile;EditorUtility.SetDirty(profile);}
  }
  static void Begin(){textures.Clear();materials.Clear();if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder(Art+"Materials","Realistic");}
  public static string ApplyHaven(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");Begin();var terrain=GameObject.Find("Continuous sculpted limestone massif");terrain.GetComponent<MeshRenderer>().sharedMaterial=TerrainMat("Real_Haven_Terrain",0);
   var water=GameObject.Find("Illustrated ocean surface");var rr=water.GetComponent<MeshRenderer>();rr.sharedMaterial=SeaMat(rr.sharedMaterial,"Real_Haven_Sea");
   int count=Convert(GameObject.Find("Temple of the returned").transform,"temple");
   var settlement=GameObject.Find("Haven settlement - future residents");foreach(Transform child in settlement.transform){string n=child.name.ToLowerInvariant();string role=n.Contains("priest")?"priest":n.Contains("smithy")?"forge":n.Contains("trading")?"market":n.Contains("store")?"store":"path";count+=Convert(child,role);}
   count+=Convert(GameObject.Find("Winding footpath to landing")?.transform,"path");count+=Convert(GameObject.Find("Stone landing approach - solid connection")?.transform,"path");count+=Convert(GameObject.Find("Haven voyage boat")?.transform,"boat");
   CalibrateArchitecture();Lighting();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"{count} environment surface assignments, physically based terrain and coastal water, neutral natural lighting. Original character models and animation unchanged.";
  }
  public static string ApplyMainland(){
   if(EditorApplication.isPlaying)return "Exit play mode";var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");Begin();var w=Object.FindFirstObjectByType<MainlandWorld>();var m=TerrainMat("Real_Mainland_Terrain",7);w.ground.GetComponent<MeshRenderer>().sharedMaterial=m;foreach(var c in w.countryTerrain)if(c)c.GetComponent<MeshRenderer>().sharedMaterial=m;var cave=Object.FindFirstObjectByType<CaveCutaway>();if(cave)cave.roof.sharedMaterial=m;
   foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))if(r.sharedMaterial&&r.sharedMaterial.shader.name=="Sigilla/Aegean Water"){r.sharedMaterial=SeaMat(r.sharedMaterial,"Real_"+r.sharedMaterial.name);}
   int changed=0;var regions=GameObject.Find("Connected Greek mainland regions");if(regions)foreach(Transform child in regions.transform){string role=child.name.ToLowerInvariant().Contains("boss")||child.name.ToLowerInvariant().Contains("temple")?"temple":"city";changed+=Convert(child,role);}
   changed+=Convert(GameObject.Find("Continuous overland paths")?.transform,"path");changed+=Convert(GameObject.Find("Greek regional anchors and country roads")?.transform,"path");
   CalibrateArchitecture();Lighting();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Mainland terrain, country layers, cave cliff surface, actual depth-aware water and "+changed+" existing environmental surface assignments use the same physically lit look.";
  }
 }
}
