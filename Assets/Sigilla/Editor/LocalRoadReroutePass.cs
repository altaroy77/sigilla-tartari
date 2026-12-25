using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>After local land grading, replace each steep road with a physically sampled walkable alignment.</summary>
 public static class LocalRoadReroutePass {
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");var world=Object.FindFirstObjectByType<MainlandWorld>();
   var root=GameObject.Find("Continuous overland paths");var messages=new List<string>();
   foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
    var mesh=f.sharedMesh;var v=mesh.vertices;if(v.Length<14)continue;bool reroute=f.name=="Mainland_Port_to_Shore"||f.name=="Mainland_Shore_to_Crossroads"||f.name=="Mainland_Crossroad_to_Cave";
    for(int i=3;i<v.Length;i+=7){var p=f.transform.TransformPoint(v[i]);if(!world.TryGround(p,out var h)||h.normal.y<.65f){reroute=true;break;}}
    if(!reroute)continue;
    var start=f.transform.TransformPoint(v[3]);var end=f.transform.TransformPoint(v[v.Length-4]);float width=Vector3.Distance(v[0],v[6]);
    var path=CountryNetworkPass.FindLocalWalkablePath(world,start,end);if(path==null){messages.Add("Unresolved "+f.name);continue;}
    const int cols=7;var vertices=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();float traveled=0;
    for(int i=0;i<path.Count;i++){
     if(i>0)traveled+=Vector3.Distance(path[i],path[i-1]);var d=path[Mathf.Min(path.Count-1,i+1)]-path[Mathf.Max(0,i-1)];d.y=0;d.Normalize();var side=new Vector3(-d.z,0,d.x);
     for(int j=0;j<cols;j++){float u=j/(float)(cols-1);var p=path[i]+side*(u-.5f)*width;if(world.TryGround(p,out var h))p=h.point;else p=path[i];vertices.Add(f.transform.InverseTransformPoint(p+Vector3.up*.055f));uv.Add(new Vector2(u*width/1.6f,traveled/1.8f));}
    }
    for(int i=0;i<path.Count-1;i++)for(int j=0;j<cols-1;j++){int a=i*cols+j,b=a+1,c=a+cols,d=c+1;ix.AddRange(new[]{a,b,c,b,d,c});}
    mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
    messages.Add(f.name+" "+path.Count+" verified center samples; endpoints "+Vector2.Distance(new Vector2(start.x,start.z),new Vector2(path[0].x,path[0].z)).ToString("F2")+"/"+Vector2.Distance(new Vector2(end.x,end.z),new Vector2(path.Last().x,path.Last().z)).ToString("F2")+"m from previous.");
   }
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return string.Join("\n",messages);
  }
 }
}
