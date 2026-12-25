using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Sigilla.EditorTools {
 /// <summary>Actual metre-scale DEM terrain and archaeological position layer. Authoring scene only, not a second gameplay island.</summary>
 public static class HistoricalSiteTerrainStudyPass {
  const string Geo="Assets/Sigilla/Art/Geography/",Models="Assets/Sigilla/Art/Models/",Scenes="Assets/Sigilla/Scenes/Authoring";
  const double Lon=21.922,Lat=37.179,MPD=111320;
  const float Half=1500,Datum=200;const int N=257;
  [Serializable]sealed class Grid{public int width,height;public double lonMin,lonMax,latMin,latMax;}
  static float[] heights;static Grid grid;
  static double XScale=>MPD*Math.Cos(Lat*Math.PI/180);
  static float Sample(double lon,double lat){
   double u=(lon-grid.lonMin)/(grid.lonMax-grid.lonMin)*(grid.width-1),v=(lat-grid.latMin)/(grid.latMax-grid.latMin)*(grid.height-1);
   if(u<0||u>grid.width-1||v<0||v>grid.height-1)throw new InvalidOperationException("Site outside measured DEM");
   int x=Math.Min((int)u,grid.width-2),z=Math.Min((int)v,grid.height-2),k=z*grid.width+x;
   return Mathf.Lerp(Mathf.Lerp(heights[k],heights[k+1],(float)(u-x)),Mathf.Lerp(heights[k+grid.width],heights[k+grid.width+1],(float)(u-x)),(float)(v-z));
  }
  static float Height(float x,float z)=>Sample(Lon+x/XScale,Lat+z/MPD)-Datum;
  static Color Pigment(Vector3 p,Vector3 n){
   // Lower olive-growing plain and exposed limestone hills; no fictional dense forest in excavated civic centre.
   float slope=1-n.y;float h=Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,420,p.y));
   float patch=Mathf.PerlinNoise(p.x*.0012f+35,p.z*.0012f+74);
   float green=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.48f,slope)))*Mathf.Lerp(.77f,.31f,h)*Mathf.Lerp(.72f,1.16f,patch);
   return new Color(0,green,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.55f,slope))*.40f);
  }
  static Mesh BuildMesh(){
   var v=new Vector3[N*N];var n=new Vector3[v.Length];var c=new Color[v.Length];var uv=new Vector2[v.Length];var ix=new int[(N-1)*(N-1)*6];
   float step=Half*2/(N-1);int j=0;
   for(int z=0;z<N;z++)for(int x=0;x<N;x++){int i=z*N+x;float px=-Half+x*step,pz=-Half+z*step;v[i]=new Vector3(px,Height(px,pz),pz);n[i]=new Vector3(Height(px-step,pz)-Height(px+step,pz),2*step,Height(px,pz-step)-Height(px,pz+step)).normalized;c[i]=Pigment(v[i],n[i]);uv[i]=new Vector2(x/(float)(N-1),z/(float)(N-1));if(x<N-1&&z<N-1){int a=i,b=i+1,d=i+N,e=d+1;ix[j++]=a;ix[j++]=d;ix[j++]=b;ix[j++]=b;ix[j++]=d;ix[j++]=e;}}
   var mesh=new Mesh{name="MesseneHistoricalTerrain",indexFormat=IndexFormat.UInt32,vertices=v,normals=n,colors=c,uv=uv,triangles=ix};mesh.RecalculateBounds();
   string path=Models+"MesseneHistoricalTerrain.asset";var original=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(original){EditorUtility.CopySerialized(mesh,original);UnityEngine.Object.DestroyImmediate(mesh);return original;}AssetDatabase.CreateAsset(mesh,path);return mesh;
  }
  static Mesh ContextMesh(string name,float[] xs,float[] zs){
   int w=xs.Length,h=zs.Length;var v=new Vector3[w*h];var n=new Vector3[v.Length];var c=new Color[v.Length];var ix=new int[(w-1)*(h-1)*6];int t=0;float d=Half*2/(N-1);
   for(int z=0;z<h;z++)for(int x=0;x<w;x++){int i=z*w+x;float px=xs[x],pz=zs[z];v[i]=new Vector3(px,Height(px,pz),pz);n[i]=new Vector3(Height(px-d,pz)-Height(px+d,pz),2*d,Height(px,pz-d)-Height(px,pz+d)).normalized;c[i]=Pigment(v[i],n[i]);if(x<w-1&&z<h-1){int a=i,b=i+1,cc=i+w,e=cc+1;ix[t++]=a;ix[t++]=cc;ix[t++]=b;ix[t++]=b;ix[t++]=cc;ix[t++]=e;}}
   var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=v,normals=n,colors=c,triangles=ix};mesh.RecalculateBounds();
   string p=Models+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,p);return mesh;
  }
  static int AddContext(Transform root,Material material){
   // The real city is an inland tile, not an island. Context samples the same source, matches every
   // boundary vertex and normal, and makes the neighboring mountains visible beyond the local site.
   float outer=4300;const int segments=64;float[] core=Enumerable.Range(0,N).Select(i=>-Half+i*Half*2/(N-1)).ToArray();
   float[] low=Enumerable.Range(0,segments+1).Select(i=>Mathf.Lerp(-outer,-Half,i/(float)segments)).ToArray(),high=Enumerable.Range(0,segments+1).Select(i=>Mathf.Lerp(Half,outer,i/(float)segments)).ToArray();
   var all=low.Concat(core.Skip(1)).Concat(high.Skip(1)).ToArray();var parent=new GameObject("Continuous measured surrounding hills");parent.transform.SetParent(root,false);
   var data=new[]{("MesseneContextWest",low,core),("MesseneContextEast",high,core),("MesseneContextSouth",all,low),("MesseneContextNorth",all,high)};
   int count=0;foreach(var band in data){var o=new GameObject(band.Item1);o.transform.SetParent(parent.transform,false);var mesh=ContextMesh(band.Item1,band.Item2,band.Item3);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=material;o.AddComponent<MeshCollider>().sharedMesh=mesh;count+=mesh.vertexCount;}
   return count;
  }
  [Serializable]sealed class SiteLayout {public Street streetStudy;}
  [Serializable]sealed class Street {public string label,source,evidence;public double startLon,startLat,endLon,endLat;public float width;}
  static float AddHistoricalStreet(HistoricalSiteReference r){
   var s=JsonUtility.FromJson<SiteLayout>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaHistoricalLayout.json").text).streetStudy;
   var a=r.GeographicToLocal(s.startLon,s.startLat);var b=r.GeographicToLocal(s.endLon,s.endLat);a.y=b.y=0;var across=Vector3.Cross(Vector3.up,(b-a).normalized);float length=Vector3.Distance(a,b);
   int rows=Mathf.CeilToInt(length/.70f)+1,cols=7;var v=new Vector3[rows*cols];var n=new Vector3[v.Length];var c=new Color[v.Length];var ix=new int[(rows-1)*(cols-1)*6];var tm=r.ground.sharedMesh;var tris=tm.triangles;var tc=tm.colors;var tn=tm.normals;int j=0;float maxSlope=0;
   for(int z=0;z<rows;z++)for(int x=0;x<cols;x++){
    int i=z*cols+x;float offset=(x/(float)(cols-1)-.5f)*s.width;var p=Vector3.Lerp(a,b,z/(float)(rows-1))+across*offset;
    if(!r.TryGround(p,out var h))throw new InvalidOperationException("Historical street outside terrain");
    maxSlope=Mathf.Max(maxSlope,Vector3.Angle(h.normal,Vector3.up));v[i]=h.point+Vector3.up*.045f;int t=h.triangleIndex*3;var bary=h.barycentricCoordinate;c[i]=tc[tris[t]]*bary.x+tc[tris[t+1]]*bary.y+tc[tris[t+2]]*bary.z;c[i].b=1-Mathf.SmoothStep(0,1,Mathf.Abs(offset)/(s.width*.5f));n[i]=(tn[tris[t]]*bary.x+tn[tris[t+1]]*bary.y+tn[tris[t+2]]*bary.z).normalized;
    if(z<rows-1&&x<cols-1){int q=i,qq=i+1,u=i+cols,w=u+1;ix[j++]=q;ix[j++]=u;ix[j++]=qq;ix[j++]=qq;ix[j++]=u;ix[j++]=w;}
   }
   if(maxSlope>22)throw new InvalidOperationException("Study road needs terrain grading: "+maxSlope);var center=(a+b)*.5f;if(r.TryGround(center,out var ch))center=ch.point;r.streetCenter=center;r.streetDirection=(b-a).normalized;r.streetWidth=s.width;r.streetLength=length;
   // Ensure triangle winding faces up for either endpoint direction.
   if(Vector3.Cross(v[ix[1]]-v[ix[0]],v[ix[2]]-v[ix[0]]).y<0)for(int i=0;i<ix.Length;i+=3)(ix[i+1],ix[i+2])=(ix[i+2],ix[i+1]);
   var mesh=new Mesh{name="MesseneHistoricalStreet",vertices=v,normals=n,colors=c,triangles=ix};mesh.RecalculateBounds();
   string path=Models+"MesseneHistoricalStreet.asset";var original=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(original){EditorUtility.CopySerialized(mesh,original);UnityEngine.Object.DestroyImmediate(mesh);mesh=original;}else AssetDatabase.CreateAsset(mesh,path);
   var go=new GameObject("Asklepieion east street | approximate archaeological alignment");go.transform.SetParent(r.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var rr=go.AddComponent<MeshRenderer>();rr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Sigilla/Art/Materials/Realistic/Real_Mainland_Worn_Earth_Trail.mat");rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.enabled=false;
   // Paint the road directly on the geographic ground instead of rendering a raised ribbon.
   string mp="Assets/Sigilla/Art/Materials/Realistic/Real_Messene_SiteTerrain.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);if(!mat){mat=new Material(r.GetComponent<MeshRenderer>().sharedMaterial);AssetDatabase.CreateAsset(mat,mp);}mat.SetFloat("_SiteTrail",1);mat.SetFloat("_SiteTrailWidth",s.width);mat.SetVector("_SiteTrailEnds",new Vector4(a.x,a.z,b.x,b.z));EditorUtility.SetDirty(mat);foreach(var mr in r.GetComponentsInChildren<MeshRenderer>())if(mr!=rr)mr.sharedMaterial=mat;
   return length;
  }
  static HistoricalAtlasWindow.Atlas Atlas(string file)=>JsonUtility.FromJson<HistoricalAtlasWindow.Atlas>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+file).text);
  public static string BuildMessene(){
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
   grid=JsonUtility.FromJson<Grid>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaHistoricalDetail.meta.json").text);var bytes=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaHistoricalDetail.heights.bytes").bytes;
   if(bytes.Length!=grid.width*grid.height*4)throw new InvalidOperationException("DEM length mismatch");heights=new float[grid.width*grid.height];for(int i=0;i<heights.Length;i++)heights[i]=BitConverter.ToInt32(bytes,i*4)*.1f;
   string path=Scenes+"/MesseneTerrain.unity";if(!AssetDatabase.IsValidFolder(Scenes))AssetDatabase.CreateFolder("Assets/Sigilla/Scenes","Authoring");
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var root=new GameObject("Messene | native metre-scale terrain");var reference=root.AddComponent<HistoricalSiteReference>();reference.siteName="Messene";reference.sourceElevation=Geo+"MesseniaHistoricalDetail.meta.json";reference.originLongitude=Lon;reference.originLatitude=Lat;reference.metresPerLongitudeDegree=XScale;reference.metresPerLatitudeDegree=MPD;reference.elevationDatum=Datum;
   var mesh=BuildMesh();root.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Sigilla/Art/Materials/Realistic/Real_Mainland_Terrain.mat");var collider=root.AddComponent<MeshCollider>();collider.sharedMesh=mesh;reference.ground=collider;int contextVertices=AddContext(root.transform,renderer.sharedMaterial);Physics.SyncTransforms();
   var refs=Atlas("GreeceHistoricalAtlas.json").places.Where(p=>new[]{"570479","278785543","287975074","435916987","52154983"}.Contains(p.id)).Concat(Atlas("MesseniaHistoricalLayout.json").places).ToArray();
   var layer=new GameObject("Archaeological references - not reconstructed buildings");layer.transform.SetParent(root.transform,false);var marks=new List<HistoricalSiteReference.Landmark>();var outlines=new List<HistoricalSiteReference.Outline>();
   foreach(var p in refs){
    var pos=reference.GeographicToLocal(p.anchorLongitude,p.anchorLatitude);if(!reference.TryGround(pos,out var hit))throw new InvalidOperationException("Site anchor missing: "+p.title);
    var mark=new GameObject(p.title);mark.transform.SetParent(layer.transform,false);mark.transform.position=hit.point;marks.Add(new HistoricalSiteReference.Landmark{id=p.id,label=p.title,source=p.anchorSource,evidence=p.placementEvidence,longitude=p.anchorLongitude,latitude=p.anchorLatitude,marker=mark.transform});
    if(p.geometryEvidence==null)continue;foreach(var e in p.geometryEvidence){if((e.certainty!="certain"&&p.placementEvidence!="plan_estimate")||e.path==null||e.path.Length<2)continue;var all=new List<Vector3>();for(int i=1;i<e.path.Length;i++){var a=reference.GeographicToLocal(e.path[i-1].lon,e.path[i-1].lat);var b=reference.GeographicToLocal(e.path[i].lon,e.path[i].lat);int samples=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(new(a.x,a.z),new(b.x,b.z))/6));for(int k=0;k<=samples;k++){var q=Vector3.Lerp(a,b,k/(float)samples);if(reference.TryGround(q,out var at))all.Add(at.point+Vector3.up*.25f);}}
     if(all.Count>1)outlines.Add(new HistoricalSiteReference.Outline{label=p.title,source=e.source,evidence=p.placementEvidence,points=all.ToArray()});
    }
   }
   reference.landmarks=marks.ToArray();reference.referenceOutlines=outlines.ToArray();float streetLength=AddHistoricalStreet(reference);
   var sun=new GameObject("Messene afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.35f;sun.color=new Color(1,.93f,.81f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(43,-48,0);
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.53f,.63f,.78f);RenderSettings.ambientEquatorColor=new Color(.43f,.47f,.49f);RenderSettings.ambientGroundColor=new Color(.28f,.24f,.20f);RenderSettings.fog=false;
   // Editor visualization only. No character, model, arena or combat is added to this authoring scene.
   EditorSceneManager.SaveScene(scene,path);AssetDatabase.SaveAssets();var view=SceneView.lastActiveSceneView;if(view){view.drawGizmos=true;view.showGrid=false;view.orthographic=true;view.LookAtDirect(new Vector3(0,200,0),Quaternion.Euler(43,-28,0),2100f);view.Focus();view.Repaint();}
   return $"{mesh.vertexCount} vertices, {mesh.bounds.size.x:F0}x{mesh.bounds.size.z:F0} m terrain at 1:1, elevation {mesh.bounds.min.y+Datum:F0}-{mesh.bounds.max.y+Datum:F0} m, {marks.Count} source anchors and {outlines.Count} source/estimate outlines. {contextVertices} connected surrounding terrain vertices; {streetLength:F1} m terrain-following east street study. Saved authoring terrain only.";
  }
  [InitializeOnLoadMethod]static void InstallLabels(){SceneView.duringSceneGui-=DrawLabels;SceneView.duringSceneGui+=DrawLabels;}
  static string Name(HistoricalSiteReference.Landmark m)=>m.id switch{
   "570479"=>"Мессена","278785543"=>"Стадион и гимнасий","287975074"=>"Святилище Артемиды","435916987"=>"Аркадийские ворота","52154983"=>"Асклепион",
   "messene-theatre"=>"Театр","messene-agora"=>"Агора","messene-north-stoa"=>"Северная стоя","messene-arsinoe"=>"Фонтан Арсинои","messene-queen-temple"=>"Храм Мессаны","messene-iseion"=>"Святилище Исиды и Сараписа",_=>m.label};
  static void DrawLabels(SceneView view){
   if(!view.drawGizmos||Event.current.type!=EventType.Repaint)return;var site=UnityEngine.Object.FindFirstObjectByType<HistoricalSiteReference>();if(!site||site.landmarks==null)return;
   var used=new List<Rect>();var viewport=new Rect(5,5,view.position.width-10,view.position.height-35);var style=new GUIStyle(EditorStyles.miniLabel){normal={textColor=Color.white},fontSize=12};
   Handles.BeginGUI();foreach(var m in site.landmarks.OrderBy(m=>m.evidence=="plan_estimate")){
    if(!m.marker)continue;var p=m.marker.position;float hs=HandleUtility.GetHandleSize(p);
    if(hs>210&&m.id!="570479"&&m.id!="435916987"&&m.id!="278785543"&&m.id!="287975074")continue;
    var q=HandleUtility.WorldToGUIPoint(p+Vector3.up*Mathf.Clamp(hs*.045f,1,16)*2);if(!viewport.Contains(q))continue;
    var label=new GUIContent(Name(m)+(m.evidence=="plan_estimate"?" ≈":""));float w=style.CalcSize(label).x+10;
    foreach(var r in new[]{new Rect(q.x+9,q.y-10,w,19),new Rect(q.x-w-9,q.y-10,w,19),new Rect(q.x+9,q.y-31,w,19),new Rect(q.x-w-9,q.y-31,w,19),new Rect(q.x+9,q.y+11,w,19),new Rect(q.x-w-9,q.y+11,w,19)}){
     if(!viewport.Contains(r.min)||!viewport.Contains(r.max)||used.Any(x=>x.Overlaps(r)))continue;used.Add(r);EditorGUI.DrawRect(r,new Color(.07f,.12f,.10f,.85f));GUI.Label(new Rect(r.x+5,r.y,r.width-5,r.height),label,style);break;
    }
   }Handles.EndGUI();
  }
  [DrawGizmo(GizmoType.Selected|GizmoType.NonSelected)]
  static void DrawPlan(HistoricalSiteReference site,GizmoType gizmoType){
   if(site.referenceOutlines!=null){foreach(var o in site.referenceOutlines)if(o.points?.Length>1){Handles.color=o.evidence=="plan_estimate"?new Color(.83f,.52f,.96f,.95f):new Color(.97f,.71f,.16f,.95f);Handles.DrawAAPolyLine(3,o.points);}}
   if(site.streetWidth>0){
    var p=site.streetCenter;var side=Vector3.Cross(Vector3.up,site.streetDirection).normalized;
    float hs=HandleUtility.GetHandleSize(p);Handles.color=new Color(.18f,.95f,.95f,1);
    if(hs<32){
     var a=p-side*site.streetWidth*.5f+Vector3.up*.35f;var b=p+side*site.streetWidth*.5f+Vector3.up*.35f;
     Handles.DrawAAPolyLine(3,a,b);Handles.DrawLine(a,a+Vector3.up*.55f);Handles.DrawLine(b,b+Vector3.up*.55f);Handles.Label((a+b)*.5f+Vector3.up*.45f,"3,2 м - ширина для макета");
     var human=p+site.streetDirection*4; if(site.TryGround(human,out var h))human=h.point;
     Handles.DrawAAPolyLine(4,human,human+Vector3.up*1.8f);Handles.DrawWireDisc(human+Vector3.up*1.8f,Vector3.forward,.11f);Handles.Label(human+Vector3.up*1.9f,"1,8 м - рост человека");
    }else if(hs<800){
     var a=p+side*35;var b=a+site.streetDirection*100;if(site.TryGround(a,out var aHit)&&site.TryGround(b,out var bHit)){a=aHit.point+Vector3.up*1.3f;b=bHit.point+Vector3.up*1.3f;Handles.DrawAAPolyLine(4,a,b);Handles.DrawLine(a,a+Vector3.up*8);Handles.DrawLine(b,b+Vector3.up*8);Handles.Label((a+b)*.5f+Vector3.up*9,"100 м по горизонтали");}
    }
   }
   if(site.landmarks==null)return;var theatre=site.landmarks.FirstOrDefault(m=>m.id=="messene-theatre");if(theatre!=null&&theatre.marker&&HandleUtility.GetHandleSize(theatre.marker.position)<600){var p=theatre.marker.position;var a=p+Vector3.left*53.415f;var b=p+Vector3.right*53.415f;if(site.TryGround(a,out var ah)&&site.TryGround(b,out var bh)){a=ah.point+Vector3.up*1.5f;b=bh.point+Vector3.up*1.5f;Handles.color=new Color(.18f,.95f,.95f,1);Handles.DrawAAPolyLine(4,a,b);Handles.Label((a+b)*.5f+Vector3.up*35,"106,83 м - ширина театра");}}foreach(var mark in site.landmarks){if(!mark.marker)continue;var p=mark.marker.position;float size=Mathf.Clamp(HandleUtility.GetHandleSize(p)*.045f,1,16);Handles.color=mark.evidence=="plan_estimate"?new Color(.83f,.52f,.96f,1):new Color(.98f,.80f,.36f,1);Handles.DrawWireDisc(p+Vector3.up*.6f,Vector3.up,size*1.1f);Handles.DrawLine(p,p+Vector3.up*size*2);}
  }
 }
}
