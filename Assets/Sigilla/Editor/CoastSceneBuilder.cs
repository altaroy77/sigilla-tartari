using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Sigilla.EditorTools
{
 public static partial class CoastSceneBuilder
 {
  const string Art="Assets/Sigilla/Art/";
  static Material stone,plaster,clay,wood,earth,bronze,shadow,corruption,green,cloth,skin;
  static Material M(string n,Color c){string p=Art+"Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.10f);EditorUtility.SetDirty(m);return m;}
  static GameObject Group(string name,Transform p=null,Vector3 pos=default){var g=new GameObject(name);if(p)g.transform.SetParent(p,false);g.transform.localPosition=pos;return g;}
  static GameObject S(string n,PrimitiveType type,Transform parent,Vector3 p,Vector3 size,Material m,bool coll=false,Quaternion q=default){var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;if(q!=default)o.transform.localRotation=q;o.GetComponent<Renderer>().sharedMaterial=m;if(!coll)Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
  static GameObject B(string n,Transform p,Vector3 at,Vector3 size,Material m,bool coll=false,Quaternion q=default)=>S(n,PrimitiveType.Cube,p,at,size,m,coll,q);
  static GameObject E(string n,Transform p,Vector3 at,Vector3 size,Material m)=>S(n,PrimitiveType.Sphere,p,at,size,m);
  static GameObject Link(string n,Transform p,Vector3 a,Vector3 b,float w,Material m){var d=b-a;return S(n,PrimitiveType.Capsule,p,(a+b)*.5f,new(w,d.magnitude*.5f+w*.12f,w),m,false,Quaternion.FromToRotation(Vector3.up,d));}
  static GameObject SavePrefab(GameObject g,string n){var result=PrefabUtility.SaveAsPrefabAsset(g,Art+"Prefabs/"+n+".prefab");Object.DestroyImmediate(g);return result;}
  static GameObject HeroPrefab(Transform original){
   var g=Group("Hero");var copy=Object.Instantiate(original.gameObject,g.transform,false);copy.name="Returned hero";copy.transform.localPosition=Vector3.zero;copy.transform.localRotation=Quaternion.identity;copy.transform.localScale=Vector3.one;
   g.AddComponent<CharacterController>();g.AddComponent<HeroMotor>();return SavePrefab(g,"ReturnedHero");
  }
  static GameObject SoldierPrefab(GameObject hero,bool shade){
   var g=Group(shade?"Shade":"Corrupted hoplite");var art=Object.Instantiate(hero.transform.Find("Returned hero").gameObject,g.transform,false);art.name="Art";art.transform.localRotation=Quaternion.identity;
   foreach(var r in art.GetComponentsInChildren<Renderer>()){
     if(r.name.Contains("Head")||r.name.Contains("arm")||r.name.Contains("Shin")||r.name.Contains("Thigh")||r.name.Contains("Hand")||r.name.Contains("Neck"))r.sharedMaterial=shade?corruption:skin;
     if(r.name.Contains("chiton")||r.name.Contains("drapery"))r.sharedMaterial=shade?corruption:cloth;
   }
   if(!shade){
     E("Bronze Corinthian helmet",art.transform,new(0,1.77f,0),new(.35f,.34f,.31f),bronze);B("Dark eye slit",art.transform,new(0,1.73f,.16f),new(.22f,.055f,.05f),shadow);
     B("Helmet crest",art.transform,new(0,1.96f,-.015f),new(.07f,.13f,.29f),cloth);
     S("Aspis shield",PrimitiveType.Cylinder,art.transform,new(-.41f,1.12f,.18f),new(.73f,.07f,.73f),bronze,false,Quaternion.Euler(90,0,0));S("Shield boss",PrimitiveType.Cylinder,art.transform,new(-.41f,1.12f,.27f),new(.21f,.08f,.21f),stone,false,Quaternion.Euler(90,0,0));
   }else{
     E("Shaded hood",art.transform,new(0,1.72f,-.03f),new(.40f,.48f,.38f),shadow);
     E("Spectral mask",art.transform,new(0,1.69f,.16f),new(.23f,.25f,.10f),corruption);
     E("Glowing left eye",art.transform,new(-.065f,1.72f,.216f),new(.05f,.034f,.028f),bronze);E("Glowing right eye",art.transform,new(.065f,1.72f,.216f),new(.05f,.034f,.028f),bronze);
     B("Wand",art.transform,new(.48f,1.0f,.16f),new(.07f,1.42f,.07f),wood, false,Quaternion.Euler(0,0,-11));
   }
   g.AddComponent<CharacterController>();g.AddComponent<CombatEnemy>();return SavePrefab(g,shade?"TartarShade":"CorruptHoplite");
  }
  static GameObject CyclopsPrefab(){
   var g=Group("Cyclops");var a=Group("Art",g.transform).transform;
   var giant=M("M_Cyclops_skin",new(.48f,.36f,.25f));var leather=M("M_Cyclops_leather",new(.23f,.15f,.12f));var white=M("M_Cyclops_eye",new(.88f,.78f,.51f));var iris=M("M_Cyclops_iris",new(.75f,.30f,.09f));
   E("Broad barrel torso",a,new(0,2.4f,0),new(1.85f,1.83f,1.02f),giant);E("Belly",a,new(0,1.88f,.14f),new(1.64f,1.15f,1.10f),giant);E("Head",a,new(0,3.54f,.03f),new(.91f,.93f,.77f),giant);
   E("Brow",a,new(0,3.68f,.40f),new(.67f,.25f,.12f),leather);E("Single eye",a,new(0,3.56f,.417f),new(.42f,.28f,.16f),white);E("Iris",a,new(0,3.56f,.516f),new(.19f,.19f,.045f),iris);E("Pupil",a,new(0,3.56f,.545f),new(.075f,.13f,.022f),shadow);E("Jaw",a,new(0,3.25f,.25f),new(.59f,.27f,.49f),giant);
   E("Leather loincloth",a,new(0,1.45f,0),new(1.35f,.77f,.87f),leather);B("Bronze girdle",a,new(0,1.69f,.31f),new(1.35f,.24f,.30f),bronze);
   foreach(int side in new[]{-1,1}){
    var sh=new Vector3(side*.82f,2.93f,0);var el=new Vector3(side*1.25f,2.23f,.02f);var ha=new Vector3(side*1.32f,1.55f,.25f);
    Link("Giant upper arm",a,sh,el,.67f,giant);Link("Giant forearm",a,el,ha,.56f,giant);E("Clenched hand",a,ha,new(.43f,.48f,.43f),giant);
    Link("Giant thigh",a,new(side*.46f,1.42f,0),new(side*.53f,.78f,.13f),.63f,giant);Link("Giant calf",a,new(side*.53f,.78f,.13f),new(side*.56f,.24f,.12f),.49f,giant);E("Heavy foot",a,new(side*.56f,.12f,.30f),new(.62f,.25f,.91f),leather);
   }
   Link("Olivewood club",a,new(1.31f,1.56f,.24f),new(1.74f,.25f,.54f),.24f,wood);E("Stone mace head",a,new(1.75f,.45f,.54f),new(.72f,.82f,.68f),stone);
   g.AddComponent<CharacterController>();g.AddComponent<CombatEnemy>();return SavePrefab(g,"Cyclops");
  }
  static Mesh Lathe(string name,float[] y,float[] r,int n=24){
   var v=new List<Vector3>();var ti=new List<int>();for(int j=0;j<y.Length;j++)for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;v.Add(new(Mathf.Cos(a)*r[j],y[j],Mathf.Sin(a)*r[j]));}
   for(int j=0;j<y.Length-1;j++)for(int i=0;i<n;i++){int a=j*n+i,b=j*n+(i+1)%n,c=(j+1)*n+i,d=(j+1)*n+(i+1)%n;ti.AddRange(new[]{a,c,b,b,c,d});}
   var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(ti,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var p=Art+"Models/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,p);return mesh;
  }
  static void Jar(Transform p,Vector3 pos,Mesh mesh,Material mat,float scale=1){
    var g=Group("Terracotta amphora",p,pos);g.transform.localScale=Vector3.one*scale;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
    for(int s=-1;s<=1;s+=2){Link("Amphora handle",g.transform,new(s*.21f,.65f,0),new(s*.31f,.45f,0),.09f,mat);Link("Amphora handle bottom",g.transform,new(s*.31f,.45f,0),new(s*.24f,.38f,0),.08f,mat);}
  }
  static void House(Transform root,Vector3 pos,float angle,bool ruin,Mesh jar){
   var h=Group(ruin?"Burned fisher house":"Limestone house",root,pos).transform;h.localRotation=Quaternion.Euler(0,angle,0);
   B("Foundation",h,new(0,.1f,0),new(5.5f,.2f,4.0f),stone,true);
   B("West wall",h,new(-2.51f,1.55f,0),new(.38f,2.7f,3.8f),plaster,true);
   B("East wall",h,new(2.51f,ruin?1.05f:1.55f,0),new(.38f,ruin?1.7f:2.7f,3.8f),plaster,true);
   B("Rear wall",h,new(0,1.55f,1.75f),new(5.02f,2.7f,.38f),plaster,true);
   for(int s=-1;s<=1;s+=2){B("Door jamb and wall",h,new(s*1.62f,1.55f,-1.75f),new(1.92f,2.7f,.38f),plaster,true);}
   B("Door lintel",h,new(0,2.62f,-1.75f),new(1.35f,.50f,.44f),wood,true);
   if(!ruin)B("Dark doorway",h,new(0,1.18f,-1.74f),new(1.22f,2.16f,.12f),shadow);
   for(int side=-1;side<=1;side+=2){
    if(ruin&&side==1)continue;var rot=Quaternion.Euler(0,0,-side*20);
    B("Roof tiles",h,new(side*1.38f,3.24f,0),new(2.95f,.16f,4.10f),clay,false,rot);
    for(int i=0;i<13;i++)B("Terracotta ridges",h,new(side*1.38f,3.34f,-1.94f+i*.32f),new(2.95f,.065f,.08f),clay,false,rot);
   }
   if(ruin){B("Fallen timber",h,new(.75f,.4f,.55f),new(.18f,.18f,3.8f),wood,false,Quaternion.Euler(4,28,12));B("Scattered broken lintel",h,new(2.2f,.25f,-2.05f),new(1.25f,.38f,.46f),stone,false,Quaternion.Euler(0,20,7));}
   Jar(h,new(-1.6f,.2f,-2.45f),jar,clay,1.1f);Jar(h,new(-2.16f,.2f,-2.2f),jar,clay,.75f);
  }
  static void Wall(Transform root,Vector3 pos,float length,float angle,float high=1.6f){
   var g=Group("Rough ashlar wall",root,pos).transform;g.localRotation=Quaternion.Euler(0,angle,0);
   B("Wall core",g,new(0,high*.5f,0),new(length,high,.55f),stone,true);
   int n=Mathf.CeilToInt(length/1.1f);for(int row=0;row<3;row++)for(int i=0;i<n;i++){
    float width=length/n;B("Ashlar block",g,new(-length*.5f+width*(i+.5f),row*high/3+high/6,0),new(width-.035f,high/3-.027f,.59f),row==2?plaster:stone);
   }
  }
  static void Pave(Transform root,Vector3 center,float size){
   var rng=new System.Random((int)(center.x*70+center.z*137));int n=Mathf.FloorToInt(size/1.25f);
   for(int i=0;i<n;i++)for(int j=0;j<n;j++){ if(rng.NextDouble()<.11)continue;float x=center.x-size*.5f+i*1.25f+.6f,z=center.z-size*.5f+j*1.25f+.6f;
    B("Weathered limestone paver",root,new(x,.025f,z),new(1.18f,.048f,1.18f),rng.NextDouble()<.18?plaster:stone,false,Quaternion.Euler(0,(float)(rng.NextDouble()-.5)*3,0));}
  }
  static void Torch(Transform p,Vector3 at){
   var o=Group("Brazier",p,at).transform;S("Bronze bowl",PrimitiveType.Cylinder,o,new(0,.63f,0),new(.70f,.12f,.70f),bronze);S("Stone support",PrimitiveType.Cylinder,o,new(0,.32f,0),new(.28f,.32f,.28f),stone,true);
   var flame=M("M_Brazier_ember",new(.86f,.31f,.07f));E("Ember heart",o,new(0,.83f,0),new(.40f,.45f,.39f),flame);
   var l=Group("Warm brazier light",o,new(0,1.06f,0)).AddComponent<Light>();l.type=LightType.Point;l.color=new(1,.44f,.13f);l.intensity=2;l.range=4.5f;
  }
  static void CombatArea(Transform env,Vector3 c,bool boss,Mesh jar){
   var p=Group(boss?"Broken seal courtyard":"Ruined village courtyard",env,c).transform;
   Pave(p,Vector3.zero,20);
   for(int side=-1;side<=1;side+=2){
     Wall(p,new(side*11.8f,0,0),21,90,boss?2.45f:1.65f);
     Wall(p,new(0,0,side*11.8f),23,0,boss?2.45f:1.65f);
     Torch(p,new(side*9.5f,0,9.5f));
   }
   for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f+.37f;var pos=new Vector3(Mathf.Cos(a)*9.1f,0,Mathf.Sin(a)*9.1f);Jar(p,pos,jar,clay,.9f);}
   if(boss){
      var seal=Group("Fractured bronze gate",p,new(0,0,11.0f)).transform;
      for(int s=-1;s<=1;s+=2){B("Gate limestone pier",seal,new(s*2.7f,2.6f,0),new(1.15f,5.2f,1.35f),stone);B("Broken bronze leaf",seal,new(s*1.56f,1.88f,-.1f),new(2.35f,3.76f,.24f),bronze,false,Quaternion.Euler(0,s*16,s*8));}
      B("Gate lintel",seal,new(0,5.3f,0),new(6.7f,.62f,1.45f),stone);
      var crack=M("M_Tartarus_glow",new(.42f,.12f,.55f));B("Corruption fissure",seal,new(0,.08f,-4),new(.31f,.10f,6f),crack,false,Quaternion.Euler(0,14,0));
   }
  }
  static void SetupHaven(GameObject heroPrefab,GameObject soldier,GameObject shade,GameObject boss){
   var active=SceneManager.GetActiveScene();var g=GameObject.Find("Game flow");if(!g)g=Group("Game flow");if(!g.GetComponent<GameFlow>())g.AddComponent<GameFlow>();
   var z=GameObject.Find("Haven bindings");if(!z)z=Group("Haven bindings");var bindings=z.GetComponent<ZoneBindings>();if(!bindings)bindings=z.AddComponent<ZoneBindings>();
   bindings.hero=GameObject.Find("Player spawn").GetComponent<HeroMotor>();var dock=GameObject.Find("Bay timber landing");if(dock&&dock.transform.childCount>0)bindings.departure=dock.transform.GetChild(0);
   EditorSceneManager.MarkSceneDirty(active);EditorSceneManager.SaveScene(active);
  }
  [System.Obsolete("Use BuildLandscape for the current route layout.")]
  public static string Build(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var active=SceneManager.GetActiveScene();if(active.name!="Haven")return "Open Haven";
   stone=M("M_Coast_limestone",new(.64f,.60f,.48f));plaster=M("M_Coast_plaster",new(.83f,.77f,.60f));clay=M("M_Coast_terracotta",new(.61f,.27f,.15f));wood=M("M_Coast_wood",new(.28f,.20f,.13f));earth=M("M_Coast_earth",new(.57f,.44f,.28f));bronze=M("M_Coast_bronze",new(.62f,.44f,.19f));shadow=M("M_Coast_shadow",new(.10f,.13f,.15f));corruption=M("M_Corrupt_violet",Palette.Corruption);green=M("M_Coast_olive",new(.28f,.36f,.18f));cloth=M("M_Coast_bloodcloth",new(.37f,.14f,.13f));skin=M("M_Corrupt_skin",new(.45f,.39f,.35f));
   var heroPrefab=HeroPrefab(GameObject.Find("Returned hero").transform);
   var soldier=SoldierPrefab(heroPrefab,false);var shade=SoldierPrefab(heroPrefab,true);var boss=CyclopsPrefab();SetupHaven(heroPrefab,soldier,shade,boss);
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new(.63f,.73f,.81f);RenderSettings.ambientEquatorColor=new(.50f,.45f,.38f);RenderSettings.ambientGroundColor=new(.19f,.20f,.25f);
   var sun=Group("Late afternoon in the ruined coast").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.35f;sun.color=Palette.WarmSun;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(44,-35,0);RenderSettings.sun=sun;
   var camGo=Group("Main Camera");camGo.tag="MainCamera";var cam=camGo.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=8.6f;cam.backgroundColor=Palette.Sea;cam.clearFlags=CameraClearFlags.SolidColor;camGo.AddComponent<AudioListener>();cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
   var volume=Group("Coast cinematic color").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art+"Materials/HavenLook.asset");
   var env=Group("Coastal settlement and sacred gates").transform;var jar=Lathe("Coast_Amphora",new[]{0f,.06f,.18f,.37f,.54f,.63f,.70f,.75f},new[]{.08f,.12f,.25f,.31f,.26f,.13f,.13f,.19f});
   B("Terrain collision",env,new(0,-.35f,3),new(63,.70f,65),earth,true);
   var coastSea=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Aegean_water.mat");
   B("Aegean sea",env,new(0,-.85f,-33),new(220,.15f,220),coastSea);
   var hill=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/Haven_Fractured_Rock.asset");
   for(int i=0;i<29;i++){float a=i*2*Mathf.PI/29;var pos=new Vector3(Mathf.Cos(a)*34,-.6f,Mathf.Sin(a)*34+3);if(Mathf.Sin(a)<-.35f)continue;
     var rock=Group("Rock escarpment",env,pos);rock.transform.localScale=new(5.8f+(i%3)*1.5f,4.5f+(i%5),5.2f);rock.transform.localRotation=Quaternion.Euler(0,i*37,0);rock.AddComponent<MeshFilter>().sharedMesh=hill;rock.AddComponent<MeshRenderer>().sharedMaterial=i%2==0?stone:earth;
   }
   var encounter=Group("Encounter entry",env,new(-14,0,-14)).transform;var challenge=Group("Challenge entry",env,new(14,0,-14)).transform;var sanctuary=Group("Sanctuary entry",env,new(-14,0,14)).transform;var bossEntry=Group("Boss center",env,new(14,0,14)).transform;
   CombatArea(env,encounter.position,false,jar);CombatArea(env,challenge.position,false,jar);CombatArea(env,bossEntry.position,true,jar);
   var safe=Group("Wayside sanctuary",env,sanctuary.position).transform;Pave(safe,Vector3.zero,18);Wall(safe,new(-11,0,0),21,90);Wall(safe,new(11,0,0),21,90);Wall(safe,new(0,0,11),22,0);Wall(safe,new(0,0,-11),22,0);
   B("Priest altar base",safe,new(0,.22f,5),new(3.0f,.44f,2.0f),stone);B("Priest altar",safe,new(0,.85f,5),new(2.3f,.8f,1.5f),plaster);B("Offering slab",safe,new(0,1.36f,5),new(2.8f,.2f,1.8f),bronze);
   Torch(safe,new(-2.6f,0,5));Torch(safe,new(2.6f,0,5));
   B("Merchant awning",safe,new(-6,2.86f,4),new(4.5f,.20f,3.2f),cloth,false,Quaternion.Euler(8,0,0));for(int s=-1;s<=1;s+=2)B("Awning pole",safe,new(-6+s*2.13f,1.48f,2.6f),new(.15f,2.9f,.15f),wood,true);
   B("Merchant table",safe,new(-6,.83f,4),new(3.7f,.18f,1.1f),wood,true);Jar(safe,new(-6.9f,.93f,4),jar,clay);Jar(safe,new(-5.5f,.93f,4),jar,bronze,.85f);
   for(int i=0;i<4;i++){House(env,new(-30,0,-23+i*15),90,i%3==0,jar);House(env,new(30,0,-23+i*15),-90,i%3!=0,jar);}
   for(int i=0;i<4;i++){House(env,new(-22+i*14,0,30),180,i%2==0,jar);House(env,new(-22+i*14,0,-30),0,true,jar);}
   var hero=(GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);hero.transform.position=encounter.position;var motor=hero.GetComponent<HeroMotor>();
   var follow=camGo.AddComponent<IsometricFollow>();follow.target=hero.transform;follow.size=8.6f;camGo.transform.position=hero.transform.position+follow.offset;camGo.transform.rotation=Quaternion.LookRotation(-follow.offset);
   var bind=Group("Coast bindings").AddComponent<ZoneBindings>();bind.hero=motor;bind.encounter=encounter;bind.challenge=challenge;bind.sanctuary=sanctuary;bind.boss=bossEntry;bind.soldierPrefab=soldier;bind.shadePrefab=shade;bind.cyclopsPrefab=boss;
   string path="Assets/Sigilla/Scenes/Coast.unity";EditorSceneManager.SaveScene(scene,path);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Sigilla/Scenes/Haven.unity",true),new EditorBuildSettingsScene(path,true)};
   AssetDatabase.SaveAssets();EditorApplication.ExecuteMenuItem("Window/General/Game");return path;
  }
 }
}

