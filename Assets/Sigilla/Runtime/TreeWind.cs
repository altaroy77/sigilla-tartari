using UnityEngine;
namespace Sigilla{
 [DisallowMultipleComponent]public sealed class TreeWind:MonoBehaviour{
  public float amplitude=1.1f;Quaternion rest;float phase;
  void Awake(){rest=transform.localRotation;var p=transform.position;phase=p.x*.123f+p.z*.274f;}
  void Update(){float t=Time.time;float gust=Mathf.Sin(t*.83f+phase)+.35f*Mathf.Sin(t*1.63f+phase*.47f);float fine=Mathf.Sin(t*2.15f+phase*1.31f)*.16f;transform.localRotation=rest*Quaternion.Euler(amplitude*(gust*.35f+fine),0,-amplitude*gust);}
 }
}
