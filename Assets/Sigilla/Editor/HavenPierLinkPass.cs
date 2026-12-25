using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Join the old descent to the actual pier with a solid graded causeway.</summary>
 public static class HavenPierLinkPass {
  const string Art="Assets/Sigilla/Art/";
  static Mesh Save(string name,Mesh mesh){string p=Art+"Models/"+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(previous){EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);return previous;}AssetDatabase.CreateAsset(mesh,p);return mesh;}
  public static string Apply()=>ApplyFrom(-22.46f,false);
  public static string SmoothFinalDescent()=>ApplyFrom(-19.1f,true);
  static string ApplyFrom(float joinZ,bool gradeApproach){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");
   var road=GameObject.Find("Winding footpath to landing");var f=road.GetComponent<MeshFilter>();var old=f.sharedMesh;
   var prior=GameObject.Find("Stone landing approach - solid connection");var priorMat=prior?prior.GetComponent<MeshRenderer>().sharedMaterial:null;if(prior)Object.DestroyImmediate(prior);
   var before=old.vertices;var uvOld=old.uv;const int cols=11;int rows=before.Length/cols;
   int join=Enumerable.Range(0,rows).OrderBy(i=>Mathf.Abs(road.transform.TransformPoint(before[i*cols+5]).z-joinZ)).First();
   var start=road.transform.TransformPoint(before[join*cols+5]);var end=new Vector3(-.50f,-.78f,-26.44f);
   var vertices=new List<Vector3>();var uv=new List<Vector2>();for(int i=0;i<=(join+1)*cols-1;i++){vertices.Add(before[i]);uv.Add(uvOld.Length==before.Length?uvOld[i]:new Vector2(i%cols/(float)(cols-1),i/cols*.1f));}
   float length=Vector2.Distance(new Vector2(start.x,start.z),new Vector2(end.x,end.z));
   int segments=Mathf.Max(22,Mathf.CeilToInt(length/.16f));var cap=new List<Vector3>();var capUV=new List<Vector2>();
   for(int i=0;i<=segments;i++){float t=i/(float)segments;
    // The entire ramp stays above the dredged basin and meets the existing deck, not the water.
    var p=Vector3.Lerp(start,end,t);p.y=Mathf.Lerp(start.y,end.y,t);float width=Mathf.Lerp(2.30f,1.58f,Mathf.SmoothStep(0,1,t));
    for(int j=0;j<cols;j++){float u=j/(float)(cols-1);var q=p+new Vector3((u-.5f)*width,0,0);
     if(i==0)q=road.transform.TransformPoint(before[join*cols+j]);else if(t<.25f){var edge=road.transform.TransformPoint(before[join*cols+j]).y-start.y;q.y+=Mathf.Lerp(edge,0,Mathf.SmoothStep(0,1,t/.25f));}
     cap.Add(q-Vector3.up*.015f);capUV.Add(new Vector2(u*width/1.6f,uv.Last().y+t*length/1.8f));
     if(i>0){vertices.Add(road.transform.InverseTransformPoint(q));uv.Add(new Vector2(u*width/1.6f,uv[(join+1)*cols-1].y+t*length/1.8f));}
    }
   }
   var ix=new List<int>();int wholeRows=vertices.Count/cols;for(int i=0;i<wholeRows-1;i++)for(int j=0;j<cols-1;j++){int a=i*cols+j,b=a+1,c=a+cols,d=c+1;ix.AddRange(new[]{a,b,c,b,d,c});}
   // Original road direction runs toward negative z and its old cross-section orientation may be mirrored.
   for(int i=0;i<ix.Count;i+=3){var a0=vertices[ix[i]];var b0=vertices[ix[i+1]];var c0=vertices[ix[i+2]];if(Vector3.Cross(b0-a0,c0-a0).y<0){int x=ix[i+1];ix[i+1]=ix[i+2];ix[i+2]=x;}}
   var top=new Mesh{name="Winding landing footway - repaired",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};top.SetVertices(vertices);top.SetUVs(0,uv);top.SetTriangles(ix,0);top.RecalculateNormals();top.RecalculateBounds();f.sharedMesh=Save("Winding_footpath_to_landing_Paved",top);
   // Independent structural mesh follows the pavers, with walls down to the physical bed.
   var vv=new List<Vector3>(cap);var ti=new List<int>();int capCount=cap.Count;
   for(int i=0;i<segments;i++)for(int j=0;j<cols-1;j++){int a=i*cols+j,b=a+1,c=a+cols,d=c+1;ti.AddRange(new[]{a,b,c,b,d,c});}
   for(int i=0;i<ti.Count;i+=3){if(Vector3.Cross(vv[ti[i+1]]-vv[ti[i]],vv[ti[i+2]]-vv[ti[i]]).y<0){int x=ti[i+1];ti[i+1]=ti[i+2];ti[i+2]=x;}}
   var terrain=GameObject.Find("Continuous sculpted limestone massif").GetComponent<MeshCollider>();
   if(gradeApproach){var tm=terrain.sharedMesh;var gv=tm.vertices;for(int i=0;i<gv.Length;i++){var p=terrain.transform.TransformPoint(gv[i]);float t=Mathf.InverseLerp(start.z,end.z,p.z);if(p.z>start.z||p.z<end.z)continue;var center=Vector3.Lerp(start,end,t);float width=Mathf.Lerp(2.30f,1.58f,Mathf.SmoothStep(0,1,t));float shoulder=Mathf.Abs(p.x-center.x)-width*.5f;float weight=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,2.4f,shoulder)))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.12f,t));float topY=center.y-.15f;if(p.y>topY&&weight>0)p.y=Mathf.Lerp(p.y,topY,weight);float notchX=Mathf.Abs(p.x+1.1f),notchZ=Mathf.Abs(p.z+22.4f);float notch=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.0f,2.4f,notchX)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,2.2f,notchZ)));if(notch>0&&p.y>-.95f)p.y=Mathf.Max(-.95f,p.y-2f*notch);gv[i]=terrain.transform.InverseTransformPoint(p);}tm.vertices=gv;tm.RecalculateNormals();tm.RecalculateBounds();terrain.sharedMesh=null;terrain.sharedMesh=tm;EditorUtility.SetDirty(tm);Physics.SyncTransforms();}
   for(int i=0;i<=segments;i++)for(int j=0;j<2;j++){var q=cap[i*cols+(j==0?0:cols-1)];float lower=-2.7f;if(terrain.Raycast(new Ray(q+Vector3.up*5,Vector3.down),out var h,20))lower=Mathf.Min(q.y-.12f,h.point.y-.08f);vv.Add(new Vector3(q.x,lower,q.z));}
   for(int i=0;i<segments;i++){int a=i*cols,b=(i+1)*cols,aa=capCount+2*i,bb=aa+2;ti.AddRange(new[]{a,aa,b,b,aa,bb});a+=cols-1;b+=cols-1;aa++;bb++;ti.AddRange(new[]{a,b,aa,b,bb,aa});}
   int s0=0,s1=cols-1,e0=segments*cols,e1=e0+cols-1;ti.AddRange(new[]{s0,s1,capCount,s1,capCount+1,capCount,e0,capCount+2*segments,e1,e1,capCount+2*segments,capCount+2*segments+1});
   var solid=new Mesh{name="Pier approach foundations",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};solid.SetVertices(vv);solid.SetTriangles(ti,0);solid.RecalculateNormals();solid.RecalculateBounds();
   var ramp=new GameObject("Stone landing approach - solid connection");var mf=ramp.AddComponent<MeshFilter>();mf.sharedMesh=Save("Haven_Pier_Approach_Solid",solid);var mr=ramp.AddComponent<MeshRenderer>();mr.sharedMaterial=priorMat??AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Limestone.mat")??road.GetComponent<MeshRenderer>().sharedMaterial;ramp.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return $"Pier approach spans {length:F2} m from dry path directly onto the existing deck, with continuous solid collision and stone paving.";
  }
 }
}
