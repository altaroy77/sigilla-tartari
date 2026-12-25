using UnityEngine;
using UnityEditor;
using System;
namespace Sigilla.EditorTools {
 public static class PaintedMaterialPass {
 const string Art="Assets/Sigilla/Art/";
 static Texture2D Import(string name){
  string p=Art+"Textures/Illustrated/"+name+".png";
  var i=AssetImporter.GetAtPath(p) as TextureImporter;
  if(i==null)throw new InvalidOperationException(p);
  i.sRGBTexture=false;i.wrapMode=TextureWrapMode.Repeat;i.filterMode=FilterMode.Trilinear;i.mipmapEnabled=true;i.maxTextureSize=512;i.textureCompression=TextureImporterCompression.CompressedHQ;i.SaveAndReimport();
  return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
 }
 static void ApplyFamily(string[] names,Texture2D t,float weight,Vector2 scale){
  foreach(string n in names){
   var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+n+".mat");
   if(!m||m.shader.name!="Sigilla/Painted Surface")continue;
   m.SetTexture("_BaseMap",t);m.SetTextureScale("_BaseMap",scale);m.SetFloat("_MapWeight",weight);m.SetFloat("_Brush",.30f);EditorUtility.SetDirty(m);
  }
 }
 public static string Apply(){
  ApplyFamily(new[]{"M_Plaster","M_Warm_plaster","M_Coast_plaster","M_Ruins_ochre_plaster"},Import("Plaster"),.82f,new Vector2(2,2));
  ApplyFamily(new[]{"M_Limestone","M_Weathered_limestone","M_Coast_limestone","M_Ruins_dark_limestone","M_Ruins_pale_limestone","M_Ruins_warm_limestone","M_Illustrated_Cave_Bedrock","M_Illustrated_Cave_Slate"},Import("Stone"),.76f,new Vector2(2,2));
  ApplyFamily(new[]{"M_Wood","M_Coast_wood","M_Ruins_wood_frame","M_Boat_inner","M_Boat_oak_dark","M_Boat_oak_light","M_Boat_oak","HarborHull_Cedar","HarborHull_Light","HarborHull_Oak","WreckHull_Light","WreckHull_Oak"},Import("Wood"),.92f,new Vector2(1,1));
  ApplyFamily(new[]{"M_Terracotta","M_Coast_terracotta","M_Roof_terracotta","M_Roof_tile_light","HarborCargo_Clay"},Import("Terracotta"),.79f,new Vector2(2,2));
  AssetDatabase.SaveAssets();
  return "Painted texture family applied to stone, plaster, wood and clay; retained the authored palette.";
 }
 }
}
