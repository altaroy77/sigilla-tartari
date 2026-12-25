using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
namespace Sigilla.EditorTools {
 /// <summary>Give the four existing resident houses distinct silhouettes and ruin conditions using their own existing components.</summary>
 public static class ResidentHouseCharacterPass {
  static Transform[] Children(Transform p,string name)=>p.Cast<Transform>().Where(t=>t.name==name).ToArray();
  static void RoofStrip(Transform ruin,Transform occupied,bool rear,float section){
   // The missing roof differs per building. Existing corresponding occupied geometry is reused within that house.
   var current=Children(ruin,"Terracotta roofing").FirstOrDefault();if(!current)return;
   float dz=current.localScale.z;float shift=dz*(1-section)*.5f*(rear?1:-1);
   current.localScale=new Vector3(current.localScale.x,current.localScale.y,dz*section);current.localPosition+=new Vector3(0,0,shift);
   foreach(var tile in Children(ruin,"Rounded roof tile ridge"))if(rear?tile.localPosition.z<shift-dz*section*.5f:tile.localPosition.z>shift+dz*section*.5f)tile.gameObject.SetActive(false);
   var other=Children(occupied,"Terracotta roofing").FirstOrDefault(t=>Mathf.Sign(t.localPosition.x)!=Mathf.Sign(current.localPosition.x));if(other){
    var copy=Object.Instantiate(other.gameObject,ruin,false).transform;copy.name="Surviving opposite roof strip";copy.localScale=new Vector3(copy.localScale.x,copy.localScale.y,copy.localScale.z*section);copy.localPosition+=new Vector3(0,0,shift);copy.gameObject.SetActive(true);
    foreach(var tile in Children(occupied,"Rounded roof tile ridge").Where(t=>Mathf.Sign(t.localPosition.x)==Mathf.Sign(other.localPosition.x))){float z=tile.localPosition.z;if(rear?z>=shift-dz*section*.5f:z<=shift+dz*section*.5f){var tc=Object.Instantiate(tile.gameObject,ruin,false);tc.name="Surviving opposite tile";tc.SetActive(true);}}
   }
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var state=Object.FindFirstObjectByType<HavenRestoration>();if(!state)return "Resident structures missing";
   if(state.priestRuin.transform.Find("Surviving opposite roof strip"))return "House differentiation already applied";
   RoofStrip(state.priestRuin.transform,state.priestOccupied.transform,false,.74f); // modest, mostly covered shrine cottage
   RoofStrip(state.marketRuin.transform,state.marketOccupied.transform,true,.54f); // open trading front, sheltered rear
   var store=GameObject.Find("Abandoned stone storeroom").transform;
   var roof=Children(store,"Terracotta roofing").FirstOrDefault();if(roof){roof.localRotation=Quaternion.identity;roof.localPosition=new Vector3(-1.25f,3.10f,.25f);roof.localScale=new Vector3(4.5f,.14f,4.7f);}
   foreach(var r in Children(store,"Roof rafter")){var p=r.localPosition;if(p.x>0){r.gameObject.SetActive(false);continue;}r.localRotation=Quaternion.identity;p.y=2.98f;p.x=-1.24f;r.localPosition=p;r.localScale=new Vector3(4.5f,.14f,.16f);}
   foreach(var r in Children(store,"Rounded roof tile ridge")){r.localRotation=Quaternion.identity;var p=r.localPosition;p.x=-1.24f;p.y=3.19f;r.localPosition=p;r.localScale=new Vector3(4.5f,.07f,.105f);if(Mathf.Abs(p.z-.25f)>2.35f)r.gameObject.SetActive(false);}
   // The smithy retains its own distinctive chimney and open forge-yard plan.
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return "Priest cottage: mostly surviving gables; market: broad open frontage; smithy: forge and chimney; storehouse: broken low roof. Existing components only.";
  }
 }
}
