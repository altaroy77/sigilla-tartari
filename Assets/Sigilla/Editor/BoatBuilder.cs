using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static class BoatBuilder
 {
  const string Art="Assets/Sigilla/Art/";
  static Material Mat(string n,Color c){string p=Art+"Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.13f);EditorUtility.SetDirty(m);return m;}
  static GameObject Box(string n,Transform p,Vector3 at,Vector3 size,Material m,Quaternion rot=default){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=at;g.transform.localScale=size;if(rot!=default)g.transform.localRotation=rot;g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
  static GameObject Rod(string n,Transform p,Vector3 a,Vector3 b,float dia,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=(a+b)*.5f;g.transform.localScale=new(dia,(b-a).magnitude*.5f,dia);g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
  static float Width(float z)=>.87f*Mathf.Pow(Mathf.Max(.035f,1-Mathf.Pow(Mathf.Abs(z)/2.64f,2.1f)),.64f);
  static float Rim(float z)=>.32f+.22f*Mathf.Pow(Mathf.Abs(z)/2.6f,3.8f);
  static Mesh Hull(){
   const int N=28,K=16;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>[] {new(),new(),new(),new()};
   for(int layer=0;layer<2;layer++)for(int j=0;j<=N;j++){
    float z=-2.6f+5.2f*j/N;
    for(int k=0;k<=K;k++){
     float theta=-Mathf.PI*.5f+Mathf.PI*k/K;float width=Width(z)-(layer==1?.047f:0);float draft=.58f+.09f*Mathf.Sin((z+2.6f)/5.2f*Mathf.PI);
     float y=Rim(z)-Mathf.Cos(theta)*draft+(layer==1?.048f:0);
     v.Add(new(Mathf.Sin(theta)*width,y,z));uv.Add(new(j/(float)N,k/(float)K));
    }
   }
   int count=(N+1)*(K+1);
   for(int layer=0;layer<2;layer++)for(int j=0;j<N;j++)for(int k=0;k<K;k++){
     int a=layer*count+j*(K+1)+k,b=a+1,c=a+K+1,d=c+1;
     int mat=layer==1?3:(k/2)%3;
     if(layer==0)t[mat].AddRange(new[]{a,b,c,b,d,c});else t[mat].AddRange(new[]{a,c,b,b,c,d});
   }
   for(int j=0;j<N;j++)foreach(int k in new[]{0,K}){int a=j*(K+1)+k,b=a+K+1,c=a+count,d=b+count;if(k==0)t[3].AddRange(new[]{a,c,b,b,c,d});else t[3].AddRange(new[]{a,b,c,b,d,c});}
   // Bow and stern end rims close the shell while keeping the open interior.
   for(int end=0;end<=N;end+=N)for(int k=0;k<K;k++){int a=end*(K+1)+k,b=a+1,c=a+count,d=b+count;if(end==0)t[3].AddRange(new[]{a,b,c,b,d,c});else t[3].AddRange(new[]{a,c,b,b,c,d});}
   var mesh=new Mesh{name="Haven_rowboat_hull"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=4;for(int i=0;i<4;i++)mesh.SetTriangles(t[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
   var path=Art+"Models/Haven_rowboat_hull.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;
  }
  static Mesh FalseBottom(){
   const int N=28;const float deck=.08f;var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>[] {new(),new()};
   for(int j=0;j<=N;j++){
    float z=-2.6f+5.2f*j/N;float draft=.58f+.09f*Mathf.Sin((z+2.6f)/5.2f*Mathf.PI);
    float cosine=Mathf.Clamp01((Rim(z)+.048f-deck)/draft);
    float w=(Width(z)-.047f)*Mathf.Sqrt(1-cosine*cosine)+.018f;
    v.Add(new(-w,deck,z));v.Add(new(w,deck,z));uv.Add(new(0,j/(float)N));uv.Add(new(1,j/(float)N));
   }
   for(int j=0;j<N;j++){int a=j*2,b=a+1,c=a+2,d=c+1;tris[(j/3)%2].AddRange(new[]{a,c,b,b,c,d});}
   // Visible internal floorboards run across the hull, below the benches and above the waterline.
   var mesh=new Mesh{name="Haven_rowboat_floor"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=2;for(int i=0;i<2;i++)mesh.SetTriangles(tris[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
   var path=Art+"Models/Haven_rowboat_floor.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;
  }
  public static GameObject MakeBoat(string n,Vector3 world,Quaternion orientation){
   var a=Mat("M_Boat_oak_light",new(.40f,.25f,.13f));var b=Mat("M_Boat_oak",new(.31f,.19f,.10f));var c=Mat("M_Boat_oak_dark",new(.25f,.15f,.08f));var inside=Mat("M_Boat_inner",new(.45f,.32f,.18f));
   var rope=Mat("M_Mooring_hemp",new(.65f,.50f,.30f));var trim=Mat("M_Boat_tar",new(.12f,.15f,.12f));
   var g=new GameObject(n);g.transform.position=world;g.transform.rotation=orientation;g.AddComponent<BoatRock>();
   var obj=new GameObject("Carved and planked open hull");obj.transform.SetParent(g.transform,false);obj.AddComponent<MeshFilter>().sharedMesh=Hull();obj.AddComponent<MeshRenderer>().sharedMaterials=new[]{a,b,c,inside};
   for(int j=0;j<20;j++)foreach(int side in new[]{-1,1}){
     float z=-2.58f+j*5.16f/20f;float zz=z+5.16f/20f;var x=new Vector3(side*Width(z),Rim(z)+.015f,z);var y=new Vector3(side*Width(zz),Rim(zz)+.015f,zz);
     Rod("Continuous tarred gunwale",g.transform,x,y,.095f,trim);
   }
      var sole=new GameObject("Fitted dry interior floorboards");sole.transform.SetParent(g.transform,false);sole.AddComponent<MeshFilter>().sharedMesh=FalseBottom();sole.AddComponent<MeshRenderer>().sharedMaterials=new[]{a,b};
   foreach(float z in new[]{-1.42f,0f,1.24f}){float w=Width(z);Box("Oarsman's bench",g.transform,new(0,.15f,z),new(w*1.85f,.10f,.30f),a);for(int side=-1;side<=1;side+=2)Box("Bench bracket",g.transform,new(side*w*.68f,-.015f,z),new(.095f,.28f,.135f),b);}
   for(int side=-1;side<=1;side+=2){var from=new Vector3(side*.31f,.23f,-1.7f);var to=new Vector3(side*.58f,.24f,1.25f);Rod("Wooden oar shaft",g.transform,from,to,.055f,a);Box("Flattened oar blade",g.transform,new(side*.62f,.24f,1.54f),new(.23f,.065f,.58f),inside,Quaternion.Euler(0,side*4,0));}
   // Small tied rope coils take the scale of the actual boat into account.
   for(int i=0;i<30;i++){float a0=i*2*Mathf.PI/30,b0=(i+1)*2*Mathf.PI/30;Rod("Hemp rope coil",g.transform,new(.14f+.16f*Mathf.Cos(a0),.215f,1.22f+.16f*Mathf.Sin(a0)),new(.14f+.16f*Mathf.Cos(b0),.215f,1.22f+.16f*Mathf.Sin(b0)),.028f,rope);}
   var marker=new GameObject("Boat interaction");marker.transform.SetParent(g.transform,false);marker.transform.localPosition=new(-.82f,.42f,.75f);
   return g;
  }
  public static string RefreshAllBoats(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var active=SceneManager.GetActiveScene().path;
   foreach(var spec in new[]{("Haven","Haven voyage boat"),("Coast","Arrival skiff"),("RockyCoast","Abandoned fisher skiff")}){
    EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/"+spec.Item1+".unity");
    var old=GameObject.Find(spec.Item2);if(!old)continue;var pos=old.transform.position;var rot=old.transform.rotation;Object.DestroyImmediate(old);
    var boat=MakeBoat(spec.Item2,pos,rot);if(spec.Item1=="Haven")Object.FindFirstObjectByType<ZoneBindings>().departure=boat.transform.Find("Boat interaction");
    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(active);return "Three boats updated";
  }
  public static string ApplyHaven(){
   if(SceneManager.GetActiveScene().name!="Haven")return "Open Haven";
   var old=GameObject.Find("Haven voyage boat");if(old)Object.DestroyImmediate(old);
   var dock=GameObject.Find("Bay timber landing");if(!dock)return "Missing dock";
   var first=dock.transform.GetChild(0).position;var last=dock.transform.GetChild(13).position;float mid=(first.z+last.z)*.5f;
   var boat=MakeBoat("Haven voyage boat",new(first.x+2.06f,-1.16f,mid),Quaternion.identity);
   var binding=Object.FindFirstObjectByType<ZoneBindings>();binding.departure=boat.transform.Find("Boat interaction");
   EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return $"Boat at {boat.transform.position}, interaction at {binding.departure.position}";
  }
 }
}


