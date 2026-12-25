using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static class ActorScenePass
 {
  const string Dir="Assets/Sigilla/Art/Models/Characters/";
  const string Art="Assets/Sigilla/Art/";
  static GameObject Import(string name){
   var p=Dir+name+".fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(p);mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;mi.importAnimation=false;mi.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<GameObject>(p);
  }
  static Material RealMaterial(string source){
   var n=source.Split('.')[0];var existing=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+n+".mat");if(existing)return existing;
   var p=Art+"Materials/"+n+".mat";var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);
   Color c=n switch{
    "Priest_Linen"=>new(.82f,.79f,.65f),"Priest_Indigo"=>new(.26f,.37f,.55f),"Merchant_ClayCloth"=>new(.50f,.26f,.17f),"Merchant_Apron"=>new(.63f,.50f,.36f),"Priest_Hair"=>new(.51f,.47f,.42f),"Merchant_Hair"=>new(.20f,.105f,.057f),
    "Cyclops_Skin"=>new(.58f,.39f,.26f),"Cyclops_Eye"=>new(.94f,.84f,.62f),"Cyclops_Iris"=>new(.74f,.35f,.08f),"Cyclops_Pupil"=>new(.07f,.04f,.035f),"Cyclops_Rawhide"=>new(.25f,.18f,.11f),"Cyclops_Cloth"=>new(.52f,.38f,.25f),"Cyclops_Club_Stone"=>new(.41f,.39f,.34f),_=>new(.51f,.42f,.31f)};
   m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.13f);EditorUtility.SetDirty(m);return m;
  }
  static GameObject Actor(string name,GameObject prefab,Vector3 position,Quaternion rotation,RuntimeAnimatorController controller,bool giant=false){
   var wrapper=new GameObject(name);wrapper.transform.position=position;wrapper.transform.rotation=rotation;
   var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,wrapper.scene);model.transform.SetParent(wrapper.transform,false);model.transform.localRotation=Quaternion.Euler(0,180,0);if(giant)model.transform.localScale=Vector3.one*2.08f;
   var anim=model.GetComponentInChildren<Animator>();if(!anim||!anim.avatar||!anim.avatar.isValid||!anim.avatar.isHuman)throw new System.Exception("Actor avatar invalid: "+name);
   anim.runtimeAnimatorController=controller;anim.applyRootMotion=false;if(giant)anim.speed=.70f;
   foreach(var rr in model.GetComponentsInChildren<Renderer>()){var mm=rr.sharedMaterials;for(int i=0;i<mm.Length;i++)if(mm[i])mm[i]=RealMaterial(mm[i].name);rr.sharedMaterials=mm;}
   var motion=wrapper.AddComponent<CharacterMotion>();motion.animator=anim;
   return wrapper;
  }
  static RuntimeAnimatorController NpcController(){
   string p=Dir+"GreekNpc.controller";var c=AssetDatabase.LoadAssetAtPath<AnimatorController>(p);if(c)return c;
   c=AnimatorController.CreateAnimatorControllerAtPath(p);var clip=AssetDatabase.LoadAllAssetsAtPath(Dir+"UAL1_Standard.fbx").OfType<AnimationClip>().First(x=>x.name.EndsWith("Idle_Loop")&&!x.name.Contains("Crouch")&&!x.name.Contains("Sitting")&&!x.name.Contains("Sword"));
   var root=c.layers[0].stateMachine;var s=root.AddState("Idle");s.motion=clip;root.defaultState=s;return c;
  }
  static void DeleteNamed(string name){var all=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);foreach(var o in all)if(o&&o.name==name)Object.DestroyImmediate(o.gameObject);}
  public static string Apply(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   var active=SceneManager.GetActiveScene().path;AssetDatabase.Refresh();
   var priest=Import("Greek_Priest");var merchant=Import("Greek_Merchant");var giant=Import("Greek_Cyclops");
   var controller=NpcController();var combat=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Dir+"GreekCombat.controller");
   string boss=Art+"Prefabs/Cyclops.prefab";var root=PrefabUtility.LoadPrefabContents(boss);var old=root.transform.Find("Art");if(old)Object.DestroyImmediate(old.gameObject);
   var actor=Actor("Art",giant,Vector3.zero,Quaternion.identity,combat,true);SceneManager.MoveGameObjectToScene(actor,root.scene);actor.transform.SetParent(root.transform,false);PrefabUtility.SaveAsPrefabAsset(root,boss);PrefabUtility.UnloadPrefabContents(root);
   EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Sanctuary.unity");DeleteNamed("Grove priest");DeleteNamed("Grove merchant");DeleteNamed("Cypress path to boss gate");
   var p=Actor("Grove priest",priest,new(1.7f,0,3.8f),Quaternion.Euler(0,180,0),controller);var m=Actor("Grove merchant",merchant,new(-5.4f,0,0.2f),Quaternion.Euler(0,180,0),controller);
   var gate=new GameObject("Cypress path to boss gate");gate.transform.position=new(0,0,8.5f);
   var bind=Object.FindFirstObjectByType<ZoneBindings>();bind.priest=p.transform;bind.merchant=m.transform;bind.bossGate=gate.transform;EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
   EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");DeleteNamed("Rescued priest");var priestHub=Actor("Rescued priest",priest,new(1.95f,8.06f,8.2f),Quaternion.Euler(0,180,0),controller);priestHub.SetActive(false);bind=Object.FindFirstObjectByType<ZoneBindings>();bind.rescuedPriest=priestHub;bind.priest=priestHub.transform;EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(active);return "Distinct animated priest, merchant and one-eyed Cyclops models connected.";
  }
 }
}
