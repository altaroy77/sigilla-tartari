using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static class CharacterRigPass
 {
  const string Dir="Assets/Sigilla/Art/Models/Characters/";
  const string Art="Assets/Sigilla/Art/";
  static Material Mat(string n,Color c,float metal,float rough,Texture2D tex=null){
   string path=Art+"Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",1-rough);if(tex)m.SetTexture("_BaseMap",tex);EditorUtility.SetDirty(m);return m;
  }
  static AnimatorController BuildController(){
   string path=Dir+"UAL1_Standard.fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(path);mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;mi.importAnimation=true;
   var clips=mi.defaultClipAnimations;foreach(var c in clips){c.loopTime=c.name.Contains("_Loop")||c.name.Contains("Sword_Idle");c.lockRootPositionXZ=true;c.lockRootHeightY=true;c.lockRootRotation=true;}
   mi.clipAnimations=clips;mi.SaveAndReimport();
   var animations=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
   AnimationClip Find(string name)=>animations.FirstOrDefault(c=>c.name.EndsWith(name));
   var idle=Find("Sword_Idle")??Find("Idle_Loop");var jog=Find("Jog_Fwd_Loop");var attack=Find("Sword_Attack");var roll=Find("Roll");var death=Find("Death01");
   if(!idle||!jog||!attack||!roll||!death)throw new System.Exception("Required animation clip missing");
   string cp=Dir+"GreekCombat.controller";var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);if(ctrl)AssetDatabase.DeleteAsset(cp);ctrl=AnimatorController.CreateAnimatorControllerAtPath(cp);
   ctrl.AddParameter("Moving",AnimatorControllerParameterType.Bool);ctrl.AddParameter("Attack",AnimatorControllerParameterType.Trigger);ctrl.AddParameter("Dash",AnimatorControllerParameterType.Trigger);ctrl.AddParameter("Dead",AnimatorControllerParameterType.Bool);
   var sm=ctrl.layers[0].stateMachine;var i=sm.AddState("Ready");i.motion=idle;sm.defaultState=i;var j=sm.AddState("Jog");j.motion=jog;j.speed=1.16f;var a=sm.AddState("Sword strike");a.motion=attack;a.speed=Mathf.Clamp(attack.length/.46f,1,3.8f);var d=sm.AddState("Dodge roll");d.motion=roll;d.speed=Mathf.Clamp(roll.length/.33f,1,4.0f);var e=sm.AddState("Death");e.motion=death;e.speed=1.1f;
   void Transition(AnimatorState from,AnimatorState to,string p,AnimatorConditionMode mode){var t=from.AddTransition(to);t.hasExitTime=false;t.duration=.095f;t.AddCondition(mode,0,p);}
   Transition(i,j,"Moving",AnimatorConditionMode.If);Transition(j,i,"Moving",AnimatorConditionMode.IfNot);
   void Any(AnimatorState to,string p){var t=sm.AddAnyStateTransition(to);t.hasExitTime=false;t.duration=.045f;t.canTransitionToSelf=false;t.AddCondition(AnimatorConditionMode.If,0,p);}
   Any(a,"Attack");Any(d,"Dash");Any(e,"Dead");
   foreach(var state in new[]{a,d}){var t=state.AddTransition(j);t.hasExitTime=true;t.exitTime=.93f;t.duration=.07f;t.AddCondition(AnimatorConditionMode.If,0,"Moving");var t2=state.AddTransition(i);t2.hasExitTime=true;t2.exitTime=.93f;t2.duration=.07f;t2.AddCondition(AnimatorConditionMode.IfNot,0,"Moving");}
   EditorUtility.SetDirty(ctrl);return ctrl;
  }
  static Material[] Materials(){
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Hero_skin.png");var eyes=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Hero_eyes.png");
   var m=new[]{
    Mat("Hero_Skin",Color.white,0,.72f,tex),Mat("Hero_Eyes",Color.white,0,.42f,eyes),Mat("Hero_Hair",new(.15f,.08f,.041f),0,.68f),
    Mat("Hero_Linen",new(.81f,.76f,.60f),0,.86f),Mat("Hero_SeaCloth",new(.10f,.33f,.34f),0,.86f),Mat("Hero_WovenTrim",new(.62f,.70f,.57f),0,.85f),
    Mat("Hero_Bronze",new(.67f,.44f,.17f),.54f,.42f),Mat("Hero_BurnishedBronze",new(.84f,.62f,.28f),.55f,.34f),Mat("Hero_Leather",new(.27f,.14f,.07f),0,.69f),Mat("Hero_Steel",new(.71f,.77f,.80f),.65f,.34f)
   };
   var normalPath=Dir+"Hero_skin_normal.png";var ti=AssetImporter.GetAtPath(normalPath) as TextureImporter;if(ti&&ti.textureType!=TextureImporterType.NormalMap){ti.textureType=TextureImporterType.NormalMap;ti.sRGBTexture=false;ti.SaveAndReimport();}
   m[0].SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));m[0].SetFloat("_BumpScale",.45f);m[0].EnableKeyword("_NORMALMAP");return m;
  }
  static GameObject Box(string n,Transform p,Vector3 position,Vector3 size,Material mat){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;Object.DestroyImmediate(o.GetComponent<Collider>());o.transform.SetParent(p,false);o.transform.localPosition=position;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;return o;}
  static GameObject Sphere(string n,Transform p,Vector3 position,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Sphere){var o=GameObject.CreatePrimitive(type);o.name=n;Object.DestroyImmediate(o.GetComponent<Collider>());o.transform.SetParent(p,false);o.transform.localPosition=position;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;return o;}
  static GameObject Trident(Transform hand,Material bronze,Material leather){
   var p=new GameObject("Poseidon trident");p.transform.position=hand.position+Vector3.right*.08f;p.transform.rotation=Quaternion.identity;p.transform.SetParent(hand,true);
   var t=p.transform;Sphere("Olivewood haft",t,new(0,-.17f,0),new(.044f,.98f,.044f),leather,PrimitiveType.Cylinder);
   Box("Bronze shaft socket",t,new(0,.73f,0),new(.09f,.18f,.09f),bronze);Box("Forged trident crossbar",t,new(0,.89f,0),new(.43f,.075f,.058f),bronze);
   foreach(int x in new[]{-1,0,1}){Box("Trident prong",t,new(x*.185f,1.09f+(x==0?.08f:0),0),new(.064f,.45f,.053f),bronze);var tip=Sphere("Sharpened bronze point",t,new(x*.185f,1.33f+(x==0?.08f:0),0),new(.084f,.13f,.069f),bronze); }
   p.SetActive(false);return p;
  }
  static CharacterMotion NewArt(Transform parent,string name,GameObject model,AnimatorController controller,Material[] mats,int variant){
   var prior=parent.Find(name);if(prior)Object.DestroyImmediate(prior.gameObject);
   var wrap=new GameObject(name);wrap.transform.SetParent(parent,false);
   var instance=(GameObject)PrefabUtility.InstantiatePrefab(model,parent.gameObject.scene);instance.name="Animated Greek model";instance.transform.SetParent(wrap.transform,false);instance.transform.localRotation=Quaternion.Euler(0,180,0);
   var anim=instance.GetComponentInChildren<Animator>();if(!anim||!anim.avatar||!anim.avatar.isHuman||!anim.avatar.isValid)throw new System.Exception("Hero humanoid avatar invalid");anim.runtimeAnimatorController=controller;anim.applyRootMotion=false;
   var matMap=mats.ToDictionary(m=>m.name);
   Material darkCloth=Mat("Enemy_WineCloth",new(.42f,.11f,.09f),0,.85f),shadeCloth=Mat("Enemy_ShadeCloth",new(.21f,.14f,.32f),0,.84f),shadeSkin=Mat("Enemy_ShadeSkin",new(.36f,.25f,.40f),0,.66f),darkBronze=Mat("Enemy_DarkBronze",new(.38f,.30f,.19f),.50f,.46f);
   foreach(var rr in instance.GetComponentsInChildren<Renderer>()){
     var mm=rr.sharedMaterials;
     for(int i=0;i<mm.Length;i++){if(!mm[i])continue;if(matMap.TryGetValue(mm[i].name,out var m)){if(variant>0&&m.name=="Hero_SeaCloth")m=variant==1?darkCloth:shadeCloth;if(variant==2&&m.name=="Hero_Skin")m=shadeSkin;if(variant>0&&m.name=="Hero_Bronze")m=darkBronze;mm[i]=m;}}
     rr.sharedMaterials=mm;
   }
   var motion=wrap.AddComponent<CharacterMotion>();motion.animator=anim;motion.xiphos=instance.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Hero_Weapon_Xiphos")?.gameObject;
   var hand=anim.GetBoneTransform(HumanBodyBones.RightHand);if(variant==0&&hand)motion.trident=Trident(hand,matMap["Hero_Bronze"],matMap["Hero_Leather"]);
   if(variant==1){
     var head=anim.GetBoneTransform(HumanBodyBones.Head);
     if(head){
       var shell=new GameObject("Corinthian bronze helmet");shell.transform.position=head.position+Vector3.up*.115f;shell.transform.rotation=instance.transform.rotation;shell.transform.SetParent(head,true);
       Sphere("Helmet bronze crown",shell.transform,new(0,.05f,0),new(.22f,.24f,.24f),darkBronze);
       Box("Helmet nose guard",shell.transform,new(0,-.035f,-.113f),new(.047f,.15f,.044f),darkBronze);
       foreach(int s in new[]{-1,1})Box("Helmet cheek guard",shell.transform,new(s*.081f,-.06f,-.075f),new(.073f,.15f,.09f),darkBronze);
       Box("Horsehair crest",shell.transform,new(0,.183f,0),new(.045f,.11f,.21f),darkCloth);
     }
     var left=anim.GetBoneTransform(HumanBodyBones.LeftHand);
     if(left){var sh=new GameObject("Hoplite aspis");sh.transform.position=left.position;sh.transform.rotation=instance.transform.rotation;sh.transform.SetParent(left,true);var y=Sphere("Bronze round shield",sh.transform,Vector3.zero,new(.72f,.06f,.72f),darkBronze,PrimitiveType.Cylinder);y.transform.localRotation=Quaternion.Euler(0,0,90);var hub=Sphere("Shield central boss",sh.transform,new(-.065f,0,0),new(.15f,.19f,.19f),matMap["Hero_BurnishedBronze"]);}
   }
   if(variant==2&&hand){
      if(motion.xiphos)motion.xiphos.SetActive(false);var staff=new GameObject("Shade staff");staff.transform.position=hand.position;staff.transform.SetParent(hand,true);Sphere("Dark wooden staff",staff.transform,new(0,-.25f,0),new(.045f,.82f,.045f),matMap["Hero_Leather"],PrimitiveType.Cylinder);Sphere("Tartarus crystal",staff.transform,new(0,.59f,0),new(.19f,.24f,.19f),shadeCloth);
   }
   return motion;
  }
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var active=SceneManager.GetActiveScene().path;
   AssetDatabase.Refresh();
   string path=Dir+"Returned_Greek_Hero.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.importAnimation=false;importer.SaveAndReimport();
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var mats=Materials();var controller=BuildController();
   foreach(var spec in new[]{("ReturnedHero","Returned hero",0),("CorruptHoplite","Art",1),("TartarShade","Art",2)}){
    var p=Art+"Prefabs/"+spec.Item1+".prefab";var root=PrefabUtility.LoadPrefabContents(p);NewArt(root.transform,spec.Item2,model,controller,mats,spec.Item3);PrefabUtility.SaveAsPrefabAsset(root,p);PrefabUtility.UnloadPrefabContents(root);
   }
   EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");var spawn=GameObject.Find("Player spawn");NewArt(spawn.transform,"Returned hero",model,controller,mats,0);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(active);return "Hero and two enemies now have seven-renderer humanoid models, armor, weapon props and animation controller.";
  }
 }
}

