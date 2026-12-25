using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;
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
        IEnumerator Depart(EntryRouteId entry){
            Click("ВОССТАТЬ");Assert.IsTrue(Flow.Hero.AcceptInput);
            var zone=Object.FindFirstObjectByType<ZoneBindings>();
            Flow.Hero.Warp(zone.departure.position+Vector3.up*.15f);
            Assert.IsTrue(Flow.AtDeparture);Flow.Depart();
            yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Coast"&&Flow.Hero&&Flow.Hero.AcceptInput);Assert.AreEqual(RunPhase.Arrival,Flow.Run.Phase);Assert.AreEqual(0,Flow.Enemies.Count);var coast=Object.FindFirstObjectByType<ZoneBindings>();Flow.Hero.Warp((entry==EntryRouteId.CityRuins?coast.cityGate:coast.coastGate).position);Flow.EnterFirstRoute(entry);yield return WaitFor(()=>Flow.Enemies.Count>0);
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
            yield return Depart(EntryRouteId.CityRuins);
            // The first actual player strike has the expected cooldown and reduces a real enemy.
            var e=Flow.Enemies.First(x=>x.type==CombatEnemy.Kind.Soldier);
            Flow.Hero.Warp(e.transform.position+Vector3.forward*1.35f);
            float before=e.HP;var mouse=InputSystem.AddDevice<Mouse>("SigillaAttackTest");try{var aim=Camera.main.WorldToScreenPoint(new Vector3(e.transform.position.x,Flow.Hero.transform.position.y,e.transform.position.z));var input=new MouseState{position=new Vector2(aim.x,aim.y)};InputSystem.QueueStateEvent(mouse,input.WithButton(MouseButton.Left));yield return WaitFor(()=>e.HP<before,2);InputSystem.QueueStateEvent(mouse,input);yield return null;}finally{if(mouse.added)InputSystem.RemoveDevice(mouse);}
            float after=e.HP;Flow.Hero.Attacked.Invoke(Vector3.back);Assert.AreEqual(after,e.HP);
            yield return new WaitForSeconds(.51f);Flow.Hero.Warp(e.transform.position+Vector3.forward*1.35f);var special=InputSystem.AddDevice<Mouse>("SigillaPowerTest");try{var aim=Camera.main.WorldToScreenPoint(e.transform.position);var input=new MouseState{position=new Vector2(aim.x,aim.y)};InputSystem.QueueStateEvent(special,input.WithButton(MouseButton.Right));yield return WaitFor(()=>e.HP<after&&Flow.PowerRemaining>0,2);float powerHp=e.HP;InputSystem.QueueStateEvent(special,input);yield return null;InputSystem.QueueStateEvent(special,input.WithButton(MouseButton.Right));yield return new WaitForSeconds(.25f);Assert.AreEqual(powerHp,e.HP);Assert.Greater(Flow.PowerRemaining,0);}finally{if(special.added)InputSystem.RemoveDevice(special);}
            Flow.TogglePause();Assert.AreEqual(0,Time.timeScale);yield return new WaitForSecondsRealtime(.1f);Flow.TogglePause();Assert.AreEqual(1,Time.timeScale);
            yield return ClearWaves();Flow.ChooseBoon(BoonId.TidalStrike);Assert.AreEqual(RunPhase.RouteChoice,Flow.Run.Phase);
            Flow.ChooseRoute(RouteId.Sanctuary);yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Sanctuary"&&Flow.Hero&&Flow.Hero.AcceptInput);Assert.AreEqual(RunPhase.Sanctuary,Flow.Run.Phase);var priest=GameObject.Find("Grove priest").GetComponentInChildren<CharacterMotion>();Assert.IsTrue(priest.animator.avatar.isValid);yield return WaitFor(()=>priest.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"),2);
            Flow.Bless(BoonId.ChainLightning);Assert.IsTrue(Flow.Run.HasBoon(BoonId.ChainLightning));
            int obols=Flow.Run.Obols;Flow.Buy(BoonId.Vitality);Assert.AreEqual(obols-5,Flow.Run.Obols);Assert.AreEqual(125,Flow.Health.MaxHealth);
            var safe=Object.FindFirstObjectByType<ZoneBindings>();Flow.Hero.Warp(safe.bossGate.position);Flow.EnterBoss();yield return WaitFor(()=>Flow.Enemies.Count==1&&SceneManager.GetActiveScene().name=="BossTemple");Assert.AreEqual(RunPhase.Boss,Flow.Run.Phase);Assert.AreEqual(1,Flow.Enemies.Count);Assert.IsTrue(Flow.Enemies[0].GetComponentInChildren<CharacterMotion>().animator.avatar.isValid);
            Flow.Enemies[0].Hit(1000,Flow.Hero.transform.position);Assert.AreEqual(RunPhase.Won,Flow.Run.Phase);
            Assert.IsTrue(Flow.Run.Profile.IsUnlocked(RelicId.PoseidonTrident));
            Flow.ReturnToHaven();yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Haven"&&Flow.Hero!=null);
            Assert.AreEqual(RunPhase.Hub,Flow.Run.Phase);Assert.IsFalse(Flow.Run.HasBoon(BoonId.ChainLightning));
            var store=new ProfileStore(QaPath);Assert.IsTrue(store.TryLoad(out var data,out var message),message);
            Assert.IsTrue(data.IsUnlocked(RelicId.PoseidonTrident));Assert.IsTrue(data.priestRescued);Assert.GreaterOrEqual(data.embers,4);
        }
        [UnityTest]public IEnumerator HavenBuildingsReflectPersistentResidents(){
            var state=Object.FindFirstObjectByType<HavenRestoration>();Assert.IsNotNull(state);
            Assert.IsTrue(state.priestRuin.activeSelf&&state.marketRuin.activeSelf&&state.forgeRuin.activeSelf);
            Assert.IsFalse(state.priestOccupied.activeSelf||state.marketOccupied.activeSelf||state.forgeOccupied.activeSelf);
            state.Apply(new PlayerProfile{priestRescued=true,merchantRecruited=true,smithRecruited=true});
            Assert.IsTrue(state.priestOccupied.activeSelf&&state.marketOccupied.activeSelf&&state.forgeOccupied.activeSelf);
            Assert.IsFalse(state.priestRuin.activeSelf||state.marketRuin.activeSelf||state.forgeRuin.activeSelf);
            yield return null;
            state.Apply(Flow.Run.Profile);
        }
        [UnityTest]public IEnumerator HeroAnimatorRestWalkAttackAndRoll(){
            Click("ВОССТАТЬ");
            var motor=Flow.Hero;var motion=motor.GetComponentInChildren<CharacterMotion>();
            Assert.IsNotNull(motion);Assert.IsTrue(motion.animator.avatar.isValid&&motion.animator.avatar.isHuman);
            yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Ready"));
            var keyboard=InputSystem.AddDevice<Keyboard>("SigillaAnimationTest");
            try{
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.S,Key.A));
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Jog"),2);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Ready"),2);
                motion.Attack();yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Sword strike"),2);
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Ready"),2);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Dodge roll"),2);
                Assert.Greater(motor.DashRemaining,0);
            }finally{if(keyboard.added)InputSystem.RemoveDevice(keyboard);}
        }
        [UnityTest]public IEnumerator ChallengeBranchAndDefeat(){
            yield return Depart(EntryRouteId.RockyCoast);yield return ClearWaves();Flow.ChooseBoon(BoonId.QuickStep);Flow.ChooseRoute(RouteId.Challenge);
            Assert.AreEqual(RouteId.Challenge,Flow.Run.Route);yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Cave"&&Flow.Enemies.Count>0);yield return ClearWaves();
            Flow.ChooseBoon(BoonId.DashWave);Flow.EnterBoss();yield return WaitFor(()=>Flow.Enemies.Count==1&&SceneManager.GetActiveScene().name=="BossTemple");Assert.AreEqual(RunPhase.Boss,Flow.Run.Phase);
            Flow.MonsterStrike(Flow.Hero.transform.position,2,10000);Assert.AreEqual(RunPhase.Lost,Flow.Run.Phase);
            Flow.ReturnToHaven();yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Haven");
            Assert.AreEqual(RunPhase.Hub,Flow.Run.Phase);Assert.IsFalse(Flow.Run.Profile.IsUnlocked(RelicId.PoseidonTrident));Assert.AreEqual(0,Flow.Run.Boons.Count);
        }
    }
}




