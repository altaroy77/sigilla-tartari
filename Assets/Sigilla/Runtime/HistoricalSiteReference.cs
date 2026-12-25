using System;
using UnityEngine;
namespace Sigilla {
 /// <summary>Local native-scale geographic reference patch for later integration into the compressed overland world.</summary>
 public sealed class HistoricalSiteReference:MonoBehaviour {
  [Serializable]public sealed class Landmark {
   public string id,label,source,evidence;
   public double longitude,latitude;
   public Transform marker;

  }
  [Serializable] public sealed class Outline {public string label,source,evidence;public Vector3[] points;}
  public string siteName,sourceElevation;
  public double originLongitude,originLatitude,metresPerLongitudeDegree,metresPerLatitudeDegree;
  public float elevationDatum;
  public MeshCollider ground;
  public Landmark[] landmarks;
  public Outline[] referenceOutlines;public Vector3 streetCenter,streetDirection;public float streetWidth,streetLength;
  public Vector3 GeographicToLocal(double lon,double lat,float elevation=0)=>new Vector3((float)((lon-originLongitude)*metresPerLongitudeDegree),elevation-elevationDatum,(float)((lat-originLatitude)*metresPerLatitudeDegree));
  public Vector2 LocalToGeographic(Vector3 p)=>new Vector2((float)(originLongitude+p.x/metresPerLongitudeDegree),(float)(originLatitude+p.z/metresPerLatitudeDegree));
  public bool TryGround(Vector3 local,out RaycastHit hit){hit=default;if(!ground)return false;var wp=transform.TransformPoint(local);var b=ground.bounds;return ground.Raycast(new Ray(new Vector3(wp.x,b.max.y+5,wp.z),Vector3.down),out hit,b.size.y+10);}
 }
}
