using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
namespace Sigilla.EditorTools{
 public static class TempleReliefPass{
  const string Art="Assets/Sigilla/Art/";
  static Material Fetch(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+name+".mat");
  static GameObject Group(string name,Transform p,Vector3 pos){var o=new GameObject(name);o.transform.SetParent(p,false);o.transform.localPosition=pos;return o;}
  static GameObject Shape(string name,PrimitiveType type,Transform p,Vector3 pos,Vector3 scale,Material material,Quaternion q=default){var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=scale;if(q!=default)o.transform.localRotation=q;var r=o.GetComponent<Renderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
  static void Line(Transform p,Vector2 a,Vector2 b,float width,Material m){var d=b-a;Shape("Painted relief incision",PrimitiveType.Cube,p,new((a.x+b.x)*.5f,(a.y+b.y)*.5f,0),new(width,d.magnitude,.047f),m,Quaternion.Euler(0,0,Mathf.Atan2(-d.x,d.y)*Mathf.Rad2Deg));}
  static void Relief(Transform parent,int side){var p=Group("Original broken-seal and olive relief",parent,new(0,8.48f,side*13.04f)).transform;if(side>0)p.localRotation=Quaternion.Euler(0,180,0);
   Material navy=Fetch("M_Frieze_blue"),ochre=Fetch("M_Gold"),red=Fetch("M_Frieze_red");
   // A symbolic broken seal, flanked by palmettes - original geometry, not a copied archaeological relief.
   Shape("Circular seal backing",PrimitiveType.Cylinder,p,new(0,.02f,0),new(1.38f,.055f,1.38f),navy,Quaternion.Euler(90,0,0));
   Shape("Bronze seal rim",PrimitiveType.Cylinder,p,new(0,.02f,-.062f),new(1.19f,.027f,1.19f),ochre,Quaternion.Euler(90,0,0));
   Shape("Seal dark inner field",PrimitiveType.Cylinder,p,new(0,.02f,-.091f),new(.94f,.027f,.94f),navy,Quaternion.Euler(90,0,0));
   var seal=Group("Fractured seal symbol",p,new(0,0,-.12f)).transform;Line(seal,new(-.18f,.39f),new(.11f,.07f),.08f,ochre);Line(seal,new(.11f,.07f),new(-.13f,-.07f),.08f,ochre);Line(seal,new(-.13f,-.07f),new(.20f,-.35f),.08f,ochre);
   foreach(int lr in new[]{-1,1}){
    var branch=Group("Palmette and olive spray",p,new(lr*2.15f,-.48f,-.035f)).transform;if(lr<0)branch.localRotation=Quaternion.Euler(0,0,180);Line(branch,new(-1.35f,0),new(1.35f,0),.068f,navy);
    for(int i=0;i<7;i++){float x=-1.24f+i*.38f,ht=.18f+Mathf.Sin((i+1)/8f*Mathf.PI)*.34f;Shape("Leaf-shaped carved tessera",PrimitiveType.Sphere,branch,new(x,lr<0?-.12f:.12f,-.025f),new(.22f,ht,.065f),i%3==0?ochre:navy,Quaternion.Euler(0,0,lr*45));}
    var fan=Group("Polychrome palmette",p,new(lr*4.04f,-.48f,-.035f)).transform;for(int i=-2;i<=2;i++){float a=i*24;Shape("Palmette petal",PrimitiveType.Sphere,fan,new(Mathf.Sin(a*Mathf.Deg2Rad)*.18f,Mathf.Cos(a*Mathf.Deg2Rad)*.12f,0),new(.13f,.46f,.055f),i%2==0?red:ochre,Quaternion.Euler(0,0,-a));}
   }
  }
  public static string Apply(){if(EditorApplication.isPlaying)return "Exit play mode";var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var t=GameObject.Find("Temple of the returned").transform;var roof=t.Find("Roof and pediments");var old=roof.Find("Original broken-seal and olive relief");while(old){Object.DestroyImmediate(old.gameObject);old=roof.Find("Original broken-seal and olive relief");}Relief(roof,-1);Relief(roof,1);
   var prior=t.Find("Sanctuary votive art");if(prior)Object.DestroyImmediate(prior.gameObject);var inner=Group("Sanctuary votive art",t,Vector3.zero).transform;
   var mosaic=Shape("Original tessellated sanctuary floor",PrimitiveType.Quad,inner,new(0,.763f,1),new(6.7f,6.7f,1),Fetch("M_Ruined_geometric_mosaic"),Quaternion.Euler(90,0,0));
   foreach(int lr in new[]{-1,1}){float x=lr*1.98f;var baseMat=Fetch("M_Deep_bronze");Shape("Bronze votive stand",PrimitiveType.Cylinder,inner,new(x,1.19f,5.4f),new(.31f,.43f,.31f),baseMat);Shape("Fluted bronze votive bowl",PrimitiveType.Cylinder,inner,new(x,1.67f,5.4f),new(.64f,.12f,.64f),baseMat);Shape("Ember offering",PrimitiveType.Sphere,inner,new(x,1.84f,5.4f),new(.32f,.11f,.32f),Fetch("M_Brazier_ember"));}
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return "Original polychrome pediment reliefs and sanctuary mosaic installed.";
  }
 }
}
