using System;
namespace Sigilla
{
    public enum HitOrigin { Weapon, DashWave, Lightning, Environment, Power }
    /// <summary>Health state with a post-damage regeneration delay and no revival on ordinary regeneration.</summary>
    public sealed class HealthPool
    {
        private float sinceDamage;
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public float RegenerationPerSecond { get; }
        public float RegenerationDelay { get; }
        public bool IsDead => Health <= 0;
        public HealthPool(float maximum, float regenerationPerSecond, float regenerationDelay)
        {
            if (!(maximum > 0) || regenerationPerSecond < 0 || regenerationDelay < 0) throw new ArgumentOutOfRangeException();
            MaxHealth = maximum; Health = maximum; RegenerationPerSecond = regenerationPerSecond; RegenerationDelay = regenerationDelay;
        }
        public float Receive(float amount)
        {
            if (IsDead || !(amount > 0)) return 0;
            var before = Health; Health = Math.Max(0, Health - amount); sinceDamage = 0; return before - Health;
        }
        public void Tick(float seconds)
        {
            if (IsDead || !(seconds > 0) || float.IsInfinity(seconds)) return;
            float old = sinceDamage; sinceDamage += seconds;
            float time = Math.Max(0, sinceDamage - RegenerationDelay) - Math.Max(0, old - RegenerationDelay);
            if (time > 0) Health = Math.Min(MaxHealth, Health + time * RegenerationPerSecond);
        }
        public void Heal(float amount)
        {
            if(!IsDead && amount > 0) Health = Math.Min(MaxHealth, Health + amount);
        }
        public void IncreaseMaximum(float amount)
        {
            if (IsDead || !(amount > 0)) return;
            MaxHealth += amount; Health += amount;
        }
    }
    public static class CombatRules
    {
        public static float WeaponDamage(RunSession run) => (run.StartingRelic == RelicId.PoseidonTrident ? 21 : 18) * (run.HasBoon(BoonId.StrongerStrike) ? 1.35f : 1f);
        public static float WeaponCooldown(RunSession run) => run.HasBoon(BoonId.QuickAttack) ? 0.30f : 0.48f;
        public static float PowerDamage(RunSession run) => (run.StartingRelic==RelicId.PoseidonTrident?31:26)*(run.HasBoon(BoonId.StrongerStrike)?1.35f:1f);
        public static float PowerRange(RunSession run) => run.StartingRelic==RelicId.PoseidonTrident?4.8f:3.0f;
        public static float PowerCooldown(RunSession run) => run.StartingRelic==RelicId.PoseidonTrident?5.8f:6.5f;
        public static float DashCooldown(RunSession run) => run.HasBoon(BoonId.QuickStep) ? .85f : 1.45f;
        public static bool AppliesWet(RunSession run, HitOrigin source) => ((source == HitOrigin.Weapon || source == HitOrigin.Power) && run.HasBoon(BoonId.TidalStrike)) || source == HitOrigin.DashWave;
        public static bool CreatesDashWave(RunSession run) => run.HasBoon(BoonId.DashWave);
        public static int LightningTargets(RunSession run, HitOrigin source, bool wet)
        {
            if (run == null || !run.HasBoon(BoonId.ChainLightning) || (source != HitOrigin.Weapon && source != HitOrigin.DashWave && source != HitOrigin.Power)) return 0;
            return wet ? 3 : 1;
        }
        public static float LightningDamage(bool wet) => wet ? 11 : 7;
        public static float DashWaveDamage => 10;
    }
}