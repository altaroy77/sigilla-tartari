using UnityEngine;
namespace Sigilla
{
    // One slow, continuous wave response, not a series of discrete animation steps.
    public sealed class BoatRock:MonoBehaviour
    {
        public float roll=2.1f,pitch=1.1f,bob=.055f;
        Vector3 origin;Quaternion rest;
        void Awake(){origin=transform.localPosition;rest=transform.localRotation;}
        void Update(){
            float t=Time.time;transform.localPosition=origin+Vector3.up*(Mathf.Sin(t*1.35f)*bob+.016f*Mathf.Sin(t*2.7f+.4f));
            transform.localRotation=rest*Quaternion.Euler(Mathf.Sin(t*.92f+.8f)*pitch,0,Mathf.Sin(t*1.2f)*roll);
        }
    }
}
