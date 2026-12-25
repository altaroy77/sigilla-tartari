using UnityEngine;
namespace Sigilla
{
 public sealed class RouteSign:MonoBehaviour
 {
  public string caption;public Color tint=new(.98f,.90f,.72f,1);
  public float range=13f;
  TextMesh label;Camera cam;
  void Awake(){
   var child=new GameObject("Route caption");child.transform.SetParent(transform,false);
   label=child.AddComponent<TextMesh>();label.text=caption;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
   label.font=Resources.Load<Font>("Fonts/PTSans-Bold");if(!label.font)label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   child.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
   label.fontSize=72;label.characterSize=.045f;label.color=tint;cam=Camera.main;
  }
  void LateUpdate(){
   if(!cam)cam=Camera.main;if(!label||!cam)return;
   var f=GameFlow.Instance;bool visible=f&&f.Hero&&Vector3.Distance(f.Hero.transform.position,transform.position)<range;
   label.gameObject.SetActive(visible);if(visible)label.transform.rotation=cam.transform.rotation;
  }
 }
}
