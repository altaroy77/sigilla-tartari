using UnityEngine;
namespace Sigilla
{
    public sealed class ZoneBindings : MonoBehaviour
    {
        public HeroMotor hero;
        public Transform departure;
        public Transform arrival, cityGate, coastGate, coastalEncounter; public Transform sanctuaryRouteGate,challengeRouteGate,challengeExit;public Transform priest, merchant, bossGate;public GameObject rescuedPriest;
        public Transform encounter;
        public Transform challenge;
        public Transform sanctuary;
        public Transform boss;
        public GameObject soldierPrefab;
        public GameObject shadePrefab;
        public GameObject cyclopsPrefab;
    }
}


