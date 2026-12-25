using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 public static class WildGroundCoverPass {
 const string Art="Assets/Sigilla/Art/";
 sealed class Batch{public List<Vector3> v=new();public List<Color> c=new();public List<int> idx=new();
  public void Tri(Vector3 a,Vector3 b,Vector3 d,Color ca,Color cb,Color cd){int s=v.Count;v.Add(a);v.Add(b);v.Add(d);c.Add(ca);c.Add(cb);c.Add(cd);idx.Add(s);idx.Add(s+1);idx.Add(s+2);}
 }
 static float FlatSq(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
 static float Near(Vector3 p,List<Vector3> list){float d=float.MaxValue;foreach(var q in list)d=Mathf.Min(d,FlatSq(p,q));return Mathf.Sqrt(d);}
 static Mesh Save(string name,Batch b){string path=Art+"Models/"+name+".asset";var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.SetVertices(b.v);m.SetColors(b.c);m.SetTriangles(b.idx,0);m.RecalculateNormals();m.RecalculateBounds();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(m,existing);Object.DestroyImmediate(m);return existing;}AssetDatabase.CreateAsset(m,path);return m;}
 static Vector3 Right(float angle)=>new(Mathf.Cos(angle),0,Mathf.Sin(angle));
 static float Between(System.Random r,float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());
 public static string Apply(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");
  var world=Object.FindFirstObjectByType<MainlandWorld>();
  var r=new System.Random(8619);var roots=GameObject.Find("Wild ground cover - varied hand-painted silhouettes");if(roots)Object.DestroyImmediate(roots);
  var parent=new GameObject("Wild ground cover - varied hand-painted silhouettes");
  var road=new List<Vector3>();foreach(var mf in GameObject.Find("Continuous overland paths").GetComponentsInChildren<MeshFilter>()){var a=mf.sharedMesh.vertices;for(int i=3;i<a.Length;i+=21)road.Add(mf.transform.TransformPoint(a[i]));}
  var centers=new List<Vector3>{world.harbor.position,world.city.position,world.shore.position,world.grove.position,world.cave.position,world.boss.position};var byTile=new Dictionary<Vector2Int,Batch>();var check=new Collider[10];int clumps=0;
  Physics.SyncTransforms();
  for(int z=-54;z<169;z+=2)for(int x=-80;x<80;x+=2){
    var p=new Vector3(x+Between(r,.15f,1.85f),0,z+Between(r,.15f,1.85f));float roadDistance=Near(p,road),area=Near(p,centers);
    if(roadDistance<1.6f||roadDistance>20&&area>26||FlatSq(p,world.cave.position)<110||!world.TryGround(p,out var h)||h.point.y<.37f||h.normal.y<.80f)continue;
    p=h.point;if(area<4.8f||r.NextDouble()>(roadDistance<5?.45:.20))continue;
    int count=Physics.OverlapSphereNonAlloc(p+Vector3.up*.23f,.23f,check,~0,QueryTriggerInteraction.Ignore);bool blocked=false;for(int i=0;i<count;i++)if(check[i]&&check[i]!=world.ground&&!(check[i] is CharacterController)){blocked=true;break;}if(blocked)continue;
    var tile=new Vector2Int(Mathf.FloorToInt(p.x/20),Mathf.FloorToInt(p.z/20));if(!byTile.TryGetValue(tile,out var batch)){batch=new Batch();byTile.Add(tile,batch);}
    float fertility=Mathf.Clamp01((h.point.y-.5f)/5f);bool dry=h.point.y<1.8f||r.NextDouble()>.44f+fertility*.35f;
    Color root= dry?new Color(.25f,.235f,.12f,0):new Color(.16f,.24f,.10f,0);
    Color tip= dry?new Color(.67f,.55f,.29f,1):new Color(.49f,.59f,.24f,1);
    float radius=Between(r,.13f,.42f),height=Between(r,.16f,.56f);int blades=r.Next(6,15);
    for(int j=0;j<blades;j++){
      float a=Between(r,0,Mathf.PI*2);var dir=Right(a);var side=Right(a+Mathf.PI/2);var basePoint=p+dir*Between(r,.01f,radius);if(!world.TryGround(basePoint,out var bladeHit))continue;basePoint=bladeHit.point+Vector3.up*.015f;
      float t=height*Between(r,.6f,1.18f),w=Between(r,.024f,.053f);var knot=basePoint+Vector3.up*t*.56f+dir*t*.13f;var end=basePoint+Vector3.up*t+dir*t*Between(r,.35f,.7f);var mid=Color.Lerp(root,tip,.6f);mid.a=.55f;
      batch.Tri(basePoint-side*w,basePoint+side*w,knot-side*w*.65f,root,root,mid);batch.Tri(basePoint+side*w,knot+side*w*.65f,knot-side*w*.65f,root,mid,mid);batch.Tri(knot-side*w*.65f,knot+side*w*.65f,end,mid,mid,tip);
      if(!dry&&j%5==0&&r.NextDouble()<.25){var flowerRoot=end;var petal=new Color(.64f,.48f,.65f,1);var gold=new Color(.82f,.66f,.31f,1);for(int k=0;k<4;k++){var o=Right(a+k*Mathf.PI/2);var s=Right(a+(k+.5f)*Mathf.PI/2);batch.Tri(flowerRoot,flowerRoot+o*.045f+Vector3.up*.035f,flowerRoot+s*.045f+Vector3.up*.035f,gold,petal,petal);}}
    }
    clumps++;
  }
  var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Illustrated_Grass.mat");foreach(var pair in byTile){string name="WildGroundCover_"+(pair.Key.x+20)+"_"+(pair.Key.y+20);var go=new GameObject(name);go.transform.SetParent(parent.transform);go.AddComponent<MeshFilter>().sharedMesh=Save(name,pair.Value);var rr=go.AddComponent<MeshRenderer>();rr.sharedMaterial=material;rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.receiveShadows=false;}
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return clumps+" unique tufts and wild flowers; "+byTile.Count+" batched regions, wind-animated, no walkable path obstruction.";
 }
 }
}
