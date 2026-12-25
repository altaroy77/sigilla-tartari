using UnityEngine;
using UnityEditor;
using System;
namespace Sigilla.EditorTools {
 public static class LandscapeTexturePass {
  const string Art="Assets/Sigilla/Art/";
  static Texture2D Import(string name){
   string p=Art+"Textures/Illustrated/Landscape/"+name+".png";var i=AssetImporter.GetAtPath(p) as TextureImporter;
   if(i==null)throw new InvalidOperationException(p);i.sRGBTexture=false;i.wrapMode=TextureWrapMode.Repeat;i.filterMode=FilterMode.Trilinear;i.mipmapEnabled=true;i.maxTextureSize=512;i.textureCompression=TextureImporterCompression.CompressedHQ;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  public static string Apply(){
   var earth=Import("AegeanEarth");var grass=Import("MediterraneanGrass");var rock=Import("LimestoneStrata");var sand=Import("CoastalSand");int n=0;
   foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{Art+"Materials"})){
    var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(!m||m.shader.name!="Sigilla/Aegean Terrain")continue;
    m.SetTexture("_GroundTex",earth);m.SetTexture("_ForestTex",grass);m.SetTexture("_RockTex",rock);m.SetTexture("_SandTex",sand);m.SetFloat("_DetailStrength",.90f);EditorUtility.SetDirty(m);n++;
   }
   AssetDatabase.SaveAssets();return $"{n} original landscape materials with four seamless hand-painted terrain textures.";
  }
 }
}
