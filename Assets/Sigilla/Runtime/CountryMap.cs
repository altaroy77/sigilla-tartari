using UnityEngine;
namespace Sigilla {
 /// <summary>Geographic region anchors and connection topology. No undisclosed teleportation or travel unlocks.</summary>
 public sealed class CountryMap:MonoBehaviour {
  [System.Serializable] public sealed class Region {public string label,description;public float longitude,latitude;public Transform anchor;}
  [System.Serializable] public sealed class Route {public string origin,destination;public bool bySea;public Vector3[] centerline;}
  public Region[] regions;
  public Route[] routes;
 }
}
