using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
namespace Sigilla.Tests
{
    public sealed class FirstRunPlayTests
    {
        static string QaPath=>Path.Combine(Path.GetTempPath(),"sigilla-qa-profile.json");
        GameFlow Flow=>GameFlow.Instance;
        static void Click(string n){
            var o=GameObject.Find(n);Assert.IsNotNull(o,n+" missing");
            var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            Assert.IsTrue(ExecuteEvents.Execute(o,data,ExecuteEvents.pointerClickHandler),n+" did not handle click");
        }
        IEnumerator WaitFor(System.Func<bool> condition,float timeout=8){
            float end=Time.realtimeSinceStartup+timeout;
            while(!condition()&&Time.realtimeSinceStartup<end)yield return null;
            Assert.IsTrue(condition(),"Timed out");
        }
        [UnitySetUp]public IEnumerator SetUp(){
            System.Environment.SetEnvironmentVariable("SIGILLA_QA_PROFILE",QaPath);
            File.WriteAllText(QaPath,JsonUtility.ToJson(new PlayerProfile()));
            if(GameFlow.Instance){Object.Destroy(GameFlow.Instance.gameObject);yield return null;}
            Time.timeScale=1;SceneManager.LoadScene("Haven");
            yield return WaitFor(()=>Flow&&Flow.Hero&&GameObject.Find("ВОССТАТЬ"));
        }
        [UnityTearDown] public IEnumerator TearDown(){
            if(GameFlow.Instance)Object.Destroy(GameFlow.Instance.gameObject);
            yield return null;Time.timeScale=1;System.Environment.SetEnvironmentVariable("SIGILLA_QA_PROFILE",null);
        }
        IEnumerator Depart(){
            Click("ВОССТАТЬ");Assert.IsTrue(Flow.Hero.AcceptInput);
            var zone=Object.FindFirstObjectByType<ZoneBindings>();
            Flow.Hero.Warp(zone.departure.position+Vector3.up*.15f);
            Assert.IsTrue(Flow.AtDeparture);Flow.Depart();
            yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Coast"&&Flow.Enemies.Count>0);
            Assert.AreEqual(RunPhase.Encounter,Flow.Run.Phase);
        }
        IEnumerator ClearWaves(){
            while(Flow.Run.Phase==RunPhase.Encounter){
                Flow.Health.Heal(1000);
                foreach(var e in Flow.Enemies.ToArray())if(e!=null)e.Hit(1000,Flow.Hero.transform.position);
                yield return WaitFor(()=>Flow.Enemies.Count>0||Flow.Run.Phase!=RunPhase.Encounter);
            }
            Assert.AreEqual(RunPhase.Reward,Flow.Run.Phase);
        }
        [UnityTest]public IEnumerator SanctuaryBossVictoryAndRelicPersists(){
            yield return Depart();
            // The first actual player strike has the expected cooldown and reduces a real enemy.
            var e=Flow.Enemies.First(x=>x.type==CombatEnemy.Kind.Soldier);
            Flow.Hero.Warp(e.transform.position+Vector3.forward*1.35f);
            float before=e.HP;Flow.Hero.Attacked.Invoke(Vector3.back);Assert.Less(e.HP,before);
            float after=e.HP;Flow.Hero.Attacked.Invoke(Vector3.back);Assert.AreEqual(after,e.HP);
            Flow.TogglePause();Assert.AreEqual(0,Time.timeScale);yield return new WaitForSecondsRealtime(.1f);Flow.TogglePause();Assert.AreEqual(1,Time.timeScale);
            yield return ClearWaves();Flow.ChooseBoon(BoonId.TidalStrike);Assert.AreEqual(RunPhase.RouteChoice,Flow.Run.Phase);
            Flow.ChooseRoute(RouteId.Sanctuary);Assert.AreEqual(RunPhase.Sanctuary,Flow.Run.Phase);
            Flow.Bless(BoonId.ChainLightning);Assert.IsTrue(Flow.Run.HasBoon(BoonId.ChainLightning));
            int obols=Flow.Run.Obols;Flow.Buy(BoonId.Vitality);Assert.AreEqual(obols-5,Flow.Run.Obols);Assert.AreEqual(125,Flow.Health.MaxHealth);
            Flow.EnterBoss();Assert.AreEqual(RunPhase.Boss,Flow.Run.Phase);Assert.AreEqual(1,Flow.Enemies.Count);
            Flow.Enemies[0].Hit(1000,Flow.Hero.transform.position);Assert.AreEqual(RunPhase.Won,Flow.Run.Phase);
            Assert.IsTrue(Flow.Run.Profile.IsUnlocked(RelicId.PoseidonTrident));
            Flow.ReturnToHaven();yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Haven"&&Flow.Hero!=null);
            Assert.AreEqual(RunPhase.Hub,Flow.Run.Phase);Assert.IsFalse(Flow.Run.HasBoon(BoonId.ChainLightning));
            var store=new ProfileStore(QaPath);Assert.IsTrue(store.TryLoad(out var data,out var message),message);
            Assert.IsTrue(data.IsUnlocked(RelicId.PoseidonTrident));Assert.IsTrue(data.priestRescued);Assert.GreaterOrEqual(data.embers,4);
        }
        [UnityTest]public IEnumerator ChallengeBranchAndDefeat(){
            yield return Depart();yield return ClearWaves();Flow.ChooseBoon(BoonId.QuickStep);Flow.ChooseRoute(RouteId.Challenge);
            Assert.AreEqual(RouteId.Challenge,Flow.Run.Route);yield return ClearWaves();
            Flow.ChooseBoon(BoonId.DashWave);Flow.EnterBoss();Assert.AreEqual(RunPhase.Boss,Flow.Run.Phase);
            Flow.MonsterStrike(Flow.Hero.transform.position,2,10000);Assert.AreEqual(RunPhase.Lost,Flow.Run.Phase);
            Flow.ReturnToHaven();yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Haven");
            Assert.AreEqual(RunPhase.Hub,Flow.Run.Phase);Assert.IsFalse(Flow.Run.Profile.IsUnlocked(RelicId.PoseidonTrident));Assert.AreEqual(0,Flow.Run.Boons.Count);
        }
    }
}
