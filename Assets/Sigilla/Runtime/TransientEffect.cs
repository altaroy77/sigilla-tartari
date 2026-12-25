using UnityEngine;
namespace Sigilla
{
 public sealed class TransientEffect:MonoBehaviour
 {
  public float duration=.18f;public LineRenderer line;float age;
  void Update(){age+=Time.deltaTime;float f=Mathf.Clamp01(age/duration);if(line)line.widthMultiplier=.16f*(1-f);if(f>=1)Destroy(gameObject);}
 }
}
