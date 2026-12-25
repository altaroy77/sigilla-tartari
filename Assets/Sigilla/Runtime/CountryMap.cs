using UnityEngine;
namespace Sigilla {
 /// <summary>Geographic region anchors and connection topology. No undisclosed teleportation or travel unlocks.</summary>
 public sealed class CountryMap:MonoBehaviour {
  [System.Serializable] public sealed class Region {public string label,description;public float longitude,latitude;public Transform anchor;}
  [System.Serializable] public sealed class Route {public string origin,destination;public bool bySea;public Vector3[] centerline;}
  public Region[] regions;
  public Route[] routes;
  public TextAsset zoneRaster;
  public int zoneWidth=800,zoneHeight=640;
  public float lonMin=18.9f,lonMax=29.8f,latMin=34.15f,latMax=42.15f;
  byte[] zoneData;
  public Region GeographicRegionAt(Vector3 position){
   if(!zoneRaster||regions==null)return null;if(zoneData==null)zoneData=zoneRaster.bytes;
   float lon=22.112f+position.x*.00314f,lat=37.027f+position.z*.0025f;
   if(lon<lonMin||lon>lonMax||lat<latMin||lat>latMax)return null;
   int x=Mathf.RoundToInt((lon-lonMin)/(lonMax-lonMin)*(zoneWidth-1)),z=Mathf.RoundToInt((lat-latMin)/(latMax-latMin)*(zoneHeight-1));
   int i=z*zoneWidth+x;if(i<0||i>=zoneData.Length)return null;int id=zoneData[i]-1;return id>=0&&id<regions.Length?regions[id]:null;
  }
 }
}
