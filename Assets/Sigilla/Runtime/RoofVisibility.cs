using UnityEngine;
namespace Sigilla
{
    // Only the roof covering and upper pediments become hidden for a clear internal view.
    public sealed class RoofVisibility : MonoBehaviour
    {
        public Transform hero;
        public GameObject roof;
        public Vector3 halfExtents=new(6f,99f,12.0f);
        void LateUpdate(){
            if(!hero||!roof)return;
            Vector3 p=transform.InverseTransformPoint(hero.position);
            bool inside=Mathf.Abs(p.x)<halfExtents.x&&Mathf.Abs(p.z)<halfExtents.z;
            if(roof.activeSelf==inside)roof.SetActive(!inside);
        }
    }
}
