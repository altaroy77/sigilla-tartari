using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools{
 public static class AnimatedEnvironmentPass{
  const string Art="Assets/Sigilla/Art/";
  static Mesh Grid(){const int N=145;var v=new List<Vector3>(N*N);var t=new List<int>();for(int j=0;j<N;j++)for(int i=0;i<N;i++)v.Add(new Vector3(-180+360f*i/(N-1),0,-180+360f*j/(N-1)));for(int j=0;j<N-1;j++)for(int i=0;i<N-1;i++){int a=j*N+i,b=a+1,c=a+N,d=c+1;t.AddRange(new[]{a,c,b,b,c,d});}var m=new Mesh{name="Ocean swell grid"};m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();var path=Art+"Models/Illustrated_Ocean_Grid.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);return old;}AssetDatabase.CreateAsset(m,path);return m;}
  static Texture2D Depth(MeshCollider terrain,float level,string scene){const int N=256;var b=terrain.bounds;float x0=b.min.x,z0=b.min.z,w=b.size.x,h=b.size.z;var pixels=new Color[N*N];var depths=new float[N*N];var dist=new float[N*N];float dx=w/N,dz=h/N,diag=Mathf.Sqrt(dx*dx+dz*dz);
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){float wx=x0+w*(x+.5f)/N,wz=z0+h*(y+.5f)/N;float depth=6;bool land=false;if(terrain.Raycast(new Ray(new Vector3(wx,b.max.y+3,wz),Vector3.down),out var hit,b.size.y+20)){depth=Mathf.Clamp(level-hit.point.y,0,6);land=hit.point.y>=level;}int k=y*N+x;depths[k]=depth;dist[k]=land?0:10000;}
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){int k=y*N+x;float d=dist[k];if(x>0)d=Mathf.Min(d,dist[k-1]+dx);if(y>0){d=Mathf.Min(d,dist[k-N]+dz);if(x>0)d=Mathf.Min(d,dist[k-N-1]+diag);if(x<N-1)d=Mathf.Min(d,dist[k-N+1]+diag);}dist[k]=d;}
   for(int y=N-1;y>=0;y--)for(int x=N-1;x>=0;x--){int k=y*N+x;float d=dist[k];if(x<N-1)d=Mathf.Min(d,dist[k+1]+dx);if(y<N-1){d=Mathf.Min(d,dist[k+N]+dz);if(x>0)d=Mathf.Min(d,dist[k+N-1]+diag);if(x<N-1)d=Mathf.Min(d,dist[k+N+1]+diag);}dist[k]=d;}
   for(int k=0;k<N*N;k++){float depth=Mathf.Clamp(Mathf.Max(depths[k],dist[k]*.62f),0,6);if(dist[k]<=.001f)depth=0;pixels[k]=new(depth/6,depth/6,depth/6,1);}   string path=Art+"Materials/T_Illustrated_Sea_Depth_"+scene+".asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);bool fresh=!tex;if(fresh)tex=new Texture2D(N,N,TextureFormat.RGBA32,false,true);tex.SetPixels(pixels);tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;tex.Apply();if(fresh)AssetDatabase.CreateAsset(tex,path);else EditorUtility.SetDirty(tex);return tex;
  }
  static Material Ocean(string scene,MeshCollider terrain,float level){string name="M_Illustrated_Sea_"+scene;string p=Art+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);bool fresh=!m;if(fresh)m=new Material(Shader.Find("Sigilla/Aegean Water"));m.shader=Shader.Find("Sigilla/Aegean Water");m.SetColor("_BaseColor",new(.045f,.24f,.31f));m.SetColor("_ShallowColor",new(.18f,.61f,.56f));m.SetFloat("_WaveHeight",.11f);var b=terrain.bounds;m.SetVector("_MapRect",new(b.min.x,b.min.z,b.size.x,b.size.z));m.SetTexture("_DepthMap",Depth(terrain,level,scene));if(fresh)AssetDatabase.CreateAsset(m,p);else EditorUtility.SetDirty(m);return m;}
  public static void InstallMainlandOcean(MeshCollider terrain){var existing=GameObject.Find("Illustrated ocean surface");if(!existing)existing=new GameObject("Illustrated ocean surface");existing.transform.position=new(0,-.88f,35);var mf=existing.GetComponent<MeshFilter>();if(!mf)mf=existing.AddComponent<MeshFilter>();mf.sharedMesh=Grid();var mr=existing.GetComponent<MeshRenderer>();if(!mr)mr=existing.AddComponent<MeshRenderer>();mr.sharedMaterial=Ocean("Mainland",terrain,-.88f);AssetDatabase.SaveAssets();}
  public static string Apply(){if(EditorApplication.isPlaying)return "Exit play mode";var grid=Grid();int trees=0,waters=0;
   foreach(string s in new[]{"Haven","Coast","CityRuins","RockyCoast","Cave","Sanctuary","BossTemple"}){
    var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/"+s+".unity");if(s=="Haven"||s=="Coast"||s=="RockyCoast"){
      var old=GameObject.Find("Aegean sea");var previous=GameObject.Find("Illustrated ocean surface");if(previous)Object.DestroyImmediate(previous);
      var col=Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).OrderByDescending(x=>x.bounds.size.x*x.bounds.size.z).FirstOrDefault();
      if(old&&col){var rr=old.GetComponent<Renderer>();float y=rr.bounds.max.y;rr.enabled=false;var obj=new GameObject("Illustrated ocean surface");obj.transform.position=new(0,y,0);obj.AddComponent<MeshFilter>().sharedMesh=grid;obj.AddComponent<MeshRenderer>().sharedMaterial=Ocean(s,col,y);waters++;}
    }
    foreach(var tree in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))if(tree.name=="Wind-shaped olive"||tree.name=="Wind-bent olive tree"||tree.name=="Olive grove expansion"||tree.name=="Sacred cypress"){
      if(!tree.GetComponent<TreeWind>())tree.gameObject.AddComponent<TreeWind>();trees++;
    }
    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");return $"Animated sea grids: {waters}; trees with anchored wind: {trees}.";
  }
 }
}
