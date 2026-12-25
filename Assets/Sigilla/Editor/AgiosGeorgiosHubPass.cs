using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace Sigilla.EditorTools {
 /// <summary>Adapt the actual Agios Georgios relief, preserving the approved game-scale settlement and landing.</summary>
 public static class AgiosGeorgiosHubPass {
 const string Art="Assets/Sigilla/Art/";const float Scale=.055f,OffsetZ=16f,Sea=-1.26f;const int NX=331,NZ=141;const float X0=-150,Z0=-55;
 [Serializable]class Grid{public int width,height;public float lonMin,lonMax,latMin,latMax;public float[] heights,centerMeters,majorAxis,minorAxis;}
 static Grid grid;static MeshCollider terrain;static List<Vector2[]> roads=new();
 static float S(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
 static float Segment(Vector2 p,Vector2 a,Vector2 b){var d=b-a;float t=d.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);return Vector2.Distance(p,a+d*t);}
 static float RoadDist(float x,float z){var p=new Vector2(x,z);float d=999;foreach(var r in roads)for(int j=0;j<r.Length-1;j+=4)d=Mathf.Min(d,Segment(p,r[j],r[Mathf.Min(j+4,r.Length-1)]));return d;}
 static float Raw(float x,float z){
  float major=x/Scale,minor=(z-OffsetZ)/Scale;
  float east=grid.centerMeters[0]+grid.majorAxis[0]*major+grid.minorAxis[0]*minor,north=grid.centerMeters[1]+grid.majorAxis[1]*major+grid.minorAxis[1]*minor;
  float lon=23.92611f+east/(111320*Mathf.Cos(37.47389f*Mathf.Deg2Rad)),lat=37.47389f+north/111320;
  if(lon<grid.lonMin||lon>grid.lonMax||lat<grid.latMin||lat>grid.latMax)return -10;
  float u=Mathf.Clamp((lon-grid.lonMin)/(grid.lonMax-grid.lonMin)*(grid.width-1),0,grid.width-1.001f),v=Mathf.Clamp((lat-grid.latMin)/(grid.latMax-grid.latMin)*(grid.height-1),0,grid.height-1.001f);int a=(int)u,b=(int)v,k=b*grid.width+a;
  return Mathf.Lerp(Mathf.Lerp(grid.heights[k],grid.heights[k+1],u-a),Mathf.Lerp(grid.heights[k+grid.width],grid.heights[k+grid.width+1],u-a),v-b);
 }
 static float RectD(float x,float z,float cx,float cz,float rx,float rz)=>Mathf.Max(Mathf.Abs(x-cx)-rx,Mathf.Abs(z-cz)-rz);
 static float Preserve(float x,float z){
  float d=RectD(x,z,0,3.2f,11,16);d=Mathf.Min(d,RectD(x,z,-22,-5,8,7));d=Mathf.Min(d,RectD(x,z,22,-5,9,7));d=Mathf.Min(d,RectD(x,z,-15,17,6.6f,6.6f));d=Mathf.Min(d,RectD(x,z,30,17,7,7));
  float structures=1-S(0,7,d);float roadsWeight=1-S(1.7f,6.0f,RoadDist(x,z));
  // Existing landing is a fictional cove in the real rocky shore, not a copied modern harbor.
  float landing=(1-S(5.5f,12,Mathf.Abs(x)))*(1-S(-20,-14,z));landing*=S(-48,-35,z);
  return Mathf.Max(structures,Mathf.Max(roadsWeight,landing));
 }
 static float NewHeight(float x,float z){
  float e=Raw(x,z);float y=e>=0?Sea+e*.091f:Sea-Mathf.Clamp01(-e/10f)*4.8f;
  float keep=Preserve(x,z);if(keep>.0001f&&terrain.Raycast(new Ray(new Vector3(x,55,z),Vector3.down),out var h,110))y=Mathf.Lerp(y,h.point.y,keep);
  // Follow the inherited dry path, but ensure the seabed from the basin opening to the open water is connected.
  float inlet=(1-S(4.0f,9.5f,Mathf.Abs(x)))*(1-S(-28,-24.5f,z))*S(-49,-39,z);
  if(z<-26.05f)y=Mathf.Lerp(y,Mathf.Min(y,-2.7f),inlet);
  return y;
 }
 static void DeepenSeabed(Vector3[] vertices,Transform tr){
  var dist=new float[vertices.Length];for(int i=0;i<vertices.Length;i++)dist[i]=tr.TransformPoint(vertices[i]).y>=Sea+.02f?0:10000;
  for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){int i=z*NX+x;if(x>0)dist[i]=Mathf.Min(dist[i],dist[i-1]+1);if(z>0){dist[i]=Mathf.Min(dist[i],dist[i-NX]+1);if(x>0)dist[i]=Mathf.Min(dist[i],dist[i-NX-1]+1.414f);if(x+1<NX)dist[i]=Mathf.Min(dist[i],dist[i-NX+1]+1.414f);}}
  for(int z=NZ-1;z>=0;z--)for(int x=NX-1;x>=0;x--){int i=z*NX+x;if(x+1<NX)dist[i]=Mathf.Min(dist[i],dist[i+1]+1);if(z+1<NZ){dist[i]=Mathf.Min(dist[i],dist[i+NX]+1);if(x>0)dist[i]=Mathf.Min(dist[i],dist[i+NX-1]+1.414f);if(x+1<NX)dist[i]=Mathf.Min(dist[i],dist[i+NX+1]+1.414f);}}
  for(int i=0;i<vertices.Length;i++){var p=tr.TransformPoint(vertices[i]);if(p.y>=Sea+.02f)continue;float depth=Mathf.Clamp(.65f+dist[i]*.42f,.65f,6.4f);p.y=Mathf.Min(p.y,Sea-depth);vertices[i]=tr.InverseTransformPoint(p);}
 }
 public static string RepairBathymetry(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var tr=GameObject.Find("Continuous sculpted limestone massif");terrain=tr.GetComponent<MeshCollider>();var mesh=terrain.sharedMesh;var v=mesh.vertices;if(v.Length!=NX*NZ)throw new InvalidOperationException("Agios grid expected");DeepenSeabed(v,tr.transform);
  mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();terrain.sharedMesh=null;terrain.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
  RebuildSea(false);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Bathymetry follows the real coast; offshore seabed stays safely below animated waves.";
 }
 static void RebuildSea(bool resize){
  var sea=GameObject.Find("Illustrated ocean surface");if(sea){if(resize)sea.transform.localScale=new Vector3(2,1,2);var water=sea.GetComponent<MeshRenderer>().sharedMaterial;string path=Art+"Materials/T_Illustrated_Sea_Depth_Haven.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
   int n=512;var c=new Color[n*n];float ux=-185,uz=-85,sizeX=390,sizeZ=200;
   for(int z=0;z<n;z++)for(int x=0;x<n;x++){var p=new Vector3(ux+x/(float)(n-1)*sizeX,45,uz+z/(float)(n-1)*sizeZ);float d=6;if(terrain.Raycast(new Ray(p,Vector3.down),out var h,100))d=Mathf.Clamp(Sea-h.point.y,0,6);float a=d/6;c[z*n+x]=new Color(a,a,a,1);}
   if(!tex){tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true);AssetDatabase.CreateAsset(tex,path);}else if(tex.width!=n||tex.height!=n)tex.Reinitialize(n,n,TextureFormat.RGBA32,false);
   tex.SetPixels(c);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;water.SetTexture("_DepthMap",tex);water.SetVector("_MapRect",new Vector4(ux,uz,sizeX,sizeZ));EditorUtility.SetDirty(tex);EditorUtility.SetDirty(water);
  }
  var far=GameObject.Find("Aegean sea");if(far&&resize){var s=far.transform.localScale;far.transform.localScale=new Vector3(360,s.y,360);}
 }
 public static string Build(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var tr=GameObject.Find("Continuous sculpted limestone massif");terrain=tr.GetComponent<MeshCollider>();grid=JsonUtility.FromJson<Grid>(File.ReadAllText(Art+"Geography/AgiosGeorgios.height.json"));
  if(grid.heights.Length!=grid.width*grid.height)throw new InvalidOperationException("Agios Georgios height grid length");
  roads.Clear();foreach(var n in new[]{"Haven_Market_lane","Haven_Smithy_lane","Haven_Priest_lane","Haven_Store_lane","Winding footpath to landing"}){var g=GameObject.Find(n);if(!g)continue;var m=g.GetComponent<MeshFilter>().sharedMesh;var v=m.vertices;roads.Add(Enumerable.Range(0,v.Length/11).Select(i=>{var p=g.transform.TransformPoint(v[i*11+5]);return new Vector2(p.x,p.z);}).ToArray());}
  // Record old ground-cover heights before replacing the ground. Retain the same existing plant assets.
  var grass=GameObject.Find("Hand-painted grasses and herbs");var gf=grass?grass.GetComponent<MeshFilter>():null;var gv=gf?gf.sharedMesh.vertices:null;float[] oldHeights=gv!=null?new float[gv.Length]:null;
  if(gv!=null)for(int i=0;i<gv.Length;i++){var p=gf.transform.TransformPoint(gv[i]);oldHeights[i]=terrain.Raycast(new Ray(p+Vector3.up*35,Vector3.down),out var h,80)?h.point.y:p.y;}
  var vertices=new Vector3[NX*NZ];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];var indices=new List<int>((NX-1)*(NZ-1)*6);
  float peak=-999,minx=999,maxx=-999,minz=999,maxz=-999;int land=0;for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){
   float wx=X0+x,wz=Z0+z,y=NewHeight(wx,wz);int i=z*NX+x;vertices[i]=tr.transform.InverseTransformPoint(new Vector3(wx,y,wz));uv[i]=new Vector2(wx*.1f,wz*.1f);peak=Mathf.Max(peak,y);
   if(y>Sea){land++;minx=Mathf.Min(minx,wx);maxx=Mathf.Max(maxx,wx);minz=Mathf.Min(minz,wz);maxz=Mathf.Max(maxz,wz);}
  }
  DeepenSeabed(vertices,tr.transform);
  for(int z=0;z<NZ-1;z++)for(int x=0;x<NX-1;x++){int a=z*NX+x,b=a+1,c=a+NX,d=c+1;indices.AddRange(new[]{a,c,b,b,c,d});}
  var mesh=terrain.sharedMesh;mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var normals=mesh.normals;
  for(int i=0;i<vertices.Length;i++){var p=tr.transform.TransformPoint(vertices[i]);float slope=1-Mathf.Clamp01(tr.transform.TransformDirection(normals[i]).y);float altitude=S(.3f,3.0f,p.y)*(1-S(18,26,p.y));float habitat=(.20f+.26f*S(-8,34,p.z)+.16f*S(-110,5,p.x))*altitude*(1-S(.23f,.72f,slope))*S(.4f,3, RoadDist(p.x,p.z));colors[i]=new Color(0,Mathf.Clamp01(habitat),1,0);}
  mesh.colors=colors;terrain.sharedMesh=null;terrain.sharedMesh=mesh;EditorUtility.SetDirty(mesh);Physics.SyncTransforms();
  if(gv!=null){var gm=gf.sharedMesh;var valid=new bool[gv.Length];for(int i=0;i<gv.Length;i++){var p=gf.transform.TransformPoint(gv[i]);if(terrain.Raycast(new Ray(p+Vector3.up*45,Vector3.down),out var h,90)&&h.point.y>.32f){valid[i]=true;gv[i]=gf.transform.InverseTransformPoint(p+Vector3.up*(h.point.y-oldHeights[i]));}}var tris=gm.triangles;var good=new List<int>();for(int i=0;i<tris.Length;i+=3)if(valid[tris[i]]&&valid[tris[i+1]]&&valid[tris[i+2]])good.AddRange(new[]{tris[i],tris[i+1],tris[i+2]});gm.vertices=gv;gm.SetTriangles(good,0);gm.RecalculateBounds();EditorUtility.SetDirty(gm);}
  foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(t=>t.name=="Wind-shaped olive"||t.name=="Wind-bent olive tree"||t.name=="Olive grove expansion"||t.name=="Sacred cypress"||t.name=="Thyme and lentisk on slope"||t.name.StartsWith("Landscape grove -")).ToArray()){
    var p=t.position;if(terrain.Raycast(new Ray(p+Vector3.up*45,Vector3.down),out var h,90)&&h.point.y>.70f)t.position=new Vector3(p.x,h.point.y,p.z);else t.gameObject.SetActive(false);
  }
  RebuildSea(true);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return $"Actual Agios Georgios relief adapted: {maxx-minx:F0} x {maxz-minz:F0} m land footprint; ridge {peak:F1} m; {land} land samples; sanctuary buildings, original roads and existing landing retained.";
 }
 }
}
