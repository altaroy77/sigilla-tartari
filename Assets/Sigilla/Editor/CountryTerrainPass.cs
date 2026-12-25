using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace Sigilla.EditorTools {
 /// <summary>Full-country terrain connected to the authored local expedition at exact border vertices.</summary>
 public static class CountryTerrainPass {
 const string Art="Assets/Sigilla/Art/",Dir=Art+"Models/CountryTerrain";
 const float X0=-95,X1=95,Z0=-70,Z1=190,Lon0=22.112f,Lat0=37.027f,DX=.00314f,DZ=.0025f;
 [Serializable] class Grid {public int width,height;public float lonMin,lonMax,latMin,latMax;public float[] heights;}
 static Grid fine,old;static Vector3[] core;static MainlandWorld world;static Material pigment;static Transform root;static List<MeshCollider> colliders;
 static float X(float lon)=>(lon-Lon0)/DX;static float Z(float lat)=>(lat-Lat0)/DZ;
 static float Raw(Grid g,float x,float z){
  float lon=Lon0+x*DX,lat=Lat0+z*DZ;
  float u=Mathf.Clamp((lon-g.lonMin)/(g.lonMax-g.lonMin)*(g.width-1),0,g.width-1.0001f),v=Mathf.Clamp((lat-g.latMin)/(g.latMax-g.latMin)*(g.height-1),0,g.height-1.0001f);
  int a=Mathf.FloorToInt(u),b=Mathf.FloorToInt(v);float fx=u-a,fz=v-b;int i=b*g.width+a;
  return Mathf.Lerp(Mathf.Lerp(g.heights[i],g.heights[i+1],fx),Mathf.Lerp(g.heights[i+g.width],g.heights[i+g.width+1],fx),fz);
 }
 static float Elev(float e)=>e<0?Mathf.Lerp(-1.28f,-5.7f,Mathf.Clamp01(-e/480f)):.12f+Mathf.Pow(e/1000f,.88f)*8.8f;
 static float CoreY(float x,float z){
  float u=Mathf.Clamp(x-X0,0,190),v=Mathf.Clamp(z-Z0,0,260);
  int a=Mathf.Min((int)u,189),b=Mathf.Min((int)v,259);float fx=u-a,fz=v-b;int i=b*191+a;
  return Mathf.Lerp(Mathf.Lerp(core[i].y,core[i+1].y,fx),Mathf.Lerp(core[i+191].y,core[i+192].y,fx),fz);
 }
 static float H(float x,float z){
  float cx=Mathf.Clamp(x,X0,X1),cz=Mathf.Clamp(z,Z0,Z1);float distance=Mathf.Sqrt((x-cx)*(x-cx)+(z-cz)*(z-cz));
  if(distance<.001f)return CoreY(cx,cz);
  float oldAt=Elev(Raw(old,x,z)),oldEdge=Elev(Raw(old,cx,cz)),newAt=Elev(Raw(fine,x,z));
  // Exact edge continuity; increase the distant relief gently while retaining the source elevations and shore.
  float mix=Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/28f));float far=Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/240f));
  float exaggerated=newAt>0?newAt*(1+.75f*far):newAt;
  return Mathf.Lerp(oldAt+(CoreY(cx,cz)-oldEdge)*(1-mix),exaggerated,mix);
 }
 static List<float> Axis(float a,float b,float step){var l=new List<float>{a};for(float x=a+step;x<b-.0005f;x+=step)l.Add(x);if(b>a+.0005f)l.Add(b);return l;}
 static List<float> Join(params List<float>[] lists){var r=new List<float>();foreach(var list in lists)r.AddRange(r.Count==0?list:list.Skip(1));return r;}
 static Mesh Save(string name,Mesh mesh){string p=Dir+"/"+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(previous){EditorUtility.CopySerialized(mesh,previous);UnityEngine.Object.DestroyImmediate(mesh);return previous;}AssetDatabase.CreateAsset(mesh,p);return mesh;}
 static void Chunk(string band,List<float> xs,List<float> zs,int x0,int z0,int x1,int z1){
  int w=x1-x0+1,h=z1-z0+1;var v=new Vector3[w*h];var n=new Vector3[v.Length];var c=new Color[v.Length];bool land=false;
  for(int z=0;z<h;z++)for(int x=0;x<w;x++){
   float wx=xs[x+x0],wz=zs[z+z0],y=H(wx,wz);int i=z*w+x;v[i]=new Vector3(wx,y,wz);
   if(y>-.54f)land=true;
   const float d=1.5f;n[i]=new Vector3(H(wx-d,wz)-H(wx+d,wz),2*d,H(wx,wz-d)-H(wx,wz+d)).normalized;
   float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,12,y));float slope=1-n[i].y;c[i]=new Color(0,high*(1-slope)*.6f,1,1);
  }
  if(!land)return; // Pure seabed has no collision; the national water surface fills it.
  var ix=new int[(w-1)*(h-1)*6];int t=0;for(int z=0;z<h-1;z++)for(int x=0;x<w-1;x++){int a=z*w+x,b=a+1,cc=a+w,dd=cc+1;ix[t++]=a;ix[t++]=cc;ix[t++]=b;ix[t++]=b;ix[t++]=cc;ix[t++]=dd;}
  string name="Greece_"+band+"_"+x0+"_"+z0;var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=v,normals=n,colors=c,triangles=ix};m.RecalculateBounds();
  var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=Save(name,m);var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=pigment;var mc=go.AddComponent<MeshCollider>();mc.sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;colliders.Add(mc);
 }
 static void Band(string name,List<float> xs,List<float> zs){const int cells=56;for(int z=0;z<zs.Count-1;z+=cells)for(int x=0;x<xs.Count-1;x+=cells)Chunk(name,xs,zs,x,z,Mathf.Min(x+cells,xs.Count-1),Mathf.Min(z+cells,zs.Count-1));}
 public static string Build(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");
  world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();if(!world||!world.ground)throw new InvalidOperationException("Authored expedition terrain missing");
  core=world.ground.sharedMesh.vertices;if(core.Length!=191*261)throw new InvalidOperationException("Unexpected detail grid");
  fine=JsonUtility.FromJson<Grid>(File.ReadAllText(Art+"Geography/GreeceTerrain.meta.json"));old=JsonUtility.FromJson<Grid>(File.ReadAllText(Art+"Geography/GreeceAtlas.height.json"));
  var bytes=File.ReadAllBytes(Art+"Geography/GreeceTerrain.heights.bytes");if(bytes.Length!=fine.width*fine.height*4)throw new InvalidOperationException("Country elevation grid length");
  fine.heights=new float[fine.width*fine.height];for(int i=0;i<fine.heights.Length;i++)fine.heights[i]=BitConverter.ToInt32(bytes,i*4)*.1f;
  pigment=world.ground.GetComponent<MeshRenderer>().sharedMaterial;var existing=GameObject.Find("Greece - continuous national geographic terrain");if(existing)UnityEngine.Object.DestroyImmediate(existing);
  if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder(Art+"Models","CountryTerrain");
  root=new GameObject("Greece - continuous national geographic terrain").transform;colliders=new List<MeshCollider>();
  float minx=X(fine.lonMin),maxx=X(fine.lonMax),minz=Z(fine.latMin),maxz=Z(fine.latMax),stepx=(maxx-minx)/(fine.width-1),stepz=(maxz-minz)/(fine.height-1);
  var xc=Axis(X0,X1,1);var zc=Axis(Z0,Z1,1);var west=Axis(minx,X0,stepx);var east=Axis(X1,maxx,stepx);var all=Join(west,xc,east);
  AssetDatabase.StartAssetEditing();try{Band("West",west,zc);Band("East",east,zc);Band("South",all,Axis(minz,Z0,stepz));Band("North",all,Axis(Z1,maxz,stepz));}finally{AssetDatabase.StopAssetEditing();}
  if(colliders.Count<10)throw new InvalidOperationException("Country terrain incomplete");
  foreach(string n in new[]{"Greek_Atlas_West_Context","Greek_Atlas_East_Context","Greek_Atlas_South_Context","Greek_Atlas_North_Context"}){var o=GameObject.Find(n);if(o)UnityEngine.Object.DestroyImmediate(o);}
  world.countryTerrain=colliders.ToArray();EditorUtility.SetDirty(world);Physics.SyncTransforms();
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return $"Geographic country complete in {colliders.Count} land mesh tiles; grid {fine.width}x{fine.height}, exact authored expedition border, physical colliders. Extent {(maxx-minx):F0} x {(maxz-minz):F0} game meters.";
 }
 }
}
