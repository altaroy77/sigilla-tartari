using UnityEngine;
namespace Sigilla
{
    public sealed class IsometricFollow : MonoBehaviour
    {
        public Transform target;
        public float size=8.6f;
        public Vector3 offset=new(15,17,-20);
        Vector3 velocity;
        Camera cam;
        void Awake(){cam=GetComponent<Camera>();}
        void LateUpdate(){
            if(!target)return;
            transform.position=Vector3.SmoothDamp(transform.position,target.position+offset,ref velocity,.12f);
            transform.rotation=Quaternion.LookRotation(-offset.normalized,Vector3.up);
            if(cam&&cam.orthographic)cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,size,Time.deltaTime*6);
        }
    }
}
