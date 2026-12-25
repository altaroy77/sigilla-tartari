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
        public bool CombatRunning=>Run!=null&&Run.IsCombat&&!paused&&!menu&&!loading;
        public int Wave {get;private set;}
        public string Notice {get;private set;}="";
        public string SaveError {get;private set;}="";
        ZoneBindings zone;
        ProfileStore store;
        GameHud hud;
        GameAudio audioDriver;
        bool paused,menu=true,loading,waveScheduled;
        float nextAttack,noticeTime;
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
            effects=new Material(Shader.Find("Universal Render Pipeline/Unlit"));effects.SetColor("_BaseColor",Palette.Danger);
        }
        void Start(){BindZone();Refresh();}
        void OnDestroy(){if(Instance==this){SceneManager.sceneLoaded-=Loaded;Time.timeScale=1;Instance=null;}}
        void Loaded(Scene s,LoadSceneMode mode){loading=false;BindZone();if(s.name=="Coast"&&Run.Phase==RunPhase.Encounter)StartEncounter(false);Refresh();}
        void BindZone(){
            zone=FindFirstObjectByType<ZoneBindings>();
            if(!zone||!zone.hero)return;
            zone.hero.Dashed+=Dash;zone.hero.Attacked+=Attack;zone.hero.AcceptInput=!menu&&!paused;
            audioDriver.SetAmbience(SceneManager.GetActiveScene().name=="Haven");
        }
        public void BeginGame(){menu=false;paused=false;Refresh();}
        public void TogglePause(){if(menu||loading)return;paused=!paused;Time.timeScale=paused?0:1;Refresh();}
        public void ExitGame(){Application.Quit();}
        public void SetVolume(float v){if(audioDriver)audioDriver.SetVolume(v);}
        public void SelectRelic(RelicId id){if(Run.SelectRelic(id)){Notify("Реликвия подготовлена");Refresh();}}
        public void UpgradeTemple(){if(Run.Profile.UpgradeTemple(3)){Save();Notify("Храм укреплён");Refresh();}}
        void Save(){if(!store.TrySave(Run.Profile,out var e))SaveError="Сохранение не записано. "+e;}
        public bool AtDeparture=>zone&&zone.departure&&Hero&&Vector3.Distance(Hero.transform.position,zone.departure.position)<3.3f;
        public void Depart(){
            if(loading||menu||paused||!AtDeparture||!Run.Begin())return;
            Health=new HealthPool(Run.Profile.StartingHealth,1.7f,3.8f);menu=false;loading=true;Refresh();SceneManager.LoadScene("Coast");
        }
        void Update(){
            if(Run==null)return;
            var k=Keyboard.current;
            if(k!=null&&k.escapeKey.wasPressedThisFrame)TogglePause();
            if(!menu&&!paused&&!loading&&Run.Phase==RunPhase.Hub&&k!=null&&k.eKey.wasPressedThisFrame&&AtDeparture)Depart();
            if(CombatRunning){Health.Tick(Time.deltaTime);Hero.dashCooldown=CombatRules.DashCooldown(Run);}
            if(noticeTime>0){noticeTime-=Time.deltaTime;if(noticeTime<=0)Notice="";}
            hud.UpdateHud();
        }
        void Refresh(){
            if(Hero)Hero.AcceptInput=!paused&&!menu&&!loading&&(Run.Phase==RunPhase.Hub||Run.IsCombat||Run.Phase==RunPhase.Sanctuary);
            if(audioDriver)audioDriver.SetPaused(paused||menu);
            if(hud)hud.Rebuild(menu,paused,loading);
        }
        void Notify(string msg,float sec=3){Notice=msg;noticeTime=sec;}
        public void Sfx(string cue)=>audioDriver?.Play(cue);
        void StartEncounter(bool challenge){
            if(!zone||!Hero)return;
            Enemies.Clear();Wave=0;targetWaves=challenge?2:3;waveScheduled=false;
            Hero.SetSpawn((challenge?zone.challenge:zone.encounter).position);SpawnWave();Refresh();
        }
        void SpawnWave(){
            if(!CombatRunning)return;Wave++;waveScheduled=false;
            Transform center=Run.Route==RouteId.Challenge?zone.challenge:zone.encounter;
            int count=Run.Route==RouteId.Challenge?5+Wave*2:2+Wave*2;
            for(int i=0;i<count;i++){
                float a=2*Mathf.PI*i/count+Wave*.48f;float r=6f+((i%3)*1.2f);
                var pos=center.position+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                SpawnEnemy(i%4==3?CombatEnemy.Kind.Shade:CombatEnemy.Kind.Soldier,pos,1+(Wave-1)*.12f);
            }
            Notify("Волна "+Wave+" / "+targetWaves);Sfx("wave");
        }
        void SpawnEnemy(CombatEnemy.Kind kind,Vector3 pos,float scale){
            var prefab=kind==CombatEnemy.Kind.Cyclops?zone.cyclopsPrefab:kind==CombatEnemy.Kind.Shade?zone.shadePrefab:zone.soldierPrefab;
            if(!prefab)return;var o=Instantiate(prefab,pos,Quaternion.identity);var enemy=o.GetComponent<CombatEnemy>();enemy.Setup(this,kind,scale);Enemies.Add(enemy);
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
            if(!Run.ChooseRoute(route))return;
            if(route==RouteId.Sanctuary){Hero.SetSpawn(zone.sanctuary.position);Health.Heal(25);Notify("Святилище - передышка");Refresh();}
            else StartEncounter(true);
        }
        public void Buy(BoonId b){if(Run.Purchase(b,5)){AddBoonHealth(b);Sfx("blessing");Refresh();}}
        bool receivedBlessing;
        public void Bless(BoonId b){if(receivedBlessing)return;if(Run.ReceiveBlessing(b)){receivedBlessing=true;AddBoonHealth(b);Sfx("blessing");Refresh();}}
        public bool CanBless=>!receivedBlessing;
        public void EnterBoss(){
            if(!Run.EnterBoss())return;
            Hero.SetSpawn(zone.boss.position+new Vector3(0,0,-6));SpawnEnemy(CombatEnemy.Kind.Cyclops,zone.boss.position+new Vector3(0,0,4),1);Notify("Циклоп");Sfx("wave");Refresh();
        }
        public void ReturnToHaven(){
            if(!Run.ReturnToHub())return;
            receivedBlessing=false;Enemies.Clear();loading=true;Health=new HealthPool(Run.Profile.StartingHealth,1.7f,3.8f);Refresh();SceneManager.LoadScene("Haven");
        }
        void Attack(Vector3 aim){
            if(!CombatRunning||Time.time<nextAttack)return;
            nextAttack=Time.time+CombatRules.WeaponCooldown(Run);Sfx("slash");
            var origin=Hero.transform.position;float reach=Run.StartingRelic==RelicId.PoseidonTrident?3.05f:2.25f;
            var struck=Enemies.Where(e=>e&&!e.IsDead&&(e.transform.position-origin).sqrMagnitude<reach*reach&&Vector3.Dot(aim,Flat(e.transform.position-origin).normalized)>.20f).ToArray();
            foreach(var e in struck)ApplyHit(e,CombatRules.WeaponDamage(Run),HitOrigin.Weapon,origin);
            var feedback=Telegraph(origin+aim*1.1f,reach*.48f,Palette.Gold);Destroy(feedback,.12f);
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
            Vector3 hit=e.transform.position;e.Hit(damage,p);Sfx("hit");
            int chain=CombatRules.LightningTargets(Run,source,wet);
            if(chain>0){var candidates=Enemies.Where(t=>t&&!t.IsDead&&(t.transform.position-hit).sqrMagnitude<=36f).OrderBy(t=>(t.transform.position-hit).sqrMagnitude).Take(chain).ToArray();Vector3 last=hit+Vector3.up*.8f;foreach(var x in candidates){var point=x.transform.position+Vector3.up*.8f;Lightning(last,point);x.Hit(CombatRules.LightningDamage(wet),hit);last=point;}Sfx("lightning");}
        }
        public void MonsterStrike(Vector3 p,float radius,float damage){
            if(!CombatRunning||Hero.IsDashing||Flat(Hero.transform.position-p).sqrMagnitude>radius*radius)return;
            Health.Receive(damage);Sfx("hurt");if(Health.IsDead){Run.Fail();Save();Refresh();}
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
        void Lightning(Vector3 a,Vector3 b){
            var o=new GameObject("Chain lightning");var l=o.AddComponent<LineRenderer>();l.positionCount=6;l.widthMultiplier=.065f;l.material=effects;l.startColor=l.endColor=Palette.Lightning;
            for(int i=0;i<6;i++)l.SetPosition(i,Vector3.Lerp(a,b,i/5f)+(i==0||i==5?Vector3.zero:Random.insideUnitSphere*.25f));Destroy(o,.15f);
        }
    }
}


