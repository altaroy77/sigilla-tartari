using UnityEngine;
namespace Sigilla{
    // The boat samples the same continuous swell as Sigilla/Aegean Water.
    public sealed class BoatRock:MonoBehaviour{
        public float roll=2.1f,pitch=1.1f,bob=.11f;
        Vector3 origin;Quaternion rest;
        void Awake(){origin=transform.localPosition;rest=transform.localRotation;}
        public static float Swell(Vector3 p,float t)=>Mathf.Sin(p.x*.33f+p.z*.23f+t*.85f)*.56f+Mathf.Sin(p.x*.64f-p.z*.48f+t*1.25f)*.29f+Mathf.Sin(-p.x*.15f+p.z*.89f+t*1.05f)*.15f;
        void Update(){
            float t=Time.time;var center=transform.parent?transform.parent.TransformPoint(origin):origin;var orientation=transform.parent?transform.parent.rotation*rest:rest;var forward=orientation*Vector3.forward;var right=orientation*Vector3.right;
            const float length=1.35f,width=.45f;float h=bob*Swell(center,t);
            float zSlope=bob*(Swell(center+forward*length,t)-Swell(center-forward*length,t))/(2*length);
            float xSlope=bob*(Swell(center+right*width,t)-Swell(center-right*width,t))/(2*width);
            float pitchAngle=Mathf.Clamp(-Mathf.Atan(zSlope)*Mathf.Rad2Deg,-pitch,pitch),rollAngle=Mathf.Clamp(Mathf.Atan(xSlope)*Mathf.Rad2Deg,-roll,roll);
            var target=origin+Vector3.up*h;float a=1-Mathf.Exp(-Time.deltaTime*6);transform.localPosition=Vector3.Lerp(transform.localPosition,target,a);transform.localRotation=Quaternion.Slerp(transform.localRotation,rest*Quaternion.Euler(pitchAngle,0,rollAngle),a);
        }
    }
}
