using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static class TempleStonePass
 {
  const string Art="Assets/Sigilla/Art/";
  public static string Apply(){
   var path=Art+"Textures/CC0/sandstone_cracks_Diffuse.jpg";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.isReadable=true;imp.SaveAndReimport();var sample=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
   string tp=Art+"Materials/T_Painterly_limestone.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(tp);bool created=!tex;if(created)tex=new Texture2D(256,256,TextureFormat.RGBA32,true);
   var pixels=new Color[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++){var c=sample.GetPixelBilinear(x/256f,y/256f);float lum=.3f*c.r+.587f*c.g+.113f*c.b;float f=.78f+.20f*lum;pixels[y*256+x]=new(f,f,f,1);}
   tex.SetPixels(pixels);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;tex.Apply();if(created)AssetDatabase.CreateAsset(tex,tp);else EditorUtility.SetDirty(tex);
   var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Textures/CC0/sandstone_cracks_nor_gl.jpg");
   foreach(string s in new[]{"M_Weathered_limestone","M_Limestone","M_Plaster","M_Warm_plaster"}){
    var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+s+".mat");if(!m)continue;bool plaster=s.Contains("plaster")||s.Contains("Plaster");
    m.SetColor("_BaseColor",plaster?new Color(.93f,.90f,.83f):new Color(.85f,.82f,.75f));m.SetTexture("_BaseMap",tex);m.SetTextureScale("_BaseMap",new(2.0f,2.0f));m.SetTexture("_BumpMap",normal);m.SetTextureScale("_BumpMap",new(2.0f,2.0f));m.SetFloat("_BumpScale",.13f);m.SetFloat("_Smoothness",.12f);m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);
   }
   // A proper cylindrical unwrap, including a duplicate seam, avoids vertical texture streaking.
   const int N=80;float[] yy={0,.12f,1.8f,3.6f,5.25f,5.4f};float[] rr={.58f,.57f,.55f,.49f,.43f,.43f};
   var v=new List<Vector3>();var uv=new List<Vector2>();var ti=new List<int>();
   for(int j=0;j<yy.Length;j++)for(int i=0;i<=N;i++){float a=i*2*Mathf.PI/N;int k=i%4;float r=rr[j]-(k==2?.048f:k==1||k==3?.020f:0);v.Add(new(Mathf.Cos(a)*r,yy[j],Mathf.Sin(a)*r));uv.Add(new(i/(float)N,yy[j]/5.4f));}
   for(int j=0;j<yy.Length-1;j++)for(int i=0;i<N;i++){int a=j*(N+1)+i,b=a+1,c=a+N+1,d=c+1;ti.AddRange(new[]{a,c,b,b,c,d});}
   var mesh=new Mesh{name="Doric_fluted_shaft"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ti,0);mesh.RecalculateNormals();var normals=mesh.normals;for(int j=0;j<yy.Length;j++){int a=j*(N+1),b=a+N;Vector3 n=(normals[a]+normals[b]).normalized;normals[a]=normals[b]=n;}mesh.normals=normals;mesh.RecalculateBounds();
   var old=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/Doric_fluted_shaft.asset");EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);
   AssetDatabase.SaveAssets();return "Limestone and correct fluted-shaft UVs applied";
  }
 }
}
