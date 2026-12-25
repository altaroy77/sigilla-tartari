using NUnit.Framework;
namespace Sigilla.Tests
{
    public class CombatRulesTests
    {
        [Test] public void RegenerationDoesNotEraseLethalDamage()
        {
            var h = new HealthPool(100, 4, 3);
            h.Receive(70); h.Tick(2.9f); Assert.That(h.Health, Is.EqualTo(30).Within(.001f));
            h.Tick(1.1f); Assert.That(h.Health, Is.EqualTo(34).Within(.001f));
            h.Receive(40); h.Tick(100); Assert.That(h.IsDead, Is.True); Assert.That(h.Health, Is.Zero);
        }
        [Test] public void DamageAndRegenAreIndependentOfFrameSize()
        {
            var a = new HealthPool(100, 4, 3); var b = new HealthPool(100, 4, 3);
            a.Receive(50); b.Receive(50);
            a.Tick(5); for(int i=0;i<50;i++) b.Tick(.1f);
            Assert.That(a.Health, Is.EqualTo(b.Health).Within(.002f));
        }
        [Test] public void LightningCanChainFromWetHitButCannotTriggerItself()
        {
            var profile = new PlayerProfile { relicMask = 1 << (int)RelicId.ZeusBracers };
            var session = new RunSession(profile); session.SelectRelic(RelicId.ZeusBracers); session.Begin();
            Assert.That(CombatRules.LightningTargets(session, HitOrigin.Weapon, true), Is.EqualTo(3));
            Assert.That(CombatRules.LightningTargets(session, HitOrigin.Weapon, false), Is.EqualTo(1));
            Assert.That(CombatRules.LightningTargets(session, HitOrigin.Lightning, true), Is.Zero);
        }
    }
}