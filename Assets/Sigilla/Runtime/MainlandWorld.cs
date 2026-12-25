using UnityEngine;
namespace Sigilla{
 public sealed class MainlandWorld:MonoBehaviour{
  [System.Serializable] public sealed class LakeOutline {
   public string label;public Vector2[] outline;public float waterLevel;
   public bool Contains(Vector3 p){bool inside=false;if(outline==null||outline.Length<3)return false;for(int i=0,j=outline.Length-1;i<outline.Length;j=i++){var a=outline[i];var b=outline[j];if((a.y>p.z)!=(b.y>p.z)&&p.x<(b.x-a.x)*(p.z-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;}
  }
  public MeshCollider ground;public MeshCollider[] countryTerrain;public LakeOutline[] countryLakes;public Transform harbor,city,shore,grove,cave,boss;
    static bool Within(Bounds b,Vector3 p)=>p.x>=b.min.x-.01f&&p.x<=b.max.x+.01f&&p.z>=b.min.z-.01f&&p.z<=b.max.z+.01f;
  static bool GroundRay(MeshCollider c,Vector3 p,out RaycastHit hit){
   hit=default;if(!c||!Within(c.bounds,p))return false;
   // The same X/Z must select the same physical surface regardless of query height.
   var top=c.bounds.max.y+5;
   return c.Raycast(new Ray(new Vector3(p.x,top,p.z),Vector3.down),out hit,top-c.bounds.min.y+5);
  }
  public bool TryGround(Vector3 p,out RaycastHit hit){
   if(GroundRay(ground,p,out hit))return true;
   if(countryTerrain!=null)foreach(var c in countryTerrain)if(GroundRay(c,p,out hit))return true;
   hit=default;return false;
  }
  public bool CanWalk(Vector3 current,Vector3 candidate,Vector3? battleCenter){
   if(countryLakes!=null)foreach(var lake in countryLakes)if(lake!=null&&lake.Contains(candidate))return false;
   if(!TryGround(candidate,out var h)||h.point.y<-.54f||Vector3.Angle(h.normal,Vector3.up)>56||Mathf.Abs(h.point.y-current.y)>1.65f)return false;
   if(battleCenter.HasValue){var a=candidate-battleCenter.Value;a.y=0;var b=current-battleCenter.Value;b.y=0;if(a.magnitude>13.3f&&a.magnitude>b.magnitude+.01f)return false;}
   return true;
  }
  public string RegionName(Vector3 p){Transform[] t={harbor,city,shore,grove,cave,boss};string[] names={"Coast","CityRuins","RockyCoast","Sanctuary","Cave","BossTemple"};float best=float.MaxValue;string name="Coast";for(int i=0;i<t.Length;i++){if(!t[i])continue;var d=t[i].position-p;d.y=0;if(d.sqrMagnitude<best){best=d.sqrMagnitude;name=names[i];}}return name;}
 }
}

