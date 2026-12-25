using UnityEngine;
namespace Sigilla{
 public sealed class BrazierFlicker:MonoBehaviour{
  public Light flameLight;float strength,phase;
  void Awake(){if(!flameLight)flameLight=GetComponentInChildren<Light>();if(flameLight)strength=flameLight.intensity;phase=transform.position.x*.37f+transform.position.z*.19f;}
  void Update(){if(flameLight)flameLight.intensity=strength*(.88f+.12f*Mathf.Sin(Time.time*5.7f+phase)+.10f*Mathf.PerlinNoise(Time.time*4.2f,phase));}
 }
}
