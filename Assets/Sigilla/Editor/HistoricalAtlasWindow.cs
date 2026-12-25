using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Sigilla.EditorTools {
 /// <summary>Source-linked editor reference layer on the actual terrain coordinate system. Never spawns gameplay geometry.</summary>
 public sealed class HistoricalAtlasWindow:EditorWindow {
  const string Geo="Assets/Sigilla/Art/Geography/";
  [Serializable] public sealed class Atlas {public Place[] places;public string source,credits,license;}
  [Serializable] public sealed class Place {
   public string id,title,source,precision,placementEvidence,anchorSource;
   public string[] categories,types;public Evidence[] geometryEvidence;
   public float longitude,latitude,anchorLongitude,anchorLatitude,anchorX,anchorZ,anchorAccuracyMeters;
  }
  [Serializable] public sealed class Evidence {public GeoPoint[] path; public string source,certainty,precision;}
  [Serializable] public sealed class GeoPoint {public float lon,lat;}
  [Serializable] sealed class Grid {public int width,height;public float lonMin,lonMax,latMin,latMax;}
  static readonly string[] Categories={"all","settlement","sacred","harbor","architecture","route","site"};
  static readonly string[] Labels={"Все","Поселения","Святилища","Гавани","Сооружения","Пути и перевалы","Археология"};
  static readonly Color[] Colors={Color.white,new(.95f,.77f,.35f),new(.86f,.55f,.97f),new(.33f,.83f,.93f),new(.95f,.46f,.29f),new(.48f,.94f,.59f),new(.76f,.79f,.82f)};
  Atlas atlas;HistoricalCorridorPlanner.Plan corridors;HashSet<string> terrainIssues=new();Grid grid,detailGrid;Texture2D relief,detailRelief;
  string search="";int category;bool reviewedOnly=true;Place selected;Vector2 scroll;
  Place[] visible=Array.Empty<Place>(); Rect crop=new Rect(0,0,1,1);
  [MenuItem("Sigilla/Исторический атлас Греции")]
  public static void Open(){var w=GetWindow<HistoricalAtlasWindow>("Исторический атлас");w.minSize=new Vector2(700,460);w.Show();}
  public static string Describe(){var a=JsonUtility.FromJson<Atlas>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceHistoricalAtlas.json").text);return $"Places: {a.places.Length}; local: {a.places.Count(p=>p.placementEvidence=="local_reference")}; regional: {a.places.Count(p=>p.placementEvidence=="regional_reference")}; research: {a.places.Count(p=>p.placementEvidence=="research_required")}";}
  void OnEnable(){Load();SceneView.duringSceneGui+=DrawReference;}
  void OnDisable(){SceneView.duringSceneGui-=DrawReference;if(relief)DestroyImmediate(relief);}
  void Load(){
   var detailMeta=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaHistoricalDetail.meta.json");detailRelief=AssetDatabase.LoadAssetAtPath<Texture2D>(Geo+"MesseniaHistoricalRelief.png");detailGrid=detailMeta?JsonUtility.FromJson<Grid>(detailMeta.text):null;
   var raw=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceHistoricalAtlas.json");var routes=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaHistoricalCorridors.json");corridors=routes?JsonUtility.FromJson<HistoricalCorridorPlanner.Plan>(routes.text):null;var audit=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceHistoricalAtlasTerrainAudit.json");terrainIssues=audit?new HashSet<string>(JsonUtility.FromJson<HistoricalCorridorPlanner.TerrainAudit>(audit.text).issues.Select(x=>x.id)):new HashSet<string>();
   var meta=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceTerrain.meta.json");
   var bin=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceTerrain.heights.bytes");
   if(!raw||!meta||!bin)return;
   atlas=JsonUtility.FromJson<Atlas>(raw.text);var curated=AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"MesseniaHistoricalLayout.json");if(curated){var extension=JsonUtility.FromJson<Atlas>(curated.text);if(extension?.places!=null)atlas.places=atlas.places.Concat(extension.places).ToArray();}selected=selected==null||string.IsNullOrEmpty(selected.id)?null:atlas.places.FirstOrDefault(p=>p.id==selected.id);grid=JsonUtility.FromJson<Grid>(meta.text);var bytes=bin.bytes;
   if(bytes.Length!=grid.width*grid.height*4)throw new InvalidOperationException("Terrain data mismatch");
   int W=grid.width,H=grid.height;var elevation=new float[W*H];for(int i=0;i<elevation.Length;i++)elevation[i]=BitConverter.ToInt32(bytes,i*4)*.1f;
   var pixels=new Color32[elevation.Length];for(int y=0;y<H;y++)for(int x=0;x<W;x++){
    int i=y*W+x;float e=elevation[i];Color c;
    if(e<0)c=Color.Lerp(new Color(.14f,.38f,.43f),new Color(.045f,.12f,.20f),Mathf.Clamp01(-e/500));
    else{
     c=Color.Lerp(new Color(.48f,.55f,.32f),new Color(.80f,.70f,.52f),Mathf.SmoothStep(0,1,Mathf.Clamp01(e/1850)));
     float dx=elevation[y*W+Mathf.Min(W-1,x+1)]-elevation[y*W+Mathf.Max(0,x-1)];
     float dy=elevation[Mathf.Min(H-1,y+1)*W+x]-elevation[Mathf.Max(0,y-1)*W+x];
     var n=new Vector3(-dx*.00075f,1,-dy*.00075f).normalized;
     float light=Mathf.Clamp(.71f+Vector3.Dot(n,new Vector3(-.6f,.68f,.42f).normalized)*.35f,.48f,1.08f);c*=light;
    }c.a=1;pixels[i]=c;
   }
   if(relief)DestroyImmediate(relief);relief=new Texture2D(W,H,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};relief.SetPixels32(pixels);relief.Apply();
   Filter();
  }
  void Filter(){if(atlas==null)return;visible=atlas.places.Where(p=>(category==0||p.categories.Contains(Categories[category]))&&(!reviewedOnly||p.placementEvidence=="local_reference")&&(string.IsNullOrWhiteSpace(search)||p.title.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0||p.id==search)).OrderBy(p=>p.title,StringComparer.OrdinalIgnoreCase).ToArray();}
  Vector2 MapCoord(Rect r,float lon,float lat){float u=(lon-grid.lonMin)/(grid.lonMax-grid.lonMin),v=(lat-grid.latMin)/(grid.latMax-grid.latMin);return new Vector2(r.x+(u-crop.x)/crop.width*r.width,r.y+(1-(v-crop.y)/crop.height)*r.height);}
  Vector2 MapPoint(Rect r,Place p)=>MapCoord(r,p.anchorLongitude,p.anchorLatitude);
  void ZoomSelected(){if(selected==null)return;float u=Mathf.InverseLerp(grid.lonMin,grid.lonMax,selected.anchorLongitude),v=Mathf.InverseLerp(grid.latMin,grid.latMax,selected.anchorLatitude);float z=Mathf.Max(.0008f,crop.width*.20f);crop=new Rect(Mathf.Clamp(u-z*.5f,0,1-z),Mathf.Clamp(v-z*.5f,0,1-z),z,z);}
  Color Tint(Place p){if(terrainIssues.Contains(p.id))return new Color(1,.15f,.12f,1);int k=Array.IndexOf(Categories,p.categories[0]);return Colors[Mathf.Max(0,k)];}
  void OnGUI(){
   if(atlas==null||!relief){EditorGUILayout.LabelField("Данные атласа не найдены");if(GUILayout.Button("Загрузить"))Load();return;}
   EditorGUILayout.LabelField("Античная Греция • археологические ориентиры",EditorStyles.boldLabel);
   EditorGUILayout.LabelField("Мифологическая эпоха. Яркие метки — локальные ориентиры, бледные требуют проверки.",EditorStyles.wordWrappedMiniLabel);
   EditorGUI.BeginChangeCheck();EditorGUILayout.BeginHorizontal();GUILayout.Label("Поиск",GUILayout.Width(45));search=EditorGUILayout.TextField(search);category=EditorGUILayout.Popup(category,Labels,GUILayout.Width(150));reviewedOnly=GUILayout.Toggle(reviewedOnly,"Источник ≤100 м",GUILayout.Width(145));EditorGUILayout.EndHorizontal();if(EditorGUI.EndChangeCheck()){Filter();scroll=Vector2.zero;if(visible.Length==1)selected=visible[0];}
   var avail=new Rect(5,72,position.width-10,Mathf.Max(220,position.height-78));
   float sidebar=Mathf.Clamp(avail.width*.31f,210,345),mapWidth=avail.width-sidebar-8,mapHeight=avail.height-26;
   float ratio=(grid.lonMax-grid.lonMin)/.00314f/((grid.latMax-grid.latMin)/.0025f);
   float w=Mathf.Min(mapWidth,mapHeight*ratio),h=w/ratio;
   Rect map=new(avail.x+(mapWidth-w)*.5f,avail.y,w,h);
   EditorGUI.DrawRect(new Rect(avail.x,avail.y,mapWidth,mapHeight),new Color(.045f,.065f,.08f));GUI.DrawTextureWithTexCoords(map,relief,crop);
   bool detail=false;
   float left=Mathf.Lerp(grid.lonMin,grid.lonMax,crop.x),right=Mathf.Lerp(grid.lonMin,grid.lonMax,crop.xMax);
   float bottom=Mathf.Lerp(grid.latMin,grid.latMax,crop.y),top=Mathf.Lerp(grid.latMin,grid.latMax,crop.yMax);
   if(detailGrid!=null&&detailRelief&&left>=detailGrid.lonMin&&right<=detailGrid.lonMax&&bottom>=detailGrid.latMin&&top<=detailGrid.latMax){
    Rect local=Rect.MinMaxRect(Mathf.InverseLerp(detailGrid.lonMin,detailGrid.lonMax,left),Mathf.InverseLerp(detailGrid.latMin,detailGrid.latMax,bottom),Mathf.InverseLerp(detailGrid.lonMin,detailGrid.lonMax,right),Mathf.InverseLerp(detailGrid.latMin,detailGrid.latMax,top));GUI.DrawTextureWithTexCoords(map,detailRelief,local);detail=true;
   }
   var shown=visible.Where(p=>map.Contains(MapPoint(map,p))).ToArray();
   if(crop.width<.22f&&Event.current.type==EventType.Repaint){
    Handles.BeginGUI();if(corridors?.routes!=null){foreach(var route in corridors.routes){Handles.color=new Color(.94f,.95f,.50f,.85f);var pts=route.centerline.Select(v=>MapCoord(map,22.112f+v.x*.00314f,37.027f+v.z*.0025f)).ToArray();for(int i=1;i<pts.Length;i++)if(i%3!=0&&map.Contains(pts[i-1])&&map.Contains(pts[i]))Handles.DrawAAPolyLine(2,new Vector3(pts[i-1].x,pts[i-1].y),new Vector3(pts[i].x,pts[i].y));}}foreach(var p in visible){if(p.geometryEvidence==null)continue;foreach(var e in p.geometryEvidence){if(e.path==null||e.path.Length<2||e.certainty!="certain")continue;var pts=e.path.Select(v=>MapCoord(map,v.lon,v.lat)).ToArray();Handles.color=Tint(p);for(int i=1;i<pts.Length;i++)if(map.Contains(pts[i-1])&&map.Contains(pts[i]))Handles.DrawAAPolyLine(2,new Vector3(pts[i-1].x,pts[i-1].y),new Vector3(pts[i].x,pts[i].y));}}Handles.EndGUI();
   }
   foreach(var p in shown){var q=MapPoint(map,p);bool precise=p.placementEvidence=="local_reference";float size=precise?4:p.placementEvidence=="plan_estimate"?5:2.5f;var col=Tint(p);if(!precise)col.a=p.placementEvidence=="plan_estimate"?.92f:.58f;EditorGUI.DrawRect(new Rect(q.x-size/2,q.y-size/2,size,size),col);}
   if(crop.width<.006f)DrawLabels(map,shown);
   if(selected!=null&&map.Contains(MapPoint(map,selected))){var q=MapPoint(map,selected);EditorGUI.DrawRect(new Rect(q.x-4,q.y-4,8,8),Color.white);if(crop.width>=.006f)GUI.Label(new Rect(Mathf.Min(q.x+7,map.xMax-125),q.y-19,140,21),selected.title,EditorStyles.boldLabel);}
   if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&map.Contains(Event.current.mousePosition)){
    var p=visible.OrderBy(p=>(MapPoint(map,p)-Event.current.mousePosition).sqrMagnitude).FirstOrDefault();if(p!=null&&(MapPoint(map,p)-Event.current.mousePosition).sqrMagnitude<100){selected=p;Repaint();Event.current.Use();}
   }
   GUI.Label(new Rect(avail.x,avail.y+mapHeight+2,mapWidth,21),$"Метки в кадре: {shown.Length} / {atlas.places.Length}  •  ширина {(right-left)*111.32f*Mathf.Cos((bottom+top)*.5f*Mathf.Deg2Rad):F1} км  •  {(detail?"детальный рельеф":"карта страны")}",EditorStyles.miniLabel);
   GUILayout.BeginArea(new Rect(avail.x+mapWidth+8,avail.y,sidebar,avail.height));
   if(GUILayout.Button("Вся Греция"))crop=new Rect(0,0,1,1);
   if(selected!=null){
    EditorGUILayout.LabelField(selected.title,EditorStyles.boldLabel);
    EditorGUILayout.LabelField(string.Join(", ", selected.types),EditorStyles.wordWrappedMiniLabel);
    EditorGUILayout.LabelField($"{selected.anchorLatitude:F5}° N · {selected.anchorLongitude:F5}° E");
    EditorGUILayout.LabelField(selected.placementEvidence=="local_reference"?"Локальный источник ≤100 м":selected.placementEvidence=="regional_reference"?"Региональный ориентир ≤1 км":selected.placementEvidence=="plan_estimate"?"Приблизительная отметка по плану раскопок":"Нужна проверка координат",EditorStyles.wordWrappedMiniLabel);
    if(terrainIssues.Contains(selected.id))EditorGUILayout.HelpBox("Точка попала в воду или за пределы физического рельефа. Требуется уточнение береговой линии/масштаба, координата сохранена.",MessageType.Warning);if(selected.anchorAccuracyMeters>=0)EditorGUILayout.LabelField($"Точность источника: {selected.anchorAccuracyMeters:F0} м");
    if(GUILayout.Button("Открыть источник"))Application.OpenURL(selected.anchorSource);
    if(GUILayout.Button("Приблизить место на карте"))ZoomSelected();if(GUILayout.Button("Показать место на рельефе"))Frame(selected);
   }else EditorGUILayout.HelpBox("Выбери метку или объект в списке. Точное положение сооружений уточняется по плану раскопок.",MessageType.Info);
   EditorGUILayout.Space();scroll=EditorGUILayout.BeginScrollView(scroll);
   foreach(var p in shown.Take(180)){if(GUILayout.Button(p.title, p==selected?EditorStyles.toolbarButton:EditorStyles.miniButton,GUILayout.MaxWidth(sidebar-19))){selected=p;Repaint();}}
   if(shown.Length>180)EditorGUILayout.LabelField("Уточни поиск для остальных объектов.",EditorStyles.wordWrappedMiniLabel);
   EditorGUILayout.EndScrollView();GUILayout.EndArea();
  }
  void DrawLabels(Rect map,Place[] shown){
   var used=new List<Rect>();var style=new GUIStyle(EditorStyles.miniLabel){normal={textColor=Color.white},fontSize=11};
   var ordered=shown.OrderByDescending(p=>p==selected).ThenByDescending(p=>p.placementEvidence=="plan_estimate"||p.placementEvidence=="local_reference").ToArray();
   foreach(var p in ordered.Take(20)){
    var q=MapPoint(map,p);var text=new GUIContent(p.title);float w=Mathf.Min(205,style.CalcSize(text).x+7);
    var candidates=new[]{new Rect(q.x+9,q.y-9,w,17),new Rect(q.x-w-9,q.y-9,w,17),new Rect(q.x+9,q.y-28,w,17),new Rect(q.x-w-9,q.y-28,w,17),new Rect(q.x+9,q.y+10,w,17),new Rect(q.x-w-9,q.y+10,w,17),new Rect(q.x+9,q.y-45,w,17),new Rect(q.x-w-9,q.y-45,w,17)};
    foreach(var r in candidates){
     if(!map.Contains(r.min)||!map.Contains(r.max)||used.Any(b=>b.Overlaps(r)))continue;
     used.Add(r);if(Event.current.type==EventType.Repaint){Handles.BeginGUI();Handles.color=Tint(p);Handles.DrawLine(q,new Vector3(Mathf.Clamp(q.x,r.xMin,r.xMax),r.center.y));Handles.EndGUI();}
     EditorGUI.DrawRect(r,new Color(.09f,.13f,.13f,.84f));GUI.Label(new Rect(r.x+3,r.y,r.width-3,r.height),text,style);break;
    }
   }
  }
  void DrawReference(SceneView view){
   if(selected==null||string.IsNullOrEmpty(selected.id)||EditorApplication.isPlaying)return;
   var world=FindFirstObjectByType<MainlandWorld>();if(!world)return;
   if(corridors?.routes!=null){Handles.color=new Color(.92f,.84f,.30f,.85f);foreach(var route in corridors.routes)if(route.origin==selected.id||route.destination==selected.id)Handles.DrawAAPolyLine(3,route.centerline.Select(v=>v+Vector3.up*.10f).ToArray());}var p=ReferencePosition(selected,world,out var land);
   Handles.color=land?new Color(.97f,.72f,.28f,1):new Color(.95f,.38f,.25f,1);
   float size=Mathf.Clamp(HandleUtility.GetHandleSize(p)*.075f,.35f,8);
   Handles.DrawWireDisc(p+Vector3.up*.15f,Vector3.up,size*2);
   Handles.DrawLine(p,p+Vector3.up*size*4);
   Handles.Label(p+Vector3.up*size*4,selected.title+" ("+(selected.placementEvidence=="research_required"||selected.placementEvidence=="plan_estimate"?"reference only":"archaeological reference")+")");
  }
  public static Vector3 ReferencePosition(Place p,MainlandWorld world,out bool onLand){
   var pos=new Vector3(p.anchorX,0,p.anchorZ);onLand=false;if(world&&world.TryGround(pos,out var hit)){pos.y=hit.point.y;onLand=hit.point.y>=-.54f;}return pos;
  }
  static void Frame(Place p){
   if(EditorApplication.isPlaying)return;
   var world=FindFirstObjectByType<MainlandWorld>();if(!world){EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=FindFirstObjectByType<MainlandWorld>();}
   var pos=ReferencePosition(p,world,out var land);var view=SceneView.lastActiveSceneView;if(view){view.LookAtDirect(pos,Quaternion.Euler(54,-25,0),35f);view.Focus();view.Repaint();}
   if(!land)Debug.LogWarning("Historical reference is not on current physical land: "+p.title+". Review coastline/scale; do not silently move it.");
  }
 }
}
