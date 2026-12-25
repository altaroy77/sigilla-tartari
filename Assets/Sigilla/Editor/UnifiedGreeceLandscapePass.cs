using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools {
 /// <summary>Natural terrain-first authoring scene. Every tile is sampled from one continuous geographic elevation function; no inserted city or expedition blocks.</summary>
 public static class UnifiedGreeceLandscapePass {
  const string Geo="Assets/Sigilla/Art/Geography/",Dir="Assets/Sigilla/Art/Models/UnifiedGreece",Stage="Assets/Sigilla/Scenes/Authoring/UnifiedGreeceLandscape.unity";
  [Serializable]sealed class Grid{public int width,height;public double lonMin,lonMax,latMin,latMax;public float[] data;}
  [Serializable]sealed class Point{public double lon,lat;}
  [Serializable]sealed class Feature{public string name;public Point[] points;}
  [Serializable]sealed class Hydro{public Feature[] lakes,rivers;}
  sealed class Lake{public string name;public Vector2[] polygon;public Rect bounds;public float level;}
  static List<Lake> lakes=new();
  static bool WithinPoly(Vector2 p,Vector2[] poly){bool inside=false;for(int i=0,j=poly.Length-1;i<poly.Length;j=i++){var a=poly[i];var b=poly[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;}
  static float DistEdge(Vector2 p,Vector2[] poly){float v=float.MaxValue;for(int i=0;i<poly.Length;i++){var a=poly[i];var d=poly[(i+1)%poly.Length]-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude));v=Mathf.Min(v,(p-a-d*t).magnitude);}return v;}
  static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
  static bool InTri(Vector2 p,Vector2 a,Vector2 b,Vector2 c){float x=Cross(a,b,p),y=Cross(b,c,p),z=Cross(c,a,p);return(x>=-.00001f&&y>=-.00001f&&z>=-.00001f)||(x<=.00001f&&y<=.00001f&&z<=.00001f);}
  static List<int> Triangulate(Vector2[] p){var order=Enumerable.Range(0,p.Length).ToList();float area=0;var o=p[0];for(int i=0;i<p.Length;i++)area+=Cross(o,p[i],p[(i+1)%p.Length]);if(area>0)order.Reverse();var tri=new List<int>();int guard=p.Length*p.Length;while(order.Count>2&&guard-->0){bool ear=false;for(int i=0;i<order.Count;i++){int a=order[(i+order.Count-1)%order.Count],b=order[i],c=order[(i+1)%order.Count];if(Cross(p[a],p[b],p[c])>=-.00001f)continue;bool inside=false;foreach(int t in order)if(t!=a&&t!=b&&t!=c&&InTri(p[t],p[a],p[b],p[c])){inside=true;break;}if(inside)continue;tri.Add(a);tri.Add(b);tri.Add(c);order.RemoveAt(i);ear=true;break;}if(!ear)break;}return tri;}
  static void ReadLakes(){lakes=new();var src=JsonUtility.FromJson<Hydro>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceHydrography.json").text);foreach(var f in src.lakes){var poly=f.points.Select(p=>{var q=Project(p.lon,p.lat);return new Vector2(q.x,q.z);}).ToList();if(poly.Count>2&&(poly[0]-poly.Last()).sqrMagnitude<.00001f)poly.RemoveAt(poly.Count-1);if(poly.Count<3)continue;var outline=poly.ToArray();var b=Rect.MinMaxRect(poly.Min(x=>x.x),poly.Min(x=>x.y),poly.Max(x=>x.x),poly.Max(x=>x.y));var hs=new List<float>();for(int i=0;i<13;i++)for(int j=0;j<13;j++){var q=new Vector2(Mathf.Lerp(b.xMin,b.xMax,(i+.5f)/13),Mathf.Lerp(b.yMin,b.yMax,(j+.5f)/13));if(WithinPoly(q,outline)){float e=Raw(q.x,q.y);if(e>0)hs.Add(e/30f);}}if(hs.Count<4)continue;hs.Sort();float level=hs[hs.Count/2];if(level<.20f)continue;lakes.Add(new Lake{name=string.IsNullOrEmpty(f.name)?"Natural lake":f.name,polygon=outline,bounds=b,level=level});}}
  static int RenderLakes(){var root=new GameObject("Natural inland lakes | geographic evidence").transform;var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/Sigilla/Art/Materials/Realistic/Real_Unified_GreeceLakes.mat");if(!m){m=new Material(Shader.Find("Sigilla/Geographic Sea Preview"));AssetDatabase.CreateAsset(m,"Assets/Sigilla/Art/Materials/Realistic/Real_Unified_GreeceLakes.mat");}m.SetColor("_BaseColor",new Color(.045f,.17f,.19f));m.SetColor("_ShallowColor",new Color(.08f,.24f,.24f));m.SetTexture("_DepthMap",Texture2D.whiteTexture);m.SetVector("_MapRect",new Vector4(0,0,1,1));EditorUtility.SetDirty(m);int count=0;foreach(var lake in lakes){var tri=Triangulate(lake.polygon);if(tri.Count!=(lake.polygon.Length-2)*3)continue;var v=lake.polygon.Select(p=>new Vector3(p.x,lake.level,p.y)).ToArray();var mesh=new Mesh{name="UnifiedNaturalLake_"+count,vertices=v,triangles=tri.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();var o=new GameObject(lake.name);o.transform.SetParent(root,false);o.AddComponent<MeshFilter>().sharedMesh=Save(mesh.name,mesh);o.AddComponent<MeshRenderer>().sharedMaterial=m;count++;}return count;}
  static Grid country,region;static byte[] coast;static Vector2 cc;static Material pigment;static Transform parent;static List<MeshCollider> colliders;
  static Grid Read(string meta,string heights){var g=JsonUtility.FromJson<Grid>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+meta).text);var bytes=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+heights).bytes;if(bytes.Length!=g.width*g.height*4)throw new InvalidOperationException("Bad source grid");g.data=new float[g.width*g.height];for(int i=0;i<g.data.Length;i++)g.data[i]=BitConverter.ToInt32(bytes,i*4)*.1f;return g;}
  static bool Within(Grid g,double lon,double lat)=>lon>=g.lonMin&&lon<=g.lonMax&&lat>=g.latMin&&lat<=g.latMax;
  static float Sample(Grid g,double lon,double lat){double u=(lon-g.lonMin)/(g.lonMax-g.lonMin)*(g.width-1),v=(lat-g.latMin)/(g.latMax-g.latMin)*(g.height-1);int x=Math.Min((int)u,g.width-2),z=Math.Min((int)v,g.height-2),k=z*g.width+x;return Mathf.Lerp(Mathf.Lerp(g.data[k],g.data[k+1],(float)(u-x)),Mathf.Lerp(g.data[k+g.width],g.data[k+g.width+1],(float)(u-x)),(float)(v-z));}
  // Uniform metric geography master: do not deform the country around one settlement.
  const double Lon0=22.112,Lat0=37.027,MPD=111320,Parallel=38.2,PreviewScale=1.0/30.0;
  static readonly double XScale=MPD*Math.Cos(Parallel*Math.PI/180);
  static Vector3 Project(double lon,double lat)=>new Vector3((float)((lon-Lon0)*XScale*PreviewScale),0,(float)((lat-Lat0)*MPD*PreviewScale));
  static (double lon,double lat) Inverse(Vector3 p)=>(Lon0+p.x/(XScale*PreviewScale),Lat0+p.z/(MPD*PreviewScale));
  static Vector2 CityCenter{get{var p=Project(21.922,37.179);return new Vector2(p.x,p.z);}}
  static float Raw(float x,float z){
   var g=Inverse(new Vector3(x,0,z));
   if(!Within(country,g.lon,g.lat))return -900;
   float coarse=Sample(country,g.lon,g.lat);double u=(g.lon-country.lonMin)/(country.lonMax-country.lonMin)*(country.width-1),v=(g.lat-country.latMin)/(country.latMax-country.latMin)*(country.height-1);int ix=Math.Min((int)u,country.width-2),iz=Math.Min((int)v,country.height-2),k=iz*country.width+ix;float mask=Mathf.Lerp(Mathf.Lerp(coast[k],coast[k+1],(float)(u-ix)),Mathf.Lerp(coast[k+country.width],coast[k+country.width+1],(float)(u-ix)),(float)(v-iz))/255f;
   if(mask<.5f&&coarse>=0)coarse=-Mathf.Lerp(1,20,1-mask*2);else if(mask>=.5f&&coarse<0)coarse=Mathf.Lerp(1,8,(mask-.5f)*2);
   if(!Within(region,g.lon,g.lat))return coarse;
   // Blend source RESOLUTION, not a cut-out ground surface. Both sources use the same sea-level datum.
   double edge=Math.Min(Math.Min(g.lon-region.lonMin,region.lonMax-g.lon),Math.Min(g.lat-region.latMin,region.latMax-g.lat));
   float w=Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(edge/.018)));
   return Mathf.Lerp(coarse,Sample(region,g.lon,g.lat),w);
  }
  static float H(float x,float z){float e=Raw(x,z);float y=e<0?Mathf.Min(-1,e/30f):Mathf.Max(.12f,e/30f);var p=new Vector2(x,z);foreach(var lake in lakes){if(p.x<lake.bounds.xMin-58||p.x>lake.bounds.xMax+58||p.y<lake.bounds.yMin-58||p.y>lake.bounds.yMax+58)continue;bool inside=WithinPoly(p,lake.polygon);float d=inside?0:DistEdge(p,lake.polygon);float w=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,58,d));y=Mathf.Lerp(y,Mathf.Min(y,lake.level-.22f),w);}return y;}
  static float[] Axis(float lo,float hi,float mid){
   var r=new List<float>{lo};float x=lo;while(x<hi){float radial=Mathf.Abs(x-mid);float step=Mathf.Lerp(1f,28f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(126.67f,1166.67f,radial)));x=Mathf.Min(x+step,hi);r.Add(x);}return r.ToArray();
  }
  static Mesh Save(string name,Mesh mesh){string p=Dir+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.colors=mesh.colors;old.triangles=mesh.triangles;old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,p);return mesh;}
  static void Tile(float[] xs,float[] zs,int x0,int z0,int x1,int z1){
   int w=x1-x0+1,h=z1-z0+1;var v=new Vector3[w*h];var n=new Vector3[v.Length];var c=new Color[v.Length];bool land=false;
   for(int z=0;z<h;z++)for(int x=0;x<w;x++){float px=xs[x+x0],pz=zs[z+z0],y=H(px,pz);int i=z*w+x;v[i]=new Vector3(px,y,pz);land|=y>=0;float d=Mathf.Lerp(1f,8f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(150f,1300f,Vector2.Distance(new Vector2(px,pz),cc))));n[i]=new Vector3(H(px-d,pz)-H(px+d,pz),d*2,H(px,pz-d)-H(px,pz+d)).normalized;float s=1-n[i].y,e=Raw(px,pz);var geo=Inverse(new Vector3(px,0,pz));float north=Mathf.SmoothStep(0,1,Mathf.InverseLerp(35.0f,41.0f,(float)geo.lat));float cover=Mathf.Clamp01((.30f+.28f*north+.36f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,800,e)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.45f,s)))*(1-.55f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1700,2500,e))));float patch=Mathf.PerlinNoise(px*.0012f+35,pz*.0012f+74);float scrub=Mathf.Lerp(.85f,1.12f,patch);c[i]=new Color(0,cover*scrub,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1300,2200,e))*.51f);}
   if(!land)return;var tri=new List<int>();for(int z=0;z<h-1;z++)for(int x=0;x<w-1;x++){float px=(xs[x+x0]+xs[x+x0+1])*.5f,pz=(zs[z+z0]+zs[z+z0+1])*.5f;int a=z*w+x,b=a+1,cc=a+w,dd=cc+1;tri.AddRange(new[]{a,cc,b,b,cc,dd});}if(tri.Count==0)return;
   string name=$"Unified_Greece_{x0}_{z0}";var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=v,normals=n,colors=c};mesh.SetTriangles(tri,0);mesh.RecalculateBounds();var o=new GameObject(name);o.transform.SetParent(parent,false);o.AddComponent<MeshFilter>().sharedMesh=Save(name,mesh);o.AddComponent<MeshRenderer>().sharedMaterial=pigment;var mc=o.AddComponent<MeshCollider>();mc.sharedMesh=o.GetComponent<MeshFilter>().sharedMesh;colliders.Add(mc);
  }
  static (float,float,float,float) Bounds(){
   var p=new List<Vector3>();for(int i=0;i<=100;i++){double t=i/100.0,lon=country.lonMin+(country.lonMax-country.lonMin)*t,lat=country.latMin+(country.latMax-country.latMin)*t;p.Add(Project(lon,country.latMin));p.Add(Project(lon,country.latMax));p.Add(Project(country.lonMin,lat));p.Add(Project(country.lonMax,lat));}return(p.Min(v=>v.x),p.Max(v=>v.x),p.Min(v=>v.z),p.Max(v=>v.z));
  }
  static void Sea(float x0,float x1,float z0,float z1){
   var old=GameObject.Find("Unified sea surface");if(old)UnityEngine.Object.DestroyImmediate(old);old=GameObject.Find("Distant Aegean and Ionian waters");if(old)UnityEngine.Object.DestroyImmediate(old);
   var go=new GameObject("Unified sea surface");var mesh=new Mesh{name="UnifiedGreeceSea",vertices=new[]{new Vector3(x0,0,z0),new Vector3(x0,0,z1),new Vector3(x1,0,z1),new Vector3(x1,0,z0)},triangles=new[]{0,1,2,0,2,3},normals=Enumerable.Repeat(Vector3.up,4).ToArray()};mesh.RecalculateBounds();go.AddComponent<MeshFilter>().sharedMesh=Save("UnifiedGreeceSea",mesh);
   const int N=1024;var tex=new Texture2D(N,N,TextureFormat.R8,false,true);var bytes=new byte[N*N];var distance=new float[N*N];var depth=new float[N*N];for(int z=0;z<N;z++)for(int x=0;x<N;x++){int i=z*N+x;float e=Raw(Mathf.Lerp(x0,x1,x/(float)(N-1)),Mathf.Lerp(z0,z1,z/(float)(N-1)));distance[i]=e>=0?0:100000f;depth[i]=Mathf.Clamp01(-e/480f);}
   for(int z=0;z<N;z++)for(int x=0;x<N;x++){int i=z*N+x;float d=distance[i];if(x>0)d=Mathf.Min(d,distance[i-1]+1);if(z>0){d=Mathf.Min(d,distance[i-N]+1);if(x>0)d=Mathf.Min(d,distance[i-N-1]+1.414f);if(x<N-1)d=Mathf.Min(d,distance[i-N+1]+1.414f);}distance[i]=d;}
   for(int z=N-1;z>=0;z--)for(int x=N-1;x>=0;x--){int i=z*N+x;float d=distance[i];if(x<N-1)d=Mathf.Min(d,distance[i+1]+1);if(z<N-1){d=Mathf.Min(d,distance[i+N]+1);if(x>0)d=Mathf.Min(d,distance[i+N-1]+1.414f);if(x<N-1)d=Mathf.Min(d,distance[i+N+1]+1.414f);}distance[i]=d;float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(d/16));bytes[i]=(byte)Mathf.RoundToInt(Mathf.Lerp(depth[i]*.35f,1,fade)*255);}
   tex.SetPixelData(bytes,0);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
   string tp=Geo+"UnifiedGreeceSeaDepth.asset";var t=AssetDatabase.LoadAssetAtPath<Texture2D>(tp);if(t){t.Reinitialize(N,N,TextureFormat.R8,false);t.SetPixelData(bytes,0);t.Apply();t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;EditorUtility.SetDirty(t);UnityEngine.Object.DestroyImmediate(tex);}else{AssetDatabase.CreateAsset(tex,tp);t=tex;}
   string mp="Assets/Sigilla/Art/Materials/Realistic/Real_Unified_GreeceSea.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);if(!mat){mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Sigilla/Art/Materials/Realistic/Real_M_Far_Aegean.mat"));AssetDatabase.CreateAsset(mat,mp);}mat.shader=Shader.Find("Sigilla/Geographic Sea Preview");mat.SetTexture("_DepthMap",t);mat.SetVector("_MapRect",new Vector4(x0,z0,x1-x0,z1-z0));mat.SetColor("_BaseColor",new Color(.025f,.12f,.19f));mat.SetColor("_ShallowColor",new Color(.08f,.30f,.32f));EditorUtility.SetDirty(mat);go.AddComponent<MeshRenderer>().sharedMaterial=mat;
  }
  public static string Build(){
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
   country=Read("GreeceLandscapeMaster.meta.json","GreeceLandscapeMaster.heights.bytes");region=Read("MesseniaHistoricalDetail.meta.json","MesseniaHistoricalDetail.heights.bytes");coast=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceLandscapeCoast.bytes").bytes;if(coast.Length!=country.width*country.height)throw new InvalidOperationException("Coast mask size mismatch");cc=CityCenter;ReadLakes();
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.38f,.43f,.50f);RenderSettings.fog=false;
   var sun=new GameObject("Aegean sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.15f;sun.color=new Color(1f,.91f,.75f);sun.transform.rotation=Quaternion.Euler(47,-36,0);sun.shadows=LightShadows.Soft;
   parent=new GameObject("Greece | single geographic height surface").transform;
   pigment=AssetDatabase.LoadAssetAtPath<Material>("Assets/Sigilla/Art/Materials/Realistic/Real_Mainland_Terrain.mat");
   if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets/Sigilla/Art/Models","UnifiedGreece");
   colliders=new List<MeshCollider>();var bound=Bounds();var xs=Axis(bound.Item1,bound.Item2,cc.x);var zs=Axis(bound.Item3,bound.Item4,cc.y);
   AssetDatabase.StartAssetEditing();try{const int S=64;for(int z=0;z<zs.Length-1;z+=S)for(int x=0;x<xs.Length-1;x+=S)Tile(xs,zs,x,z,Mathf.Min(x+S,xs.Length-1),Mathf.Min(z+S,zs.Length-1));}finally{AssetDatabase.StopAssetEditing();}
   Sea(bound.Item1,bound.Item2,bound.Item3,bound.Item4);int lakeCount=RenderLakes();Physics.SyncTransforms();
   EditorSceneManager.SaveScene(scene,Stage);AssetDatabase.SaveAssets();var sv=SceneView.lastActiveSceneView;if(sv){sv.drawGizmos=false;sv.showGrid=false;sv.orthographic=true;sv.cameraSettings.dynamicClip=false;sv.cameraSettings.nearClip=300;sv.cameraSettings.farClip=100000;sv.LookAtDirect(new Vector3((bound.Item1+bound.Item2)*.5f,0,(bound.Item3+bound.Item4)*.5f),Quaternion.Euler(68,0,0),Mathf.Max(bound.Item2-bound.Item1,bound.Item4-bound.Item3)*.51f);sv.Focus();sv.Repaint();}
   return $"{colliders.Count} continuous terrain tiles, {xs.Length} x {zs.Length} adaptive grid, no core/city cutouts, common geographic height function. Uniform geographic authoring preview at 1:30, not the final gameplay mapping. Native source elevations retained. {lakeCount} natural lakes, no buildings. Bounds {bound}";
  }
  public static string RefreshSeaOnly(){country=Read("GreeceLandscapeMaster.meta.json","GreeceLandscapeMaster.heights.bytes");region=Read("MesseniaHistoricalDetail.meta.json","MesseniaHistoricalDetail.heights.bytes");coast=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceLandscapeCoast.bytes").bytes;var b=Bounds();if(!GameObject.Find("Greece | single geographic height surface"))throw new InvalidOperationException("Open unified scene");Sea(b.Item1,b.Item2,b.Item3,b.Item4);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();return "Unified shore-distance/depth preview updated; terrain unchanged";}
  public static string Audit(){
   var root=GameObject.Find("Greece | single geographic height surface");if(!root)throw new InvalidOperationException("Open unified geography scene");
   var samples=new Dictionary<Vector2,Vector3>();int shared=0;float maxH=0;int triangles=0;foreach(var m in root.GetComponentsInChildren<MeshCollider>()){
    var mesh=m.sharedMesh;var v=mesh.vertices;var n=mesh.normals;triangles+=mesh.triangles.Length/3;
    for(int i=0;i<v.Length;i++){var key=new Vector2(v[i].x,v[i].z);if(samples.TryGetValue(key,out var p)){shared++;maxH=Mathf.Max(maxH,Mathf.Abs(p.y-v[i].y));}else samples.Add(key,v[i]);}
   }
   if(shared==0||maxH>.0001f)throw new InvalidOperationException("Broken shared boundaries");
   var locations=new[]{("Messene",21.922,37.179),("Olympus",22.350,40.085),("Athens",23.727,37.983),("Delphi",22.501,38.482),("Sparta",22.430,37.075),("Knossos",25.163,35.298),("Thessaloniki",22.945,40.640)};
   var results=new List<string>();foreach(var q in locations){var p=Project(q.Item2,q.Item3);if(!Physics.Raycast(new Vector3(p.x,6000,p.z),Vector3.down,out var hit,12000))throw new InvalidOperationException("Missing ground "+q.Item1);results.Add(q.Item1+"="+(hit.point.y*30).ToString("F1")+" m source-scale");}
   return $"{shared} shared vertices, maximum height delta {maxH:F6} m, {triangles} terrain triangles; {string.Join(", ",results)}.";
  }
  public static string ShowMessene(){var sv=SceneView.lastActiveSceneView;var p=CityCenter;sv.cameraSettings.dynamicClip=false;sv.cameraSettings.nearClip=.2f;sv.cameraSettings.farClip=3000;sv.LookAtDirect(new Vector3(p.x,13,p.y),Quaternion.Euler(43,-28,0),100f);sv.Focus();sv.Repaint();return "Unified Messene area shown without city insert";}
 }
}
