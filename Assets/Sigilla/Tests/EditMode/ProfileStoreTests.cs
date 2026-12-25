using System;
using System.IO;
using NUnit.Framework;
namespace Sigilla.Tests
{
    public class ProfileStoreTests
    {
        private string folder;
        [SetUp] public void Setup() { folder = Path.Combine(Path.GetTempPath(), "SigillaProfileTest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder); }
        [TearDown] public void Cleanup() { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        [Test] public void ProfilePersistsAndTemporaryBoonsDoNot()
        {
            var store = new ProfileStore(Path.Combine(folder, "profile.json"));
            Assert.That(store.TryLoad(out var profile, out _), Is.True);
            profile.embers = 3; profile.Unlock(RelicId.ZeusBracers);
            Assert.That(store.TrySave(profile, out _), Is.True);
            Assert.That(store.TryLoad(out var restored, out _), Is.True);
            Assert.That(restored.embers, Is.EqualTo(3));
            Assert.That(restored.IsUnlocked(RelicId.ZeusBracers), Is.True);
            Assert.That(new RunSession(restored).Boons.Count, Is.Zero);
        }
        [Test] public void CorruptProfileIsNotOverwritten()
        {
            var path = Path.Combine(folder, "profile.json"); File.WriteAllText(path, "invalid save");
            var store = new ProfileStore(path);
            Assert.That(store.TryLoad(out _, out _), Is.False);
            Assert.That(store.TrySave(new PlayerProfile(), out _), Is.False);
            Assert.That(File.ReadAllText(path), Is.EqualTo("invalid save"));
        }
    }
}