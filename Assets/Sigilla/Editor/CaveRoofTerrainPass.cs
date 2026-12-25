using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Make the visible landform the actual hillside cap, while retaining cave clearance and cutaway.</summary>
 public static class CaveRoofTerrainPass {
 public static string Apply(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");var world=Object.FindFirstObjectByType<MainlandWorld>();var cut=Object.FindFirstObjectByType<CaveCutaway>();var obj=cut.roof.gameObject;
  var center=world.cave.position;float baseY=center.y;
  var roads=new List<Vector3>();foreach(var name in new[]{"Mainland_Crossroad_to_Cave","Mainland_Cave_to_Boss"}){var g=GameObject.Find(name);if(!g)continue;var v=g.GetComponent<MeshFilter>().sharedMesh.vertices;for(int i=3;i<v.Length;i+=21)roads.Add(v[i]);}
  const int N=64,R=12;var edge=new float[N];var radii=new float[N];float top=baseY+8;
  for(int i=0;i<N;i++){float a=i*2*Mathf.PI/N;float r=20.3f*(1+.07f*Mathf.Sin(3*a)+.035f*Mathf.Cos(7*a));radii[i]=r;var p=center+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r/.92f);float y=world.TryGround(p,out var h)?h.point.y:baseY;
   bool passage=roads.Any(q=>new Vector2(q.x-p.x,q.z-p.z).sqrMagnitude<8.5f);edge[i]=Mathf.Max(y+(passage?3.5f:.075f),baseY+4.8f);top=Mathf.Max(top,edge[i]+1.8f);
  }
  var vtx=new List<Vector3>();var c=new List<Color>();var ix=new List<int>();int layer=(R+1)*N;
  for(int shell=0;shell<2;shell++)for(int j=0;j<=R;j++){float f=j/(float)R;for(int i=0;i<N;i++){
   float a=i*2*Mathf.PI/N,r=radii[i]*f;var p=center+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r/.92f);
   float y=Mathf.Lerp(top,edge[i],Mathf.SmoothStep(0,1,f));y+=.35f*Mathf.Sin(a*4+f*7)*f*(1-f);
   if(world.TryGround(p,out var land)&&roads.Any(q=>new Vector2(q.x-p.x,q.z-p.z).sqrMagnitude<5.3f))y=Mathf.Max(y,land.point.y+3.5f);
   p.y=y-(shell==1?.60f:0);vtx.Add(p);c.Add(new Color(0,.27f,1,1));
  }}
  for(int shell=0;shell<2;shell++)for(int j=0;j<R;j++)for(int i=0;i<N;i++){int a=shell*layer+j*N+i,b=shell*layer+j*N+(i+1)%N,cc=a+N,d=b+N;ix.AddRange(shell==0?new[]{a,b,cc,b,d,cc}:new[]{a,cc,b,b,cc,d});}
  for(int i=0;i<N;i++){int a=R*N+i,b=R*N+(i+1)%N,cc=layer+a,d=layer+b;ix.AddRange(new[]{a,cc,b,b,cc,d});}
  var mesh=obj.GetComponent<MeshFilter>().sharedMesh;mesh.Clear();mesh.SetVertices(vtx);mesh.SetColors(c);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var collider=obj.GetComponent<MeshCollider>();collider.sharedMesh=null;collider.sharedMesh=mesh;
  cut.roof.sharedMaterial=world.ground.GetComponent<MeshRenderer>().sharedMaterial;EditorUtility.SetDirty(mesh);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"Cavern cap shaped into surrounding hill at {top:F1}m, with at least 2.9m ceiling clearance along both mapped passages.";
 }
 }
}
