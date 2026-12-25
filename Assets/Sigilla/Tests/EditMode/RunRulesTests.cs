using NUnit.Framework;
namespace Sigilla.Tests
{
    public class RunRulesTests
    {
        [Test] public void PoseidonPowerCombinesWithZeusBlessing(){
            var p=new PlayerProfile();p.Unlock(RelicId.PoseidonTrident);var s=new RunSession(p);Assert.IsTrue(s.SelectRelic(RelicId.PoseidonTrident));s.Begin();s.ChooseEntry(EntryRouteId.CityRuins);s.EnterReward();s.ChooseBoon(BoonId.ChainLightning);
            Assert.IsTrue(CombatRules.AppliesWet(s,HitOrigin.Power));Assert.AreEqual(3,CombatRules.LightningTargets(s,HitOrigin.Power,true));Assert.Greater(CombatRules.PowerDamage(s),CombatRules.WeaponDamage(s));Assert.Greater(CombatRules.PowerCooldown(s),CombatRules.WeaponCooldown(s));
        }
        [Test] public void NewProfileCannotEquipUnopenedRelic()
        {
            var session = new RunSession(new PlayerProfile());
            Assert.That(session.SelectRelic(RelicId.PoseidonTrident), Is.False);
            Assert.That(session.Begin(), Is.True);
            Assert.That(session.StartingRelic, Is.EqualTo(RelicId.None));
        }
        [Test] public void TemporaryBoonsResetAndRelicsRemainOnReturn()
        {
            var profile = new PlayerProfile { relicMask = (1 << (int)RelicId.PoseidonTrident) | (1 << (int)RelicId.ZeusBracers) };
            var s = new RunSession(profile);
            Assert.That(s.SelectRelic(RelicId.PoseidonTrident), Is.True);
            Assert.That(s.SelectRelic(RelicId.ZeusBracers), Is.True);
            Assert.That(s.Begin(), Is.True);
            Assert.That(s.HasBoon(BoonId.ChainLightning), Is.True);
            Assert.That(s.HasBoon(BoonId.TidalStrike), Is.False);
            Assert.That(s.ChooseEntry(EntryRouteId.CityRuins), Is.True); s.EnterReward();
            Assert.That(s.ChooseBoon(BoonId.TidalStrike), Is.True);
            Assert.That(s.HasBoon(BoonId.TidalStrike), Is.True);
            Assert.That(s.Fail(), Is.True);
            Assert.That(s.ReturnToHub(), Is.True);
            Assert.That(s.Begin(), Is.True);
            Assert.That(s.HasBoon(BoonId.TidalStrike), Is.False);
            Assert.That(profile.IsUnlocked(RelicId.PoseidonTrident), Is.True);
        }
        [Test] public void PermanentRewardsCannotBeClaimedTwice()
        {
            var p = new PlayerProfile();
            var s = new RunSession(p);
            s.Begin(); s.ChooseEntry(EntryRouteId.CityRuins); s.EnterReward(); s.ChooseBoon(BoonId.QuickStep); s.ChooseRoute(RouteId.Sanctuary); s.EnterBoss();
            Assert.That(s.Win(RelicId.PoseidonTrident, 2), Is.True);
            Assert.That(s.Win(RelicId.PoseidonTrident, 2), Is.False);
            Assert.That(p.embers, Is.EqualTo(2));
            Assert.That(p.IsUnlocked(RelicId.PoseidonTrident), Is.True);
        }
        [Test] public void ShopRejectsPurchasesOutsideSanctuaryAndWithoutCurrency()
        {
            var s = new RunSession(new PlayerProfile()); s.Begin(); s.ChooseEntry(EntryRouteId.RockyCoast); s.GrantObols(10);
            Assert.That(s.Purchase(BoonId.Vitality, 7), Is.False);
            s.EnterReward(); s.ChooseBoon(BoonId.QuickStep); s.ChooseRoute(RouteId.Sanctuary);
            Assert.That(s.Purchase(BoonId.Vitality, 11), Is.False);
            Assert.That(s.Obols, Is.EqualTo(10));
            Assert.That(s.Purchase(BoonId.Vitality, 7), Is.True);
            Assert.That(s.Obols, Is.EqualTo(3));
            Assert.That(s.Purchase(BoonId.Vitality, 1), Is.False);
            Assert.That(s.Obols, Is.EqualTo(3));
        }
    }
}
