using System;
using System.Collections.Generic;

namespace Sigilla
{
    public enum RunPhase { Hub, Arrival, Encounter, Reward, RouteChoice, Sanctuary, Boss, Won, Lost }
    public enum RouteId { None, Sanctuary, Challenge }
    public enum EntryRouteId { None, CityRuins, RockyCoast }
    public enum RelicId { None, PoseidonTrident, ZeusBracers, HermesSandals }
    public enum BoonId { TidalStrike, ChainLightning, QuickStep, Vitality, DashWave, StrongerStrike, QuickAttack }

    [Serializable]
    public sealed class PlayerProfile
    {
        public int schemaVersion = 1;
        public int embers;
        public int relicMask;
        public int templeLevel;
        public bool priestRescued;
        public bool merchantRecruited,smithRecruited;
        public bool IsUnlocked(RelicId id) => id == RelicId.None || (relicMask & (1 << (int)id)) != 0;
        public void Unlock(RelicId id) { if (id != RelicId.None) relicMask |= 1 << (int)id; }
        public bool UpgradeTemple(int cost)
        {
            if (cost < 1 || embers < cost || templeLevel >= 5) return false;
            embers -= cost; templeLevel++; return true;
        }
        public int StartingHealth => 100 + 10 * templeLevel;
    }

    /// <summary>Rules and ownership of one run, independent of Unity rendering, input and physics.</summary>
    public sealed class RunSession
    {
        private readonly HashSet<BoonId> boons = new HashSet<BoonId>();
        private int runEmbers;
        public PlayerProfile Profile { get; }
        public RunPhase Phase { get; private set; } = RunPhase.Hub;
        public RelicId SelectedRelic { get; private set; } = RelicId.None;
        public RelicId StartingRelic { get; private set; } = RelicId.None;
        public RouteId Route { get; private set; }
        public EntryRouteId EntryRoute { get; private set; }
        public int Obols { get; private set; }
        public int ClearedEncounters { get; private set; }
        public int RunEmbers => runEmbers;
        public IReadOnlyCollection<BoonId> Boons => boons;
        public bool IsCombat => Phase == RunPhase.Encounter || Phase == RunPhase.Boss;
        public RunSession(PlayerProfile profile) { Profile = profile ?? throw new ArgumentNullException(nameof(profile)); }
        public bool HasBoon(BoonId id) => boons.Contains(id);
        public bool SelectRelic(RelicId id)
        {
            if (Phase != RunPhase.Hub || !Enum.IsDefined(typeof(RelicId), id) || !Profile.IsUnlocked(id)) return false;
            SelectedRelic = id; return true;
        }
        public bool Begin()
        {
            if (Phase != RunPhase.Hub) return false;
            boons.Clear(); Obols = 0; runEmbers = 0; ClearedEncounters = 0; Route = RouteId.None; EntryRoute = EntryRouteId.None;
            StartingRelic = Profile.IsUnlocked(SelectedRelic) ? SelectedRelic : RelicId.None;
            if (StartingRelic == RelicId.PoseidonTrident) boons.Add(BoonId.TidalStrike);
            if (StartingRelic == RelicId.ZeusBracers) boons.Add(BoonId.ChainLightning);
            if (StartingRelic == RelicId.HermesSandals) boons.Add(BoonId.QuickStep);
            Phase = RunPhase.Arrival; return true;
        }
        public bool ChooseEntry(EntryRouteId route)
        {
            if (Phase != RunPhase.Arrival || EntryRoute != EntryRouteId.None || (route != EntryRouteId.CityRuins && route != EntryRouteId.RockyCoast)) return false;
            EntryRoute = route; Phase = RunPhase.Encounter; return true;
        }
        public bool EnterReward()
        {
            if (Phase != RunPhase.Encounter) return false;
            ClearedEncounters++; Phase = RunPhase.Reward; return true;
        }
        public bool ChooseBoon(BoonId id)
        {
            if (Phase != RunPhase.Reward || !Enum.IsDefined(typeof(BoonId), id) || !boons.Add(id)) return false;
            Phase = RunPhase.RouteChoice; return true;
        }
        public bool ChooseRoute(RouteId route)
        {
            if (Phase != RunPhase.RouteChoice || Route != RouteId.None) return false;
            if (route == RouteId.Sanctuary) Phase = RunPhase.Sanctuary;
            else if (route == RouteId.Challenge) Phase = RunPhase.Encounter;
            else return false;
            Route = route; return true;
        }
        public bool Purchase(BoonId id, int cost)
        {
            if (Phase != RunPhase.Sanctuary || cost < 1 || Obols < cost || !Enum.IsDefined(typeof(BoonId), id) || !boons.Add(id)) return false;
            Obols -= cost; return true;
        }
        public bool ReceiveBlessing(BoonId id)
        {
            return Phase == RunPhase.Sanctuary && Enum.IsDefined(typeof(BoonId), id) && boons.Add(id);
        }
        public bool EnterBoss()
        {
            if (Phase != RunPhase.Sanctuary && !(Phase == RunPhase.RouteChoice && Route == RouteId.Challenge && ClearedEncounters >= 2)) return false;
            Phase = RunPhase.Boss; return true;
        }
        public void GrantObols(int count) { if (IsCombat && count > 0) Obols = (int)Math.Min(int.MaxValue, (long)Obols + count); }
        public void GrantEmbers(int count) { if (IsCombat && count > 0) runEmbers = (int)Math.Min(int.MaxValue, (long)runEmbers + count); }
        public bool Win(RelicId relic, int bonusEmbers)
        {
            if (Phase != RunPhase.Boss || bonusEmbers < 0 || !Enum.IsDefined(typeof(RelicId), relic)) return false;
            Phase = RunPhase.Won;
            Profile.Unlock(relic);
            Profile.embers = (int)Math.Min(int.MaxValue, (long)Profile.embers + runEmbers + bonusEmbers);
            runEmbers = 0; return true;
        }
        public bool Fail()
        {
            if (Phase == RunPhase.Hub || Phase == RunPhase.Won || Phase == RunPhase.Lost) return false;
            Phase = RunPhase.Lost;
            Profile.embers = (int)Math.Min(int.MaxValue, (long)Profile.embers + runEmbers);
            runEmbers = 0; return true;
        }
        public bool ReturnToHub()
        {
            if (Phase != RunPhase.Won && Phase != RunPhase.Lost) return false;
            Phase = RunPhase.Hub; boons.Clear(); StartingRelic = RelicId.None; Obols = 0; runEmbers = 0; Route = RouteId.None; EntryRoute = EntryRouteId.None;
            return true;
        }
    }
}
