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
        static void SendKey(Keyboard keyboard,KeyboardState state){keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,state);}
        static void SendMouse(Mouse mouse,MouseState state){mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,state);}
        IEnumerator WaitFor(System.Func<bool> condition,float timeout=8,[System.Runtime.CompilerServices.CallerLineNumber]int line=0){
            float end=Time.realtimeSinceStartup+timeout;
            while(!condition()&&Time.realtimeSinceStartup<end)yield return null;
            Assert.IsTrue(condition(),"Timed out at test line "+line+"; phase="+(Flow?Flow.Run.Phase.ToString():"none")+"; hero="+(Flow&&Flow.Hero?Flow.Hero.transform.position.ToString():"none")+"; enemy count="+(Flow?Flow.Enemies.Count:0));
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
            yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Mainland"&&Flow.Hero&&Flow.Hero.AcceptInput);Assert.AreEqual(RunPhase.Arrival,Flow.Run.Phase);Assert.AreEqual(0,Flow.Enemies.Count);var coast=Object.FindFirstObjectByType<ZoneBindings>();var hero=Flow.Hero;Flow.Hero.Warp((entry==EntryRouteId.CityRuins?coast.cityGate:coast.coastGate).position);Flow.EnterFirstRoute(entry);Assert.IsTrue(Flow.LandTransit);Assert.AreEqual(0,Flow.Enemies.Count);Flow.Hero.Warp((entry==EntryRouteId.CityRuins?coast.encounter:coast.coastalEncounter).position+Vector3.up*.15f);yield return WaitFor(()=>Flow.Enemies.Count>0);Assert.AreSame(hero,Flow.Hero);Assert.AreEqual("Mainland",SceneManager.GetActiveScene().name);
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
            yield return WaitFor(()=>Vector3.Distance(Camera.main.transform.position,Flow.Hero.transform.position+Camera.main.GetComponent<IsometricFollow>().offset)<.65f,3);yield return null;float before=e.HP;var mouse=InputSystem.AddDevice<Mouse>("SigillaAttackTest");try{var aim=Camera.main.WorldToScreenPoint(new Vector3(e.transform.position.x,Flow.Hero.transform.position.y,e.transform.position.z));Assert.IsTrue(aim.x>=0&&aim.x<Screen.width&&aim.y>=0&&aim.y<Screen.height,"Enemy must be in the actual game view");var input=new MouseState{position=new Vector2(aim.x,aim.y)};SendMouse(mouse,input);yield return null;SendMouse(mouse,input.WithButton(MouseButton.Left));yield return WaitFor(()=>e.HP<before,2);SendMouse(mouse,input);yield return null;}finally{if(mouse.added)InputSystem.RemoveDevice(mouse);}
            float after=e.HP;Flow.Hero.Attacked.Invoke(Vector3.back);Assert.AreEqual(after,e.HP);
            yield return new WaitForSeconds(.51f);Flow.Hero.Warp(e.transform.position+Vector3.forward*1.35f);yield return WaitFor(()=>Vector3.Distance(Camera.main.transform.position,Flow.Hero.transform.position+Camera.main.GetComponent<IsometricFollow>().offset)<.65f,3);var special=InputSystem.AddDevice<Mouse>("SigillaPowerTest");try{var aim=Camera.main.WorldToScreenPoint(new Vector3(e.transform.position.x,Flow.Hero.transform.position.y,e.transform.position.z));var input=new MouseState{position=new Vector2(aim.x,aim.y)};SendMouse(special,input);yield return null;SendMouse(special,input.WithButton(MouseButton.Right));yield return WaitFor(()=>e.HP<after&&Flow.PowerRemaining>0,2);float powerHp=e.HP;SendMouse(special,input);yield return null;SendMouse(special,input.WithButton(MouseButton.Right));yield return new WaitForSeconds(.25f);Assert.AreEqual(powerHp,e.HP);Assert.Greater(Flow.PowerRemaining,0);}finally{if(special.added)InputSystem.RemoveDevice(special);}
            Flow.TogglePause();Assert.AreEqual(0,Time.timeScale);yield return new WaitForSecondsRealtime(.1f);Flow.TogglePause();Assert.AreEqual(1,Time.timeScale);
            yield return ClearWaves();Flow.ChooseBoon(BoonId.TidalStrike);Assert.AreEqual(RunPhase.RouteChoice,Flow.Run.Phase);
            var region=Object.FindFirstObjectByType<ZoneBindings>();Flow.Hero.Warp(region.sanctuaryRouteGate.position+Vector3.up*.1f);Flow.ChooseRoute(RouteId.Sanctuary);Assert.IsTrue(Flow.LandTransit);Flow.Hero.Warp(region.sanctuary.position+Vector3.up*.1f);yield return WaitFor(()=>!Flow.LandTransit&&Flow.Hero&&Flow.Hero.AcceptInput);Assert.AreEqual("Mainland",SceneManager.GetActiveScene().name);Assert.AreEqual(RunPhase.Sanctuary,Flow.Run.Phase);var priest=GameObject.Find("Grove priest").GetComponentInChildren<CharacterMotion>();Assert.IsTrue(priest.animator.avatar.isValid);yield return WaitFor(()=>priest.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"),2);
            Flow.Bless(BoonId.ChainLightning);Assert.IsTrue(Flow.Run.HasBoon(BoonId.ChainLightning));
            int obols=Flow.Run.Obols;Flow.Buy(BoonId.Vitality);Assert.AreEqual(obols-5,Flow.Run.Obols);Assert.AreEqual(125,Flow.Health.MaxHealth);
            var safe=Object.FindFirstObjectByType<ZoneBindings>();Flow.Hero.Warp(safe.bossGate.position);Flow.EnterBoss();Assert.IsTrue(Flow.LandTransit);Flow.Hero.Warp(Object.FindFirstObjectByType<ZoneBindings>().boss.position+Vector3.back*3);yield return WaitFor(()=>Flow.Enemies.Count==1&&SceneManager.GetActiveScene().name=="Mainland");Assert.AreEqual(RunPhase.Boss,Flow.Run.Phase);Assert.AreEqual(1,Flow.Enemies.Count);Assert.IsTrue(Flow.Enemies[0].GetComponentInChildren<CharacterMotion>().animator.avatar.isValid);
            Flow.Enemies[0].Hit(1000,Flow.Hero.transform.position);Assert.AreEqual(RunPhase.Won,Flow.Run.Phase);
            Assert.IsTrue(Flow.Run.Profile.IsUnlocked(RelicId.PoseidonTrident));
            Flow.ReturnToHaven();yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Haven"&&Flow.Hero!=null);
            Assert.AreEqual(RunPhase.Hub,Flow.Run.Phase);Assert.IsFalse(Flow.Run.HasBoon(BoonId.ChainLightning));
            var store=new ProfileStore(QaPath);Assert.IsTrue(store.TryLoad(out var data,out var message),message);
            Assert.IsTrue(data.IsUnlocked(RelicId.PoseidonTrident));Assert.IsTrue(data.priestRescued);Assert.GreaterOrEqual(data.embers,4);
        }
        IEnumerator WalkToward(Keyboard k,Vector3 target,float tolerance=.67f,float timeout=8){
            float end=Time.realtimeSinceStartup+timeout;while(Time.realtimeSinceStartup<end){var p=Flow.Hero.transform.position;var d=target-p;d.y=0;if(d.magnitude<tolerance)break;d.Normalize();var cam=Camera.main.transform;var forward=cam.forward;forward.y=0;forward.Normalize();var right=cam.right;right.y=0;right.Normalize();var x=Vector3.Dot(d,right);var y=Vector3.Dot(d,forward);var keys=new System.Collections.Generic.List<Key>();if(Mathf.Abs(x)>.38f)keys.Add(x>0?Key.D:Key.A);if(Mathf.Abs(y)>.38f)keys.Add(y>0?Key.W:Key.S);SendKey(k,new KeyboardState(keys.ToArray()));yield return null;}
            SendKey(k,new KeyboardState());var final=target-Flow.Hero.transform.position;final.y=0;Assert.Less(final.magnitude,tolerance+.15f,"Walk failed toward "+target+" from "+Flow.Hero.transform.position+"; active keyboard="+(Keyboard.current==null?"none":Keyboard.current.name)+"; expects "+k.name+"; input="+Flow.Hero.AcceptInput);yield return null;
        }
        [UnityTest]public IEnumerator WalkFromIslandToFirstEncounterWithoutMainlandReload(){
            var k=InputSystem.AddDevice<Keyboard>("SigillaRouteWalkTest");try{yield return WalkFromHaven(k);
             var hero=Flow.Hero;var z=Object.FindFirstObjectByType<ZoneBindings>();Assert.IsFalse(Flow.CanMoveOnLand(hero.transform.position,new Vector3(0,0,-22)),"The sea should not be walkable");
             yield return WalkToward(k,new Vector3(0,0,-6));yield return WalkToward(k,new Vector3(-2,0,-1));yield return WalkToward(k,z.cityGate.position,1.3f);Assert.IsTrue(Flow.AtCityGate);SendKey(k,new KeyboardState(Key.E));yield return WaitFor(()=>Flow.LandTransit);SendKey(k,new KeyboardState());yield return null;
             var road=GameObject.Find("Mainland_Port_to_City");Assert.IsNotNull(road);var v=road.GetComponent<MeshFilter>().sharedMesh.vertices;for(int row=0;row<v.Length/7;row+=5){if(!Flow.LandTransit)break;var point=road.transform.TransformPoint(v[row*7+3]);yield return WalkToward(k,point,.8f,5);}yield return WaitFor(()=>!Flow.LandTransit&&Flow.Enemies.Count>0,5);Assert.AreSame(hero,Flow.Hero);Assert.AreEqual("Mainland",SceneManager.GetActiveScene().name);Assert.IsFalse(Flow.CanMoveOnLand(z.encounter.position,z.encounter.position+Vector3.right*16));
            }finally{if(k.added)InputSystem.RemoveDevice(k);}
        }
        IEnumerator FollowRoad(Keyboard keyboard,string name,bool reverse=false,System.Func<bool> stop=null){
            var road=GameObject.Find(name);Assert.IsNotNull(road,name);var v=road.GetComponent<MeshFilter>().sharedMesh.vertices;
            var centers=Enumerable.Range(0,v.Length/7).Select(i=>road.transform.TransformPoint(v[i*7+3])).ToArray();if(reverse)System.Array.Reverse(centers);
            Vector3 p=Flow.Hero.transform.position;int first=Enumerable.Range(0,centers.Length).OrderBy(i=>new Vector2(centers[i].x-p.x,centers[i].z-p.z).sqrMagnitude).First();
            yield return WalkToward(keyboard,centers[first],.72f,6);
            int i=first;while(i<centers.Length-1){if(stop!=null&&stop())yield break;int j=i+1;while(j<centers.Length-1&&Vector2.Distance(new Vector2(centers[i].x,centers[i].z),new Vector2(centers[j].x,centers[j].z))<1.10f&&j-i<5)j++;yield return WalkToward(keyboard,centers[j],.62f,5);i=j;}
        }
        IEnumerator PressInteract(Keyboard k){SendKey(k,new KeyboardState(Key.E));yield return null;yield return null;SendKey(k,new KeyboardState());yield return null;}
        IEnumerator WalkFromHaven(Keyboard k){
            Click("ВОССТАТЬ");var foot=GameObject.Find("Winding footpath to landing");var v=foot.GetComponent<MeshFilter>().sharedMesh.vertices;var pts=Enumerable.Range(0,v.Length/11).Select(i=>foot.transform.TransformPoint(v[i*11+5])).ToArray();var p=Flow.Hero.transform.position;
            int first=Enumerable.Range(0,pts.Length).OrderBy(i=>new Vector2(pts[i].x-p.x,pts[i].z-p.z).sqrMagnitude).First();
            for(int i=first;i<pts.Length;i+=5)yield return WalkToward(k,pts[i],.67f,6);yield return WalkToward(k,pts.Last(),.4f,5);
            Assert.Less(Flow.Hero.transform.position.z,-25.5f,"Hero walks onto the actual pier approach");Assert.IsTrue(Flow.AtDeparture);
            yield return PressInteract(k);yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Mainland"&&Flow.Hero.AcceptInput,10);
        }
        IEnumerator WalkExpedition(EntryRouteId entry,RouteId branch){
            var k=InputSystem.AddDevice<Keyboard>("SigillaFullRouteWalk");try{
              yield return WalkFromHaven(k);
              var z=Object.FindFirstObjectByType<ZoneBindings>();var hero=Flow.Hero;yield return WalkToward(k,new Vector3(0,0,-6));yield return WalkToward(k,new Vector3(-2,0,-1));
              var gate=entry==EntryRouteId.CityRuins?z.cityGate:z.coastGate;yield return WalkToward(k,gate.position,1.3f);Assert.IsTrue(entry==EntryRouteId.CityRuins?Flow.AtCityGate:Flow.AtCoastGate);
              yield return PressInteract(k);yield return WaitFor(()=>Flow.LandTransit);
              yield return FollowRoad(k,entry==EntryRouteId.CityRuins?"Mainland_Port_to_City":"Mainland_Port_to_Shore",false,()=>!Flow.LandTransit);
              yield return WaitFor(()=>Flow.Enemies.Count>0&&!Flow.LandTransit,6);
              // The ordinary keyboard travels on the route; QA eliminates waves to isolate geography from combat balance.
              yield return ClearWaves();Flow.ChooseBoon(BoonId.TidalStrike);
              yield return FollowRoad(k,entry==EntryRouteId.CityRuins?"Mainland_City_to_Crossroads":"Mainland_Shore_to_Crossroads");
              bool needCross=(entry==EntryRouteId.CityRuins&&branch==RouteId.Sanctuary)||(entry==EntryRouteId.RockyCoast&&branch==RouteId.Challenge);
              if(needCross)yield return FollowRoad(k,"Mainland_Crossroad",branch==RouteId.Challenge);
              var routeGate=branch==RouteId.Challenge?z.challengeRouteGate:z.sanctuaryRouteGate;yield return WalkToward(k,routeGate.position,1.5f);
              Assert.IsTrue(branch==RouteId.Challenge?Flow.AtChallengeRoute:Flow.AtSanctuaryRoute);
              yield return PressInteract(k);yield return WaitFor(()=>Flow.LandTransit);
              yield return FollowRoad(k,branch==RouteId.Challenge?"Mainland_Crossroad_to_Cave":"Mainland_Crossroad_to_Grove",false,()=>!Flow.LandTransit);
              yield return WaitFor(()=>!Flow.LandTransit,6);
              if(branch==RouteId.Challenge){yield return ClearWaves();Flow.ChooseBoon(BoonId.QuickStep);}
              else Assert.AreEqual(RunPhase.Sanctuary,Flow.Run.Phase);
              string last=branch==RouteId.Challenge?"Mainland_Cave_to_Boss":"Mainland_Grove_to_Boss";yield return FollowRoad(k,last,false,()=>Flow.AtBossGate);
              Assert.IsTrue(Flow.AtBossGate);yield return PressInteract(k);yield return WaitFor(()=>Flow.LandTransit);
              yield return FollowRoad(k,last,false,()=>!Flow.LandTransit);if(Flow.LandTransit)yield return WalkToward(k,z.boss.position+Vector3.back*2,1.2f);
              yield return WaitFor(()=>Flow.Run.Phase==RunPhase.Boss&&Flow.Enemies.Count==1&&!Flow.LandTransit,6);
              Assert.AreSame(hero,Flow.Hero);Assert.AreEqual("Mainland",SceneManager.GetActiveScene().name);
            }finally{if(k.added)InputSystem.RemoveDevice(k);}
        }
        [UnityTest]public IEnumerator FullKeyboardShoreCaveAndBossRoute(){yield return WalkExpedition(EntryRouteId.RockyCoast,RouteId.Challenge);}
        [UnityTest]public IEnumerator FullKeyboardCityGroveAndBossRoute(){yield return WalkExpedition(EntryRouteId.CityRuins,RouteId.Sanctuary);}
        [UnityTest]public IEnumerator NationalGeographyAndPhysicalCountryRoutes(){
            Click("ВОССТАТЬ");var z=Object.FindFirstObjectByType<ZoneBindings>();Flow.Hero.Warp(z.departure.position+Vector3.up*.15f);Flow.Depart();
            yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Mainland"&&Flow.Hero.AcceptInput,10);
            var world=Flow.Mainland;var map=Object.FindFirstObjectByType<CountryMap>();Assert.IsNotNull(map);
            Assert.GreaterOrEqual(world.countryTerrain.Length,100);Assert.AreEqual(30,map.regions.Length);
            Assert.AreEqual(16,map.routes.Count(r=>!r.bySea));Assert.AreEqual(17,map.routes.Count(r=>r.bySea));
            Assert.IsNotNull(map.zoneRaster);foreach(var region in map.regions){var p=new Vector3((region.longitude-22.112f)/.00314f,0,(region.latitude-37.027f)/.0025f);Assert.AreSame(region,map.GeographicRegionAt(p),region.label+" geographic zone");}
            foreach(var region in map.regions){Assert.IsTrue(world.TryGround(region.anchor.position,out var hit),region.label);Assert.Greater(hit.point.y,-.54f,region.label);}
            var sea=new Vector3((25.10f-22.112f)/.00314f,0,(38.20f-37.027f)/.0025f);
            Assert.IsFalse(world.CanWalk(world.harbor.position,sea,null),"Open Aegean sea must not be walkable");
            int tested=0;foreach(var route in map.routes.Where(r=>!r.bySea)){var path=route.centerline;Assert.Greater(path.Length,2,route.origin);
                for(int i=1;i<path.Length;i++){Assert.Less(Vector3.Distance(path[i],path[i-1]),2.3f,route.origin+" gap "+i);Assert.IsTrue(world.CanWalk(path[i-1],path[i],null),route.origin+" to "+route.destination+" step "+i);tested++;}
                yield return null;
            }Assert.Greater(tested,10000);
            Assert.GreaterOrEqual(world.countryLakes.Length,15);
            foreach(var lake in world.countryLakes){bool checkedLake=false;float x0=lake.outline.Min(v=>v.x),x1=lake.outline.Max(v=>v.x),z0=lake.outline.Min(v=>v.y),z1=lake.outline.Max(v=>v.y);
                for(int i=0;i<8&&!checkedLake;i++)for(int j=0;j<8&&!checkedLake;j++){var p=new Vector3(Mathf.Lerp(x0,x1,(i+.5f)/8),lake.waterLevel,Mathf.Lerp(z0,z1,(j+.5f)/8));if(lake.Contains(p)){Assert.IsFalse(world.CanWalk(p,p,null),lake.label);checkedLake=true;}}
                Assert.IsTrue(checkedLake,lake.label);
            }
            var water=GameObject.Find("Greek natural inland water");Assert.IsNotNull(water);foreach(var f in water.GetComponentsInChildren<MeshFilter>())Assert.Greater(f.sharedMesh.GetIndexCount(0),0u,f.name+" water surface");
            // Compare all four local-to-national land joins, without ignoring elevation discontinuities.
            int seams=0;for(int e=0;e<4;e++)for(int i=0;i<65;i++){float t=i/64f;Vector3 p,q;if(e<2){float x=e==0?-95:95,zp=Mathf.Lerp(-70,190,t);p=new Vector3(x-.01f,0,zp);q=new Vector3(x+.01f,0,zp);}else{float x=Mathf.Lerp(-95,95,t),zp=e==2?-70:190;p=new Vector3(x,0,zp-.01f);q=new Vector3(x,0,zp+.01f);}
                if(world.TryGround(p,out var a)&&world.TryGround(q,out var b)&&a.point.y>-.54f&&b.point.y>-.54f){Assert.Less(Mathf.Abs(a.point.y-b.point.y),.15f,"map seam "+p);seams++;}}
            Assert.Greater(seams,80);
            // Real walking across the Messenian regional boundary and back into the named national landscape.
            var cross=map.routes.First(r=>r.origin=="Messenia"&&r.destination=="Laconia").centerline;
            int edge=System.Array.FindIndex(cross,p=>p.x>95.2f);Assert.Greater(edge,8);Flow.Hero.Warp(cross[edge-8]+Vector3.up*.1f);
            var kb=InputSystem.AddDevice<Keyboard>("NationalWalkTest");try{for(int i=edge-6;i<Mathf.Min(cross.Length,edge+12);i+=2)yield return WalkToward(kb,cross[i],.7f,5);}finally{if(kb.added)InputSystem.RemoveDevice(kb);}
            Assert.Greater(Flow.Hero.transform.position.x,95);Assert.AreEqual("Mainland",SceneManager.GetActiveScene().name);
            var cave=Object.FindFirstObjectByType<CaveCutaway>();Assert.IsNotNull(cave);Flow.Hero.Warp(world.cave.position+Vector3.up*.1f);yield return WaitFor(()=>!cave.roof.enabled,2);Flow.Hero.Warp(world.harbor.position+Vector3.up*.1f);yield return WaitFor(()=>cave.roof.enabled,2);
        }
        [UnityTest]public IEnumerator HavenBuildingsReflectPersistentResidents(){
            var state=Object.FindFirstObjectByType<HavenRestoration>();Assert.IsNotNull(state);
            Assert.IsTrue(state.priestRuin.activeSelf&&state.marketRuin.activeSelf&&state.forgeRuin.activeSelf);
            foreach(var pair in new[]{new[]{state.priestRuin,state.priestOccupied},new[]{state.marketRuin,state.marketOccupied},new[]{state.forgeRuin,state.forgeOccupied}}){Assert.Less(Vector3.Distance(pair[0].transform.position,pair[1].transform.position),.01f);Assert.Less(Quaternion.Angle(pair[0].transform.rotation,pair[1].transform.rotation),.01f);}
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
                var road=GameObject.Find("Winding footpath to landing");var v=road.GetComponent<MeshFilter>().sharedMesh.vertices;var pos=Flow.Hero.transform.position;int at=Enumerable.Range(0,v.Length/11).OrderBy(i=>Vector2.Distance(new Vector2(v[i*11+5].x,v[i*11+5].z),new Vector2(pos.x,pos.z))).First();
                Vector3 target=road.transform.TransformPoint(v[Mathf.Min(v.Length/11-1,at+15)*11+5]);float timeout=Time.realtimeSinceStartup+3;
                while(Time.realtimeSinceStartup<timeout&&!motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Jog")){var d=target-Flow.Hero.transform.position;d.y=0;d.Normalize();var cam=Camera.main.transform;var forward=cam.forward;forward.y=0;forward.Normalize();var right=cam.right;right.y=0;right.Normalize();var keys=new System.Collections.Generic.List<Key>();float x=Vector3.Dot(d,right),y=Vector3.Dot(d,forward);if(Mathf.Abs(x)>.3f)keys.Add(x>0?Key.D:Key.A);if(Mathf.Abs(y)>.3f)keys.Add(y>0?Key.W:Key.S);SendKey(keyboard,new KeyboardState(keys.ToArray()));yield return null;}
                Assert.IsTrue(motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Jog"));
                SendKey(keyboard,new KeyboardState());
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Ready"),2);
                motion.Attack();yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Sword strike"),2);
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Ready"),2);
                SendKey(keyboard,new KeyboardState(Key.Space));
                yield return WaitFor(()=>motion.animator.GetCurrentAnimatorStateInfo(0).IsName("Dodge roll"),2);
                Assert.Greater(motor.DashRemaining,0);
            }finally{if(keyboard.added)InputSystem.RemoveDevice(keyboard);}
        }
        [UnityTest]public IEnumerator ChallengeBranchAndDefeat(){
            yield return Depart(EntryRouteId.RockyCoast);yield return ClearWaves();Flow.ChooseBoon(BoonId.QuickStep);var region=Object.FindFirstObjectByType<ZoneBindings>();Flow.Hero.Warp(region.challengeRouteGate.position+Vector3.up*.1f);Flow.ChooseRoute(RouteId.Challenge);Assert.IsTrue(Flow.LandTransit);Flow.Hero.Warp(region.challenge.position+Vector3.up*.1f);
            Assert.AreEqual(RouteId.Challenge,Flow.Run.Route);yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Mainland"&&Flow.Enemies.Count>0);yield return ClearWaves();
            Flow.ChooseBoon(BoonId.DashWave);Flow.Hero.Warp(region.challengeExit.position+Vector3.up*.1f);Flow.EnterBoss();Assert.IsTrue(Flow.LandTransit);Flow.Hero.Warp(Object.FindFirstObjectByType<ZoneBindings>().boss.position+Vector3.back*3);yield return WaitFor(()=>Flow.Enemies.Count==1&&SceneManager.GetActiveScene().name=="Mainland");Assert.AreEqual(RunPhase.Boss,Flow.Run.Phase);
            Flow.MonsterStrike(Flow.Hero.transform.position,2,10000);Assert.AreEqual(RunPhase.Lost,Flow.Run.Phase);
            Flow.ReturnToHaven();yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Haven");
            Assert.AreEqual(RunPhase.Hub,Flow.Run.Phase);Assert.IsFalse(Flow.Run.Profile.IsUnlocked(RelicId.PoseidonTrident));Assert.AreEqual(0,Flow.Run.Boons.Count);
        }
    }
}






