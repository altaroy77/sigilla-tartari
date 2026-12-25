using UnityEngine;
namespace Sigilla{
 public sealed class HavenRestoration : MonoBehaviour{
  public GameObject priestRuin,priestOccupied,marketRuin,marketOccupied,forgeRuin,forgeOccupied;
  public void Apply(PlayerProfile profile){
   Toggle(priestRuin,priestOccupied,profile.priestRescued);
   Toggle(marketRuin,marketOccupied,profile.merchantRecruited);
   Toggle(forgeRuin,forgeOccupied,profile.smithRecruited);
  }
  static void Toggle(GameObject ruin,GameObject occupied,bool restored){if(ruin)ruin.SetActive(!restored);if(occupied)occupied.SetActive(restored);}
 }
}
