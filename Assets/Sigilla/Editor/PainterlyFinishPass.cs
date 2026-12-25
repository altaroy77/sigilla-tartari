using UnityEngine;
using UnityEditor;
namespace Sigilla.EditorTools
{
 public static class PainterlyFinishPass{
  const string Art="Assets/Sigilla/Art/";
  static Texture2D Derivative(string file,string target,float minimum,float contrast){
   string p=Art+"Textures/CC0/"+file+"_Diffuse.jpg";var imp=(TextureImporter)AssetImporter.GetAtPath(p);if(!imp.isReadable){imp.isReadable=true;imp.SaveAndReimport();}
   var src=AssetDatabase.LoadAssetAtPath<Texture2D>(p);string asset=Art+"Materials/"+target+".asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(asset);bool isNew=!tex;if(isNew)tex=new Texture2D(256,256,TextureFormat.RGBA32,true);
   var a=new Color[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++){var c=src.GetPixelBilinear(x/256f,y/256f);float lum=.299f*c.r+.587f*c.g+.114f*c.b;float f=minimum+contrast*lum;a[y*256+x]=new(f,f,f,1);}
   tex.SetPixels(a);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;tex.Apply();if(isNew)AssetDatabase.CreateAsset(tex,asset);else EditorUtility.SetDirty(tex);return tex;
  }
  static void Tint(string n,Texture2D t,Color col,float bump=.18f){
   var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+n+".mat");if(!m)return;m.SetTexture("_BaseMap",t);m.SetColor("_BaseColor",col);m.SetFloat("_BumpScale",bump);m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);
  }
  public static string Apply(){
   var plaster=Derivative("white_plaster_rough_02","T_Painted_weathered_plaster",.79f,.20f);
   var stone=Derivative("sandstone_cracks","T_Chalky_aged_stone",.72f,.24f);
   Tint("M_Coast_plaster",plaster,new(.87f,.82f,.72f));Tint("M_Coast_limestone",stone,new(.76f,.72f,.63f));
   Tint("M_Ruins_dark_limestone",stone,new(.56f,.54f,.49f));Tint("M_Ruins_warm_limestone",stone,new(.71f,.64f,.52f));Tint("M_Ruins_pale_limestone",stone,new(.88f,.85f,.77f));
   var shader=Shader.Find("Sigilla/Foliage");foreach(string name in new[]{"Aegean_Leaf_Shadow","Aegean_Leaf_Mid","Aegean_Leaf_Silver"}){
     var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+name+".mat");if(!m||!shader)continue;m.shader=shader;
     m.SetColor("_BaseColor",name.EndsWith("Shadow")?new(.26f,.37f,.18f):name.EndsWith("Mid")?new(.39f,.50f,.28f):new(.53f,.59f,.36f));EditorUtility.SetDirty(m);
   }
   var scrub=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/Aegean_Scrub_leaf_clusters.asset");if(scrub){var v=scrub.vertices;var t=scrub.triangles;for(int i=0;i<t.Length;i+=3){var cross=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]);if(cross.y<0)(t[i+1],t[i+2])=(t[i+2],t[i+1]);}scrub.triangles=t;scrub.RecalculateNormals();EditorUtility.SetDirty(scrub);}
   var water=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Aegean_water.mat");if(water){water.shader=Shader.Find("Sigilla/Aegean Water");water.SetColor("_BaseColor",new(.06f,.34f,.39f));water.SetColor("_ShallowColor",new(.15f,.59f,.65f));EditorUtility.SetDirty(water);}
   AssetDatabase.SaveAssets();return "Texture values and foliage corrected, ocean now uses continuous moving wave shading.";
  }
 }
}
