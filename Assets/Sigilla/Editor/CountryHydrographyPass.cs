using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System;
using System.IO;
namespace Sigilla.EditorTools {
 public static class CountryHydrographyPass {
 const string Art="Assets/Sigilla/Art/",Dir=Art+"Models/CountryTerrain";
 [Serializable]class Point{public float lon,lat;}
 [Serializable]class Feature{public string name;public Point[] points;}
 [Serializable]class Source{public Feature[] rivers,lakes;}
 static MainlandWorld world;static Material water;static Transform root;
 static Vector2 Pos(Point p)=>new((p.lon-22.112f)/.00314f,(p.lat-37.027f)/.0025f);
 static Vector3 P(Vector2 p,float y=0)=>new(p.x,y,p.y);
 static bool H(Vector2 p,out float h){if(world.TryGround(P(p),out var hit)){h=hit.point.y;return true;}h=-4;return false;}
 static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
 static bool InTri(Vector2 p,Vector2 a,Vector2 b,Vector2 c){float x=Cross(a,b,p),y=Cross(b,c,p),z=Cross(c,a,p);return(x>=-.00001f&&y>=-.00001f&&z>=-.00001f)||(x<=.00001f&&y<=.00001f&&z<=.00001f);}
 static List<int> Triangulate(Vector2[] p){
  var order=Enumerable.Range(0,p.Length).ToList();float area=0;for(int i=0;i<p.Length;i++)area+=p[i].x*p[(i+1)%p.Length].y-p[(i+1)%p.Length].x*p[i].y;if(area>0)order.Reverse();
  var tri=new List<int>();int guard=p.Length*p.Length;while(order.Count>2&&guard-->0){bool ear=false;for(int i=0;i<order.Count;i++){
   int a=order[(i+order.Count-1)%order.Count],b=order[i],c=order[(i+1)%order.Count];if(Cross(p[a],p[b],p[c])>=-.00001f)continue;
   bool inside=false;foreach(int t in order)if(t!=a&&t!=b&&t!=c&&InTri(p[t],p[a],p[b],p[c])){inside=true;break;}if(inside)continue;
   tri.Add(a);tri.Add(b);tri.Add(c);order.RemoveAt(i);ear=true;break;
  }if(!ear)break;}return tri;
 }
 static Mesh Save(string name,Vector3[] v,List<int> ix){
  string path=Dir+"/"+name+".asset";var m=new Mesh{name=name,vertices=v,triangles=ix.ToArray(),indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.RecalculateNormals();m.RecalculateBounds();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(m,existing);UnityEngine.Object.DestroyImmediate(m);return existing;}AssetDatabase.CreateAsset(m,path);return m;
 }
 static void Render(string name,Vector3[] v,List<int> ix){if(ix.Count<3)return;var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=Save(name,v,ix);var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=water;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
 static Material Mat(){string path=Art+"Materials/M_Inland_Freshwater.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Sigilla/Aegean Water"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",new Color(.065f,.26f,.29f));m.SetColor("_ShallowColor",new Color(.21f,.45f,.39f));m.SetFloat("_WaveHeight",.014f);m.SetTexture("_DepthMap",Texture2D.whiteTexture);m.SetVector("_MapRect",new Vector4(9000,9000,1,1));EditorUtility.SetDirty(m);return m;}
 public static string Build(){
  if(EditorApplication.isPlaying)return "Exit play mode";
  var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Mainland.unity");world=UnityEngine.Object.FindFirstObjectByType<MainlandWorld>();if(world.countryTerrain==null||world.countryTerrain.Length==0)throw new InvalidOperationException("Run CountryTerrainPass first");
  var data=JsonUtility.FromJson<Source>(File.ReadAllText(Art+"Geography/GreeceHydrography.json"));water=Mat();var existing=GameObject.Find("Greek natural inland water");if(existing)UnityEngine.Object.DestroyImmediate(existing);root=new GameObject("Greek natural inland water").transform;
  var lakes=new List<MainlandWorld.LakeOutline>();int lake=0,river=0,modified=0;
  foreach(var feat in data.lakes){var shape=feat.points.Select(Pos).ToList();if(shape.Count>2&&Vector2.Distance(shape[0],shape.Last())<.01f)shape.RemoveAt(shape.Count-1);var poly=shape.ToArray();var ix=Triangulate(poly);if(ix.Count!=(poly.Length-2)*3)continue;
   var outline=new MainlandWorld.LakeOutline{label=feat.name,outline=poly};float minx=poly.Min(p=>p.x),maxx=poly.Max(p=>p.x),minz=poly.Min(p=>p.y),maxz=poly.Max(p=>p.y);var heights=new List<float>();
   for(int a=0;a<9;a++)for(int b=0;b<9;b++){var q=new Vector2(Mathf.Lerp(minx,maxx,a/8f),Mathf.Lerp(minz,maxz,b/8f));if(outline.Contains(P(q))&&H(q,out var y)&&y>-.5f)heights.Add(y);}
   if(heights.Count<2)continue;heights.Sort();float level=heights[heights.Count/2]+.09f;var prior=world.countryLakes?.FirstOrDefault(l=>l.outline!=null&&l.outline.Length==poly.Length&&Vector2.Distance(l.outline[0],poly[0])<.001f);if(prior!=null)level=prior.waterLevel;outline.waterLevel=level;
   // The surveyed lake is flat; lower only terrain vertices inside its polygon.
   foreach(var c in world.countryTerrain){var b=c.bounds;if(b.max.x<minx||b.min.x>maxx||b.max.z<minz||b.min.z>maxz)continue;var m=c.sharedMesh;var v=m.vertices;bool dirty=false;for(int i=0;i<v.Length;i++){var q=v[i];if(q.x<minx||q.x>maxx||q.z<minz||q.z>maxz||!outline.Contains(q))continue;if(q.y>level-.18f){q.y=level-.18f;v[i]=q;dirty=true;}}
    if(dirty){m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();c.sharedMesh=null;c.sharedMesh=m;EditorUtility.SetDirty(m);modified++;}}
   Render("Greek_Lake_"+lake,poly.Select(p=>P(p,level)).ToArray(),ix);lakes.Add(outline);lake++;
  }
  Physics.SyncTransforms();world.countryLakes=lakes.ToArray();EditorUtility.SetDirty(world);
  foreach(var feat in data.rivers){var src=feat.points.Select(Pos).ToArray();var points=new List<Vector2>();for(int i=0;i<src.Length-1;i++){int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(src[i],src[i+1])/1.5f));for(int j=0;j<count;j++)points.Add(Vector2.Lerp(src[i],src[i+1],j/(float)count));}if(src.Length>0)points.Add(src.Last());
   if(points.Count<2)continue;var v=new Vector3[points.Count*2];var good=new bool[points.Count];var ix=new List<int>();
   for(int i=0;i<points.Count;i++){var p=points[i];var d=(points[Mathf.Min(points.Count-1,i+1)]-points[Mathf.Max(0,i-1)]).normalized;var side=new Vector2(-d.y,d.x);float width=.25f+.18f*i/Mathf.Max(1,points.Count-1);var a=p-side*width;var b=p+side*width;
    if(H(a,out var ay)&&H(b,out var by)&&ay>-.5f&&by>-.5f&&!lakes.Any(l=>l.Contains(P(p)))){good[i]=true;v[2*i]=P(a,ay+.035f);v[2*i+1]=P(b,by+.035f);}
    else{v[2*i]=P(a,-5);v[2*i+1]=P(b,-5);}
    if(i>0&&good[i]&&good[i-1]){int k=2*(i-1);ix.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}
   }if(ix.Count>0){Render("Greek_River_"+river,v,ix);river++;}
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return $"{lake} natural lake surfaces with physical shoreline blocking, {river} river corridors; {modified} terrain tiles adapted to lake beds.";
 }
 }
}

