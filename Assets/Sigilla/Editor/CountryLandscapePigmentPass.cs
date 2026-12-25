using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace Sigilla.EditorTools {
 /// <summary>Paint the whole country by terrain and ecology; no new model assets and no collision changes.</summary>
 public static class CountryLandscapePigmentPass {
  const string Art="Assets/Sigilla/Art/";
  [Serializable]class Grid{public int width,height;public float lonMin,lonMax,latMin,latMax;public float[] heights;}
  static Grid g;static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  static float G(float x,float z,float cx,float cz,float sx,float sz)=>Mathf.Exp(-((x-cx)*(x-cx)/(sx*sx)+(z-cz)*(z-cz)/(sz*sz)));
  static float Raw(Vector3 p){
   float lon=22.112f+p.x*.00314f,lat=37.027f+p.z*.0025f;float u=Mathf.Clamp((lon-g.lonMin)/(g.lonMax-g.lonMin)*(g.width-1),0,g.width-1.001f),v=Mathf.Clamp((lat-g.latMin)/(g.latMax-g.latMin)*(g.height-1),0,g.height-1.001f);int a=(int)u,b=(int)v,k=b*g.width+a;return Mathf.Lerp(Mathf.Lerp(g.heights[k],g.heights[k+1],u-a),Mathf.Lerp(g.heights[k+g.width],g.heights[k+g.width+1],u-a),v-b);
  }
  static float Grove(Vector3 p,List<Vector3> roots){float sum=0;foreach(var q in roots){float x=p.x-q.x,z=p.z-q.z;float d=x*x+z*z;if(d<81)sum+=Mathf.Exp(-d/28);}return 1-Mathf.Exp(-sum*.29f);}
  static List<Vector3> Trees(){return UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(t=>t.name=="Wind-shaped olive"||t.name=="Wind-bent olive tree"||t.name=="Olive grove expansion"||t.name=="Sacred cypress"||t.name.StartsWith("Aegean_StonePine")||t.name.StartsWith("Aegean_Olive")||t.name.StartsWith("Landscape grove - Aegean_StonePine")||t.name.StartsWith("Landscape grove - Aegean_Olive")).Select(t=>t.position).ToList();}
  static void PaintCountry(MeshCollider c){
   var m=c.sharedMesh;var v=m.vertices;var normal=m.normals;var color=new Color[v.Length];for(int i=0;i<v.Length;i++){var p=c.transform.TransformPoint(v[i]);float e=Raw(p);float lon=22.112f+p.x*.00314f,lat=37.027f+p.z*.0025f;float moisture=.28f+.40f*S(36.8f,41.4f,lat)+.24f*(1-S(21.3f,26.8f,lon));float forestBand=S(100,560,e)*(1-S(1400,2050,e));float low=.18f*S(8,150,e);float slope=1-Mathf.Clamp01(normal[i].y);float wood=Mathf.Clamp01((low+forestBand*moisture)*(1-S(.32f,.78f,slope)));float alpine=S(1450,2250,e);color[i]=new Color(0,wood,1,alpine);}
   m.colors=color;EditorUtility.SetDirty(m);
  }
  static void Sea(){
   string p=Art+"Geography/GreeceNationalSeaDepth.png";var i=AssetImporter.GetAtPath(p) as TextureImporter;
   if(i){i.sRGBTexture=false;i.wrapMode=TextureWrapMode.Clamp;i.filterMode=FilterMode.Bilinear;i.mipmapEnabled=true;i.maxTextureSize=1024;i.textureCompression=TextureImporterCompression.CompressedHQ;i.SaveAndReimport();}
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(p);var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Far_Aegean.mat");
   if(tex&&mat){float minx=(g.lonMin-22.112f)/.00314f,minz=(g.latMin-37.027f)/.0025f;mat.SetTexture("_DepthMap",tex);mat.SetVector("_MapRect",new Vector4(minx,minz,(g.lonMax-g.lonMin)/.00314f,(g.latMax-g.latMin)/.0025f));mat.SetColor("_BaseColor",new Color(.035f,.21f,.31f));mat.SetColor("_ShallowColor",new Color(.14f,.54f,.51f));EditorUtility.SetDirty(mat);}
  }
  public static string ApplyMainland(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");var w=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();
   g=JsonUtility.FromJson<Grid>(File.ReadAllText(Art+"Geography/GreeceTerrain.meta.json"));var bytes=File.ReadAllBytes(Art+"Geography/GreeceTerrain.heights.bytes");g.heights=new float[g.width*g.height];for(int i=0;i<g.heights.Length;i++)g.heights[i]=BitConverter.ToInt32(bytes,i*4)*.1f;
   foreach(var tile in w.countryTerrain)if(tile)PaintCountry(tile);
   var m=w.ground.sharedMesh;var v=m.vertices;var n=m.normals;var prev=m.colors;var c=new Color[v.Length];var trees=Trees();
   for(int i=0;i<v.Length;i++){var p=v[i];var old=prev.Length==v.Length?prev[i]:new Color(0,0,1,0);float slope=1-n[i].y;float grove=Grove(p,trees);float upper=S(1.6f,7.0f,p.y)*(1-S(14,22,p.y));float habitat=Mathf.Clamp01(Mathf.Max(old.g*.85f,grove*.88f+upper*.18f)*(1-S(.3f,.78f,slope)));float alpine=S(16,25,p.y);c[i]=new Color(old.r,habitat,old.b,alpine);}
   m.colors=c;EditorUtility.SetDirty(m);
   var cave=UnityEngine.Object.FindFirstObjectByType<CaveCutaway>();if(cave){var roof=cave.roof.GetComponent<MeshFilter>().sharedMesh;var colors=roof.colors;for(int i=0;i<colors.Length;i++)colors[i].a=0;roof.colors=colors;EditorUtility.SetDirty(roof);}
   Sea();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   return $"{w.countryTerrain.Length} geographic tiles painted by elevation, climate and slope; {trees.Count} actual local trees inform the forest floor; national coastal shallows based on bathymetry.";
  }
  public static string ApplyHaven(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var tr=GameObject.Find("Continuous sculpted limestone massif");var mesh=tr.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;var c=mesh.colors;var trees=Trees();
   if(c.Length!=v.Length)c=new Color[v.Length];for(int i=0;i<v.Length;i++){var p=tr.transform.TransformPoint(v[i]);float g=Grove(p,trees);var old=c[i];old.g=Mathf.Clamp01(Mathf.Max(old.g,g*.86f));c[i]=old;}mesh.colors=c;EditorUtility.SetDirty(mesh);
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"Haven ground pigment now follows {trees.Count} botanical roots and actual habitats.";
  }
 }
}
