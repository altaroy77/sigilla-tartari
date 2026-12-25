using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools {
 /// <summary>Native geographic authoring world. Actual city geometry is placed directly on the single measured landscape.
 /// The existing uniformly compressed map remains a geographical overview; gameplay travel compression will use this source, not a city terrain insert.</summary>
 public static class LivingWorldAuthoringPass {
  const string Source="Assets/Sigilla/Scenes/Authoring/UnifiedGreeceLandscape.unity",Target="Assets/Sigilla/Scenes/Authoring/GreeceLivingWorld.unity",MatDir="Assets/Sigilla/Art/Materials/Realistic/";
  public static readonly float XRatio=(float)(Math.Cos(37.179*Math.PI/180)/Math.Cos(38.2*Math.PI/180));
  public static readonly Vector3 NativeScale=new Vector3(30*XRatio,30,30);
  public static readonly Vector3 MessenePreview=new Vector3((float)((21.922-22.112)*111320*Math.Cos(38.2*Math.PI/180)/30),0,(float)((37.179-37.027)*111320/30));
  public static readonly Vector3 OriginOffset=-Vector3.Scale(MessenePreview,NativeScale);
  public static Vector3 GeoWorld(double lon,double lat,float elevation=0)=>new Vector3((float)((lon-21.922)*111320*Math.Cos(37.179*Math.PI/180)),elevation,(float)((lat-37.179)*111320));
  static Material DistinctMaterial(Material source,string name){string path=MatDir+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(source);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(source);EditorUtility.SetDirty(m);return m;}
  public static string Prepare(){
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");var scene=EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);var terrain=GameObject.Find("Greece | single geographic height surface");if(!terrain)throw new InvalidOperationException("Unified surface missing");
   terrain.name="Greece | native authoring terrain";terrain.transform.localScale=NativeScale;terrain.transform.position=OriginOffset;
   var mrs=terrain.GetComponentsInChildren<MeshRenderer>();var land=DistinctMaterial(mrs[0].sharedMaterial,"Real_LivingWorld_Terrain");var mask=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sigilla/Art/Geography/MesseneUrbanRoadMask.png");land.SetTexture("_SiteRoadMap",mask);land.SetFloat("_SiteRoadMapStrength",0);land.SetFloat("_GeoNativeDetail",1f);land.SetVector("_SiteRoadRect",new Vector4(MessenePreview.x-1500/NativeScale.x,MessenePreview.z-1500/NativeScale.z,3000/NativeScale.x,3000/NativeScale.z));foreach(var r in mrs)r.sharedMaterial=land;
   foreach(string n in new[]{"Unified sea surface","Natural inland lakes | geographic evidence"}){var go=GameObject.Find(n);if(!go)continue;go.transform.localScale=NativeScale;go.transform.position=OriginOffset;if(n=="Unified sea surface"){var r=go.GetComponent<MeshRenderer>();var sea=DistinctMaterial(r.sharedMaterial,"Real_LivingWorld_Sea");sea.shader=Shader.Find("Sigilla/Native Aegean Water");sea.SetColor("_BaseColor",new Color(.014f,.078f,.125f));sea.SetColor("_ShallowColor",new Color(.055f,.165f,.185f));var q=sea.GetVector("_MapRect");sea.SetVector("_MapRect",new Vector4(q.x*NativeScale.x+OriginOffset.x,q.y*NativeScale.z+OriginOffset.z,q.z*NativeScale.x,q.w*NativeScale.z));r.sharedMaterial=sea;}}
   Physics.SyncTransforms();EditorSceneManager.SaveScene(scene,Target);AssetDatabase.SaveAssets();return $"Native authoring scene with {mrs.Length} shared geographic terrain tiles, no added city ground. Coordinates use actual metre-scale geometry, common source height datum and terrain origin at Messene. Preview stays separate.";
  }
  public static string ShowMessene(float size=1200){var sv=SceneView.lastActiveSceneView;if(!sv)return "No Scene view";sv.orthographic=true;sv.drawGizmos=false;sv.showGrid=false;sv.cameraSettings.dynamicClip=false;sv.cameraSettings.nearClip=.5f;sv.cameraSettings.farClip=30000;sv.LookAtDirect(new Vector3(0,390,0),Quaternion.Euler(43,-28,0),size);sv.Focus();sv.Repaint();return "Native city view";}
  public static string ShowWhole(){var root=GameObject.Find("Greece | native authoring terrain");var rs=root.GetComponentsInChildren<MeshRenderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);var sv=SceneView.lastActiveSceneView;sv.orthographic=true;sv.cameraSettings.dynamicClip=false;sv.cameraSettings.nearClip=20000;sv.cameraSettings.farClip=3500000;sv.LookAtDirect(new Vector3(b.center.x,0,b.center.z),Quaternion.Euler(68,0,0),Mathf.Max(b.size.x,b.size.z)*.58f);sv.Focus();sv.Repaint();return "Full native geographic world";}
 }
}
