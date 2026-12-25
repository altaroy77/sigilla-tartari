using UnityEngine;
namespace Sigilla {
 /// <summary>A real rock ceiling exists; the player camera cuts it away when the cave is approached.</summary>
 public sealed class CaveCutaway:MonoBehaviour {
  public Vector3 chamber;
  public float hideRadius=23,showRadius=27;
  public Renderer roof;
  void LateUpdate(){
   if(!roof||!GameFlow.Instance||!GameFlow.Instance.Hero)return;
   var d=GameFlow.Instance.Hero.transform.position-chamber;d.y=0;
   if(roof.enabled&&d.sqrMagnitude<hideRadius*hideRadius)roof.enabled=false;
   else if(!roof.enabled&&d.sqrMagnitude>showRadius*showRadius)roof.enabled=true;
  }
 }
}
