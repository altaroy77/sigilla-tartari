using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
namespace Sigilla.EditorTools{
 public static class IllustrationDirectionPass{
  const string Art="Assets/Sigilla/Art/";
  static Color C(string value){ColorUtility.TryParseHtmlString("#"+value,out var c);return c;}
  static void ApplyMaterial(Material m,float style){
   string n=m.name.ToLowerInvariant();string hex=null;float kind=0,brush=.64f,map=0;Color pigment=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.white;Texture pattern=m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):null;Color emission=m.HasProperty("_EmissionColor")?m.GetColor("_EmissionColor"):Color.black;
   if(n=="m_aegean_water"||n=="m_sea"||n=="m_sea_foam"||n=="m_aegean_surf")return;
   if(n.StartsWith("m_landscape_")||n=="m_aegean_blended_surface"){
    m.shader=Shader.Find("Sigilla/Aegean Terrain");int region=n.EndsWith("harbor")?1:n.EndsWith("city")?2:n.EndsWith("shore")?3:n.EndsWith("grove")?4:n.EndsWith("cave")?5:n.EndsWith("boss")?6:0;m.SetFloat("_Region",region);m.SetFloat("_Style",style);EditorUtility.SetDirty(m);return;
   }
   if(n.Contains("leaf")||n.Contains("olive")&&!n.Contains("bark")){
    if(n.Contains("silver")||n.Contains("sun"))hex="A9AC63";else if(n.Contains("shadow"))hex="3F654C";else hex="6F8C57";
    m.shader=Shader.Find("Sigilla/Foliage");m.SetColor("_BaseColor",C(hex));EditorUtility.SetDirty(m);return;
   }
   if(n.Contains("mosaic")){hex="FFFFFF";map=1;brush=.05f;}
   else if(n.Contains("eye")||n.Contains("iris")||n.Contains("pupil")){map=pattern?1:0;brush=0;}
   else if(n.Contains("skin")){hex=n.Contains("cyclops")?"96715F":n.Contains("enemy")||n.Contains("corrupt")?"A68384":"D7A07D";kind=4;brush=.06f;map=pattern?.3f:0;}
   else if(n.Contains("hair")){hex="443132";brush=.14f;}
   else if(n.Contains("bark")){hex="68503F";kind=1;}
   else if(n.Contains("wood")||n.Contains("oak")||n.Contains("hemp")||n.Contains("boat_inner")){hex=n.Contains("dark")?"66433A":n.Contains("light")?"BC8251":"8A5E43";kind=1;}
   else if(n.Contains("bronze")||n.Contains("gold")||n.Contains("blade")||n.Contains("steel")){hex=n.Contains("steel")||n.Contains("blade")?"C7D5D4":n.Contains("dark")||n.Contains("deep")?"8C7144":"D7AC63";kind=3;brush=.18f;}
   else if(n.Contains("roof")||n.Contains("terracotta")){hex=n.Contains("light")?"D9986E":"BA654B";kind=5;}
   else if(n.Contains("limestone")||n.Contains("bedrock")||n.Contains("cliff")||n.Contains("rock")||n.Contains("stone")){hex=n.Contains("shadow")||n.Contains("dark")?"756E70":n.Contains("warm")||n.Contains("ochre")?"C09D77":n.Contains("light")||n.Contains("pale")?"E5D2A9":"D1B89A";}
   else if(n.Contains("plaster")){hex=n.Contains("warm")||n.Contains("ochre")?"DDB58C":"E9D1A8";}
   else if(n.Contains("shadow")||n.Contains("tar")){hex="454052";}
   else if(n.Contains("earth")||n.Contains("sand")||n.Contains("beach")||n.Contains("path")){hex="B99A69";}
   else if(n.Contains("scrub")||n.Contains("grass")){hex="809163";}
   else if(n.Contains("cloth")||n.Contains("linen")||n.Contains("leather")||n.Contains("rawhide")||n.Contains("apron")||n.Contains("indigo")||n.Contains("trim")){
    kind=2;brush=.20f;if(n.Contains("hero_sea")||n.Contains("frieze_blue"))hex="287F91";else if(n.Contains("linen"))hex="F4DFC0";else if(n.Contains("enemy")||n.Contains("wine")||n.Contains("blood"))hex="7C4867";else if(n.Contains("priest")||n.Contains("indigo"))hex="416888";else if(n.Contains("merchant"))hex="B96449";else if(n.Contains("leather")||n.Contains("rawhide"))hex="8B5D46";
   }
   else if(n.Contains("crystal")||n.Contains("glow")||n.Contains("ember")||n.Contains("violet")||n.Contains("seal")){brush=.12f;}
   if(hex!=null)pigment=C(hex);
   m.shader=Shader.Find("Sigilla/Painted Surface");m.SetColor("_BaseColor",pigment);m.SetFloat("_MapWeight",map);m.SetFloat("_MaterialKind",kind);m.SetFloat("_Brush",brush);m.SetFloat("_Style",style);m.SetColor("_EmissionColor",emission);if(pattern&&map>0)m.SetTexture("_BaseMap",pattern);else m.SetTexture("_BaseMap",null);EditorUtility.SetDirty(m);
  }
  public static string Apply(float style=0){
   var surface=Shader.Find("Sigilla/Painted Surface");if(!surface||!surface.isSupported)return "Painted Surface is unavailable";
   // Preserve the actual scene geometry and all gameplay bindings; only art roles change.
   int count=0;foreach(string g in AssetDatabase.FindAssets("t:Material",new[]{Art+"Materials"})){var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));if(!m)continue;ApplyMaterial(m,style);count++;}
   foreach(string s in new[]{"Haven","Coast","CityRuins","RockyCoast","Cave","Sanctuary","BossTemple"}){
    var path="Assets/Sigilla/Scenes/"+s+".unity";var scene=EditorSceneManager.OpenScene(path);var sun=RenderSettings.sun;if(sun){sun.color=C(s=="Cave"?"A7A5E3":s=="BossTemple"?"FFD6AB":"FFE2B5");sun.intensity=s=="Cave"?.85f:1.55f;sun.shadowStrength=.94f;}
    RenderSettings.ambientLight=C(s=="Cave"?"646A9A":"96A4C0");RenderSettings.fog=false;
    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");return "Illustrated pigments installed on "+count+" materials.";
  }
 }
}
