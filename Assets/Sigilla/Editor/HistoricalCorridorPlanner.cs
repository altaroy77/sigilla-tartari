using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Sigilla.EditorTools {
 /// <summary>Produces a physically verified planning corridor between source anchors. No historical alignment is asserted.</summary>
 public static class HistoricalCorridorPlanner {
  const string Geo="Assets/Sigilla/Art/Geography/";
  [Serializable]public sealed class Plan {public string policy; public Corridor[] routes;}
  [Serializable]public sealed class Corridor {public string origin,destination,evidence,source;public float startOffset,endOffset;public Vector3[] centerline;}
  [Serializable]public sealed class TerrainAudit {public int localReferences,landReferences;public TerrainIssue[] issues;}
  [Serializable]public sealed class TerrainIssue {public string id,title,status;public Vector3 projectedPosition;}
  public static string Audit(){
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
   var world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();
   if(!world){EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();}
   var data=JsonUtility.FromJson<HistoricalAtlasWindow.Atlas>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceHistoricalAtlas.json").text);
   var local=data.places.Where(p=>p.placementEvidence=="local_reference").ToArray();
   var issues=local.Select(p=>{var pos=HistoricalAtlasWindow.ReferencePosition(p,world,out var land);return land?null:new TerrainIssue{id=p.id,title=p.title,status="source anchor intersects water or missing terrain; review before world placement",projectedPosition=pos};}).Where(x=>x!=null).ToArray();
   var audit=new TerrainAudit{localReferences=local.Length,landReferences=local.Length-issues.Length,issues=issues};
   File.WriteAllText(Geo+"GreeceHistoricalAtlasTerrainAudit.json",JsonUtility.ToJson(audit,true));
   AssetDatabase.ImportAsset(Geo+"GreeceHistoricalAtlasTerrainAudit.json");
   return $"Local reference anchors: {local.Length}; on game land: {audit.landReferences}; terrain review required: {issues.Length}. No coordinate moved.";
  }
  public static string Build(){
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
   var world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();
   if(!world){EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();}
   var data=JsonUtility.FromJson<HistoricalAtlasWindow.Atlas>(AssetDatabase.LoadAssetAtPath<TextAsset>(Geo+"GreeceHistoricalAtlas.json").text);
   Corridor Route(string a,string b,string evidence,string source){
    var start=HistoricalAtlasWindow.ReferencePosition(data.places.Single(p=>p.id==a),world,out var aLand);
    var end=HistoricalAtlasWindow.ReferencePosition(data.places.Single(p=>p.id==b),world,out var bLand);
    if(!aLand||!bLand)throw new InvalidOperationException("Historical source off game terrain; do not silently relocate");
    var path=CountryNetworkPass.FindLocalWalkablePath(world,start,end);
    if(path==null||path.Count<2)throw new InvalidOperationException("No walkable corridor "+a+" "+b);
    float begin=Vector3.Distance(path[0],start),finish=Vector3.Distance(path.Last(),end);
    if(begin>1||finish>1)throw new InvalidOperationException("Corridor endpoints shifted more than 1 game metre");
    for(int i=1;i<path.Count;i++)if(!world.CanWalk(path[i-1],path[i],null))throw new InvalidOperationException("Unwalkable corridor sample");
    return new Corridor{origin=a,destination=b,evidence=evidence,source=source,startOffset=begin,endOffset=finish,centerline=path.ToArray()};
   }
   var plan=new Plan{policy="Planning only; physically traversable game-terrain centreline; not a surveyed ancient road. Existing gameplay roads are unchanged.",routes=new[]{
    Route("570596","570733","Connection described by Pausanias 4.31; alignment reconstructed, not known","https://www.theoi.com/Text/Pausanias4B.html"),
    Route("570733","570479","Proposed game connection between historical settlements; actual ancient alignment not established","https://www.efamess.gr/en/pois/archaia-thouria/")}};
   File.WriteAllText(Geo+"MesseniaHistoricalCorridors.json",JsonUtility.ToJson(plan,true));AssetDatabase.ImportAsset(Geo+"MesseniaHistoricalCorridors.json");
   return string.Join("; ",plan.routes.Select(r=>$"{r.origin}-{r.destination}: {r.centerline.Length} walkable samples, offsets {r.startOffset:F2}/{r.endOffset:F2} m"));
  }
 }
}
