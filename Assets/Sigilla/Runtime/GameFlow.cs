using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
namespace Sigilla
{
    public sealed class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance {get;private set;}
        public HeroMotor Hero=>zone?zone.hero:null;
        public List<CombatEnemy> Enemies {get;}=new();
        public RunSession Run {get;private set;}
        public HealthPool Health {get;private set;}
        public bool CombatRunning=>Run!=null&&Run.IsCombat&&!paused&&!menu&&!loading&&!LandTransit;
        public MainlandWorld Mainland{get;private set;} public bool OnMainland=>Mainland!=null;public bool LandTransit=>landTarget!=null; Transform landTarget,combatCenter;string travelTitle="",ambienceRegion="";float ambienceCheck;
        public Transform ObjectiveMarker=>LandTransit?landTarget:Run==null||!OnMainland?null:Run.Phase==RunPhase.RouteChoice?(Run.Route==RouteId.Challenge?zone.challengeExit:Nearer(zone.sanctuaryRouteGate,zone.challengeRouteGate)):Run.Phase==RunPhase.Sanctuary?zone.bossGate:null;
        public string LandObjective=>LandTransit?travelTitle+"  •  "+Mathf.RoundToInt(Vector3.Distance(Hero.transform.position,landTarget.position))+" м":OnMainland&&Run.Phase==RunPhase.RouteChoice?(Run.Route==RouteId.Challenge?"Следуй к выходу из пещеры":"Следуй к развилке дорог"):"";
        Transform Nearer(Transform a,Transform b)=>!a?b:!b?a:Vector3.Distance(Hero.transform.position,a.position)<Vector3.Distance(Hero.transform.position,b.position)?a:b;
        public int Wave {get;private set;} public string SanctuaryDialog {get;private set;}="" ;
        public string Notice {get;private set;}="";
        public string SaveError {get;private set;}="";
        ZoneBindings zone;
        ProfileStore store;
        GameHud hud;
        GameAudio audioDriver;
        bool paused,menu=true,loading,waveScheduled;
        float nextAttack,noticeTime,nextPower;public float PowerRemaining=>Mathf.Max(0,nextPower-Time.time);
        int targetWaves;
        Material effects;
        void Awake(){
            if(Instance&&Instance!=this){Destroy(gameObject);return;}
            Instance=this;DontDestroyOnLoad(gameObject);
                        store=ProfileStore.ForCurrentUser();
#if UNITY_EDITOR
            var qaPath=System.Environment.GetEnvironmentVariable("SIGILLA_QA_PROFILE");
            if(!string.IsNullOrWhiteSpace(qaPath))store=new ProfileStore(qaPath);
#endif
            if(!store.TryLoad(out var data,out var error)){data=new PlayerProfile();SaveError="Сохранение не прочитано. "+error;}
            Run=new RunSession(data);Health=new HealthPool(data.StartingHealth,1.7f,3.8f);
            hud=gameObject.AddComponent<GameHud>();hud.Setup(this);
            audioDriver=gameObject.AddComponent<GameAudio>();audioDriver.Setup();
            SceneManager.sceneLoaded+=Loaded;
            effects=new Material(Shader.Find("Sigilla/EffectColor")??Shader.Find("Universal Render Pipeline/Unlit"));effects.SetColor("_BaseColor",Color.white);
        }
        void Start(){BindZone();Refresh();}
        void OnDestroy(){if(Instance==this){SceneManager.sceneLoaded-=Loaded;Time.timeScale=1;Instance=null;}}
        void Loaded(Scene s,LoadSceneMode mode){landTarget=null;combatCenter=null;BindZone();if(s.name=="Mainland"&&Run.Phase==RunPhase.Arrival&&zone.arrival)Hero.SetSpawn(zone.arrival.position);Refresh();}
        void BindZone(){
            zone=FindFirstObjectByType<ZoneBindings>();Mainland=zone?zone.GetComponent<MainlandWorld>():null;
            if(!zone||!zone.hero)return;if(zone.rescuedPriest)zone.rescuedPriest.SetActive(Run.Profile.priestRescued);FindFirstObjectByType<HavenRestoration>()?.Apply(Run.Profile);
            zone.hero.Dashed+=Dash;zone.hero.Attacked+=Attack;zone.hero.PowerAttacked+=Power;zone.hero.AcceptInput=!menu&&!paused;zone.hero.GetComponentInChildren<CharacterMotion>()?.Equip(Run.Phase==RunPhase.Hub?Run.SelectedRelic:Run.StartingRelic);
            ambienceRegion=OnMainland?"Coast":SceneManager.GetActiveScene().name;audioDriver.SetAmbience(ambienceRegion);var follow=Camera.main?Camera.main.GetComponent<IsometricFollow>():null;if(follow)follow.enabled=!menu;
        }
        public void BeginGame(){menu=false;paused=false;var follow=Camera.main?Camera.main.GetComponent<IsometricFollow>():null;if(follow)follow.enabled=true;Refresh();}
        public void TogglePause(){if(menu||loading)return;paused=!paused;Time.timeScale=paused?0:1;Refresh();}
        public void ExitGame(){Application.Quit();}
        public void SetVolume(float v){if(audioDriver)audioDriver.SetVolume(v);}public void SetMusicVolume(float v){if(audioDriver)audioDriver.SetMusicVolume(v);}public void SetEffectsVolume(float v){if(audioDriver)audioDriver.SetEffectsVolume(v);}
        public void SelectRelic(RelicId id){if(Run.SelectRelic(id)){Hero?.GetComponentInChildren<CharacterMotion>()?.Equip(id);Notify("Реликвия подготовлена");Refresh();}}
        public void UpgradeTemple(){if(Run.Profile.priestRescued&&Run.Profile.UpgradeTemple(3)){Save();Notify("Храм укреплён");Refresh();}}
        void Save(){if(!store.TrySave(Run.Profile,out var e))SaveError="Сохранение не записано. "+e;}
                public bool AtDeparture=>zone&&zone.departure&&Hero&&Vector3.Distance(Hero.transform.position,zone.departure.position)<3.4f;
        public bool AtCityGate=>Run.Phase==RunPhase.Arrival&&zone&&zone.cityGate&&Hero&&Vector3.Distance(Hero.transform.position,zone.cityGate.position)<2.7f;
        public bool AtPriest=>zone&&zone.priest&&Hero&&Vector3.Distance(Hero.transform.position,zone.priest.position)<2.6f;
        public bool AtMerchant=>zone&&zone.merchant&&Hero&&Vector3.Distance(Hero.transform.position,zone.merchant.position)<2.8f;
        bool NearGate(Transform t,float d=2.7f)=>t&&Hero&&Flat(Hero.transform.position-t.position).sqrMagnitude<d*d;
        public bool AtBossGate=>zone&&!LandTransit&&NearGate(Run.Route==RouteId.Challenge?zone.challengeExit:zone.bossGate);
        public bool AtSanctuaryRoute=>OnMainland&&Run.Phase==RunPhase.RouteChoice&&Run.Route==RouteId.None&&NearGate(zone.sanctuaryRouteGate);
        public bool AtChallengeRoute=>OnMainland&&Run.Phase==RunPhase.RouteChoice&&Run.Route==RouteId.None&&NearGate(zone.challengeRouteGate);
        readonly RaycastHit[] moveHits=new RaycastHit[12];public bool CanMoveOnLand(Vector3 current,Vector3 candidate){if(OnMainland)return Mainland.CanWalk(current,candidate,CombatRunning&&combatCenter?combatCenter.position:(Vector3?)null);if(Run!=null&&Run.Phase==RunPhase.Hub){var point=new Vector3(candidate.x,current.y+2.3f,candidate.z);int count=Physics.RaycastNonAlloc(point,Vector3.down,moveHits,5.5f,~0,QueryTriggerInteraction.Ignore);float best=float.MaxValue,y=-99;for(int i=0;i<count;i++){var h=moveHits[i];if(!h.collider||h.collider is CharacterController||h.distance>=best)continue;best=h.distance;y=h.point.y;}return y>=-1.10f&&Mathf.Abs(y-current.y)<1.9f;}return true;}
        public void OpenSanctuaryDialog(string kind){if(Run.Phase!=RunPhase.Sanctuary||loading||paused||LandTransit)return;if((kind=="priest"&&AtPriest)||(kind=="merchant"&&AtMerchant)){SanctuaryDialog=kind;Refresh();}}
        public void CloseSanctuaryDialog(){SanctuaryDialog="";Refresh();}
        public void OpenHubPriestDialog(){if(Run.Phase!=RunPhase.Hub||loading||paused||!Run.Profile.priestRescued||!AtPriest)return;SanctuaryDialog="hub-priest";Refresh();}
        public bool AtCoastGate=>Run.Phase==RunPhase.Arrival&&zone&&zone.coastGate&&Hero&&Vector3.Distance(Hero.transform.position,zone.coastGate.position)<2.7f;
        public void EnterFirstRoute(EntryRouteId route){
            if(loading||paused||!((route==EntryRouteId.CityRuins&&AtCityGate)||(route==EntryRouteId.RockyCoast&&AtCoastGate)))return;
            if(Run.ChooseEntry(route)){BeginLand(route==EntryRouteId.CityRuins?zone.encounter:zone.coastalEncounter,route==EntryRouteId.CityRuins?"Следуй в разрушенный квартал":"Следуй вдоль скал");}
        }
        void BeginLand(Transform target,string objective){landTarget=target;travelTitle=objective;combatCenter=null;Refresh();}
        void UpdateLand(){if(!OnMainland||!Hero||menu||paused||loading)return;ambienceCheck-=Time.deltaTime;if(ambienceCheck<=0){ambienceCheck=.65f;var region=Mainland.RegionName(Hero.transform.position);if(region!=ambienceRegion){ambienceRegion=region;audioDriver.SetAmbience(region);}}if(!landTarget||!NearGate(landTarget,4.0f))return;landTarget=null;travelTitle="";if(Run.Phase==RunPhase.Encounter)StartEncounter(Run.Route==RouteId.Challenge);else if(Run.Phase==RunPhase.Sanctuary){Health.Heal(25);Notify("Священная роща - передышка");Refresh();}else if(Run.Phase==RunPhase.Boss)BeginBossRoom();}
        IEnumerator Travel(string scene){
            for(float t=0;t<.68f;t+=Time.unscaledDeltaTime){hud.SetFade(Mathf.SmoothStep(0,1,t/.68f));yield return null;}hud.SetFade(1);
            var operation=SceneManager.LoadSceneAsync(scene);while(!operation.isDone)yield return null;
            // Bind/position the player before revealing the new location.
            yield return null;
            for(float t=0;t<.72f;t+=Time.unscaledDeltaTime){hud.SetFade(1-Mathf.SmoothStep(0,1,t/.72f));yield return null;}
            hud.SetFade(0);loading=false;Refresh();
        }
        public void Depart(){
            if(loading||menu||paused||!AtDeparture||!Run.Begin())return;
            Health=new HealthPool(Run.Profile.StartingHealth,1.7f,3.8f);nextPower=0;menu=false;loading=true;Refresh();Sfx("depart");StartCoroutine(Travel("Mainland"));
        }
        void Update(){
            if(Run==null)return;
            var k=Keyboard.current;
            if(k!=null&&k.escapeKey.wasPressedThisFrame)TogglePause();
                        if(!menu&&!paused&&!loading&&k!=null&&k.eKey.wasPressedThisFrame){
                if(Run.Phase==RunPhase.Hub){if(SanctuaryDialog.Length>0)CloseSanctuaryDialog();else if(AtDeparture)Depart();else if(Run.Profile.priestRescued&&AtPriest)OpenHubPriestDialog();}
                else if(AtCityGate)EnterFirstRoute(EntryRouteId.CityRuins);
                else if(AtCoastGate)EnterFirstRoute(EntryRouteId.RockyCoast);else if(Run.Phase==RunPhase.RouteChoice){if(AtSanctuaryRoute)ChooseRoute(RouteId.Sanctuary);else if(AtChallengeRoute)ChooseRoute(RouteId.Challenge);else if(Run.Route==RouteId.Challenge&&AtBossGate)EnterBoss();}else if(Run.Phase==RunPhase.Sanctuary&&!LandTransit){if(SanctuaryDialog.Length>0)CloseSanctuaryDialog();else if(AtPriest)OpenSanctuaryDialog("priest");else if(AtMerchant)OpenSanctuaryDialog("merchant");else if(AtBossGate)EnterBoss();}
            }
            UpdateLand();if(CombatRunning){Health.Tick(Time.deltaTime);Hero.dashCooldown=CombatRules.DashCooldown(Run);Hero.attackCooldown=CombatRules.WeaponCooldown(Run);}
            if(noticeTime>0){noticeTime-=Time.deltaTime;if(noticeTime<=0)Notice="";}
            hud.UpdateHud();
        }
        void Refresh(){
            if(Hero)Hero.AcceptInput=!paused&&!menu&&!loading&&SanctuaryDialog.Length==0&&(Run.Phase==RunPhase.Hub||Run.Phase==RunPhase.Arrival||Run.IsCombat||Run.Phase==RunPhase.Sanctuary||Run.Phase==RunPhase.RouteChoice);
            if(audioDriver)audioDriver.SetPaused(paused||menu);
            if(hud)hud.Rebuild(menu,paused,loading);
        }
        void Notify(string msg,float sec=3){Notice=msg;noticeTime=sec;}
        public void Sfx(string cue)=>audioDriver?.Play(cue);
        void StartEncounter(bool challenge){
            if(!zone||!Hero)return;
            Enemies.Clear();Wave=0;targetWaves=challenge?2:3;waveScheduled=false;
            var center=challenge?zone.challenge:Run.EntryRoute==EntryRouteId.RockyCoast?zone.coastalEncounter:zone.encounter;combatCenter=center;Hero.SetCheckpoint(center.position);SpawnWave();Refresh();
        }
        void SpawnWave(){
            if(!CombatRunning)return;Wave++;waveScheduled=false;
            Transform center=Run.Route==RouteId.Challenge?zone.challenge:Run.EntryRoute==EntryRouteId.RockyCoast?zone.coastalEncounter:zone.encounter;
            int count=Run.Route==RouteId.Challenge?5+Wave*2:2+Wave*2;
            for(int i=0;i<count;i++){
                float a=2*Mathf.PI*i/count+Wave*.48f;float r=6f+((i%3)*1.2f);
                var pos=center.position+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                SpawnEnemy((Run.EntryRoute==EntryRouteId.RockyCoast?i%3==1:i%4==3)?CombatEnemy.Kind.Shade:CombatEnemy.Kind.Soldier,pos,1+(Wave-1)*.12f);
            }
            Notify("Волна "+Wave+" / "+targetWaves);Sfx("wave");
        }
        void SpawnEnemy(CombatEnemy.Kind kind,Vector3 pos,float scale){
            var prefab=kind==CombatEnemy.Kind.Cyclops?zone.cyclopsPrefab:kind==CombatEnemy.Kind.Shade?zone.shadePrefab:zone.soldierPrefab;
            if(!prefab)return;if(Physics.Raycast(pos+Vector3.up*5,Vector3.down,out var hit,12))pos.y=hit.point.y+.025f;var o=Instantiate(prefab,pos,Quaternion.identity);var enemy=o.GetComponent<CombatEnemy>();enemy.Setup(this,kind,scale);Enemies.Add(enemy);
        }
        public void EnemyDied(CombatEnemy enemy){
            Enemies.Remove(enemy);Run.GrantObols(enemy.type==CombatEnemy.Kind.Cyclops?20:2);if(Random.value<.25f||enemy.type==CombatEnemy.Kind.Cyclops)Run.GrantEmbers(1);Sfx("defeat");
            if(Run.Phase==RunPhase.Boss&&enemy.type==CombatEnemy.Kind.Cyclops){
                Run.Profile.priestRescued=true;Run.Win(RelicId.PoseidonTrident,4);Save();Notify("Врата временно запечатаны");Refresh();return;
            }
            if(Enemies.Count==0&&Run.Phase==RunPhase.Encounter&&!waveScheduled){
                if(Wave<targetWaves){waveScheduled=true;StartCoroutine(NextWave());}
                else {Run.EnterReward();Refresh();}
            }
        }
        IEnumerator NextWave(){yield return new WaitForSeconds(1.0f);while(paused)yield return null;if(Run.Phase==RunPhase.Encounter)SpawnWave();}
        public IEnumerable<BoonId> AvailableBoons()=>new[]{BoonId.TidalStrike,BoonId.ChainLightning,BoonId.QuickStep,BoonId.DashWave,BoonId.Vitality,BoonId.StrongerStrike,BoonId.QuickAttack}.Where(b=>!Run.HasBoon(b));
        void AddBoonHealth(BoonId b){if(b==BoonId.Vitality)Health.IncreaseMaximum(25);}
        public void ChooseBoon(BoonId b){if(Run.ChooseBoon(b)){AddBoonHealth(b);Sfx("blessing");Refresh();}}
        public void ChooseRoute(RouteId route){
            if(!OnMainland||!((route==RouteId.Sanctuary&&AtSanctuaryRoute)||(route==RouteId.Challenge&&AtChallengeRoute))||!Run.ChooseRoute(route))return;
            BeginLand(route==RouteId.Sanctuary?zone.sanctuary:zone.challenge,route==RouteId.Sanctuary?"Дойди до священной рощи":"Дойди до пещеры");
        }
        public void Buy(BoonId b){if(Run.Purchase(b,5)){AddBoonHealth(b);Sfx("blessing");Refresh();}}
        bool receivedBlessing;
        public void Bless(BoonId b){if(receivedBlessing)return;if(Run.ReceiveBlessing(b)){receivedBlessing=true;AddBoonHealth(b);Sfx("blessing");Refresh();}}
        public bool CanBless=>!receivedBlessing;
        public void EnterBoss(){
            if(!OnMainland||!AtBossGate||!Run.EnterBoss())return;SanctuaryDialog="";BeginLand(zone.boss,"Дойди до святилища циклопа"); } void BeginBossRoom(){ combatCenter=zone.boss;Hero.SetCheckpoint(zone.boss.position);SpawnEnemy(CombatEnemy.Kind.Cyclops,zone.boss.position+new Vector3(0,0,4),1);Notify("Циклоп");Sfx("wave");Refresh();
        }
        public void ReturnToHaven(){
            if(!Run.ReturnToHub())return;
            receivedBlessing=false;SanctuaryDialog="";landTarget=null;combatCenter=null;Enemies.Clear();loading=true;Health=new HealthPool(Run.Profile.StartingHealth,1.7f,3.8f);Refresh();StartCoroutine(Travel("Haven"));
        }
        void Attack(Vector3 aim){
            if(!CombatRunning){Sfx("slash");return;}if(Time.time<nextAttack)return;
            nextAttack=Time.time+CombatRules.WeaponCooldown(Run);Sfx("slash");
            var origin=Hero.transform.position;float reach=Run.StartingRelic==RelicId.PoseidonTrident?3.05f:2.25f;
            var struck=Enemies.Where(e=>e&&!e.IsDead&&(e.transform.position-origin).sqrMagnitude<reach*reach&&Vector3.Dot(aim,Flat(e.transform.position-origin).normalized)>.20f).ToArray();
            foreach(var e in struck)ApplyHit(e,CombatRules.WeaponDamage(Run),HitOrigin.Weapon,origin);
            SwingArc(origin,aim,reach);
        }
        void Power(Vector3 aim){
            if(!CombatRunning||PowerRemaining>0)return;
            nextPower=Time.time+CombatRules.PowerCooldown(Run);var origin=Hero.transform.position;float reach=CombatRules.PowerRange(Run);bool tidal=Run.StartingRelic==RelicId.PoseidonTrident;
            var struck=Enemies.Where(e=>e&&!e.IsDead&&Mathf.Abs(e.transform.position.y-origin.y)<2.7f&&Flat(e.transform.position-origin).sqrMagnitude<reach*reach&&(!tidal||Vector3.Dot(aim,Flat(e.transform.position-origin).normalized)>.26f)).ToArray();
            foreach(var e in struck)ApplyHit(e,CombatRules.PowerDamage(Run),HitOrigin.Power,origin);
            if(tidal){SwingArc(origin,aim,reach);Sfx("wave");}else{var effect=Telegraph(origin,reach,Palette.Gold);Destroy(effect,.25f);Sfx("slash");}
        }
        static Vector3 Flat(Vector3 p){p.y=0;return p;}
        void Dash(Vector3 dir){
            Sfx("dash");if(!CombatRunning||!CombatRules.CreatesDashWave(Run))return;
            var p=Hero.transform.position;foreach(var enemy in Enemies.ToArray())if(enemy&&Flat(enemy.transform.position-p).sqrMagnitude<8.5f)ApplyHit(enemy,CombatRules.DashWaveDamage,HitOrigin.DashWave,p);
            var wave=Telegraph(p,2.9f,Palette.Wet);Destroy(wave,.42f);
        }
        void ApplyHit(CombatEnemy e,float damage,HitOrigin source,Vector3 p){
            if(!e||e.IsDead)return;bool wet=e.WetSeconds>0||CombatRules.AppliesWet(Run,source);
            if(CombatRules.AppliesWet(Run,source))e.Wet(4f);
            Vector3 hit=e.transform.position;e.Hit(damage,p);Sfx("hit");HitSparks(hit+Vector3.up*.83f,source==HitOrigin.DashWave?Palette.Wet:Palette.Gold);
            int chain=CombatRules.LightningTargets(Run,source,wet);
            if(chain>0){var candidates=Enemies.Where(t=>t&&!t.IsDead&&(t.transform.position-hit).sqrMagnitude<=36f).OrderBy(t=>(t.transform.position-hit).sqrMagnitude).Take(chain).ToArray();Vector3 last=hit+Vector3.up*.8f;foreach(var x in candidates){var point=x.transform.position+Vector3.up*.8f;Lightning(last,point);x.Hit(CombatRules.LightningDamage(wet),hit);last=point;}Sfx("lightning");}
        }
        public void MonsterStrike(Vector3 p,float radius,float damage){
            if(!CombatRunning||Hero.IsDashing||Flat(Hero.transform.position-p).sqrMagnitude>radius*radius)return;
            Health.Receive(damage);Sfx("hurt");HitSparks(Hero.transform.position+Vector3.up*.8f,Palette.Danger);if(Health.IsDead){Run.Fail();Save();Refresh();}
        }
        public void SpawnBolt(Vector3 pos,Vector3 target,float damage){
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name="Shade bolt";o.transform.position=pos;o.transform.localScale=Vector3.one*.32f;Destroy(o.GetComponent<Collider>());
            var m=new Material(effects);m.SetColor("_BaseColor",Palette.Corruption*1.65f);o.GetComponent<Renderer>().sharedMaterial=m;
            var dir=target+Vector3.up*.8f-pos;o.AddComponent<ShadeBolt>().Setup(this,dir,damage);
        }
        public GameObject Telegraph(Vector3 pos,float radius,Color color){
            var o=new GameObject("Attack warning");o.transform.position=pos+Vector3.up*.065f;
            var line=o.AddComponent<LineRenderer>();line.loop=true;line.positionCount=48;line.useWorldSpace=false;line.widthMultiplier=.08f;line.material=effects;line.startColor=line.endColor=color;
            for(int i=0;i<48;i++){float a=i*2*Mathf.PI/48;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
            return o;
        }
        void SwingArc(Vector3 origin,Vector3 aim,float reach){
            var o=new GameObject("Golden sword sweep");o.transform.position=origin+Vector3.up*.64f;var l=o.AddComponent<LineRenderer>();l.useWorldSpace=false;l.positionCount=24;l.material=effects;l.widthMultiplier=.16f;l.startColor=l.endColor=Palette.Gold;
            for(int i=0;i<24;i++){float angle=Mathf.Lerp(-76,76,i/23f);var dir=Quaternion.Euler(0,angle,0)*aim;l.SetPosition(i,dir*(reach*.86f));}
            var curve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.23f,1),new Keyframe(.72f,.65f),new Keyframe(1,0));l.widthCurve=curve;var fx=o.AddComponent<TransientEffect>();fx.duration=.18f;fx.line=l;
        }
        void HitSparks(Vector3 p,Color tint){
            var obj=new GameObject("Brief impact sparks");obj.transform.position=p;
            var ps=obj.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.playOnAwake=false;main.duration=.16f;main.loop=false;main.startLifetime=new ParticleSystem.MinMaxCurve(.09f,.23f);main.startSpeed=new ParticleSystem.MinMaxCurve(2.1f,4.0f);main.startSize=new ParticleSystem.MinMaxCurve(.045f,.095f);main.startColor=tint;main.gravityModifier=.8f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=15;
            var em=ps.emission;em.enabled=true;em.rateOverTime=0;em.SetBursts(new[]{new ParticleSystem.Burst(0,8)});
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.13f;
            var rr=ps.GetComponent<ParticleSystemRenderer>();rr.material=effects;ps.Play();Destroy(obj,.55f);
        }
        void Lightning(Vector3 a,Vector3 b){
            var o=new GameObject("Chain lightning");var l=o.AddComponent<LineRenderer>();l.positionCount=6;l.widthMultiplier=.065f;l.material=effects;l.startColor=l.endColor=Palette.Lightning;
            for(int i=0;i<6;i++)l.SetPosition(i,Vector3.Lerp(a,b,i/5f)+(i==0||i==5?Vector3.zero:Random.insideUnitSphere*.25f));Destroy(o,.15f);
        }
    }
}










