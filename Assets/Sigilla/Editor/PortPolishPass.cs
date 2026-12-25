using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
 public static partial class CoastSceneBuilder
 {
  static Material Fetch(string n)=>AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+n+".mat");
  static void RouteSignAt(Transform p,Vector3 position,string text){
   var g=Group("Route wayfinding",p,position);var s=g.AddComponent<RouteSign>();s.caption=text;
  }
  static void Warehouse(Transform root,Vector3 pos,float angle,bool damaged,Region region){
   var rotY=Quaternion.Euler(0,angle,0);float low=float.MaxValue,high=float.MinValue;for(int x=-4;x<=4;x+=2)for(int z=-3;z<=3;z++){var q=pos+rotY*new Vector3(x,0,z);float y=H(region,q.x,q.z);low=Mathf.Min(low,y);high=Mathf.Max(high,y);}pos.y=high+.04f;var h=Group("Harbor storage hall",root,pos).transform;h.localRotation=rotY;float baseDepth=high-low+.25f;B("Terraced limestone retaining foundation",h,new(0,-baseDepth*.5f,0),new(8.7f,baseDepth,6.1f),stone,true);
   B("Limestone storehouse footing",h,new(0,.15f,0),new(8.7f,.30f,6.1f),stone,true);
   B("Stone lower storehouse rear",h,new(0,1.52f,2.88f),new(8.4f,2.95f,.48f),stone,true);
   foreach(int s in new[]{-1,1}){
    B("Storehouse side wall",h,new(s*4.02f,1.56f,0),new(.45f,3.0f,5.75f),plaster,true);
    B("Storehouse front wall",h,new(s*2.83f,1.55f,-2.85f),new(2.77f,2.94f,.42f),plaster,true);
    B("Storehouse upper side",h,new(s*4.02f,3.93f,.10f),new(.45f,1.85f,5.5f),plaster,true);
   }
   B("Storehouse upper front beam",h,new(0,3.00f,-2.83f),new(8.4f,.42f,.60f),stone,true);
   B("Storehouse upper rear",h,new(0,3.93f,2.78f),new(8.4f,1.85f,.42f),plaster,true);
   for(int i=0;i<5;i++){float x=-3.3f+i*1.65f;B("Warehouse upper pier",h,new(x,3.93f,-2.77f),new(.53f,1.85f,.42f),plaster,true);}
   B("Upper gallery lintel",h,new(0,4.76f,-2.77f),new(8.4f,.30f,.56f),wood);
   B("Upper gallery base",h,new(0,3.28f,-2.77f),new(8.4f,.30f,.49f),stone);
   for(int i=0;i<4;i++){float x=-2.50f+i*1.65f;B("Recessed storage window",h,new(x,3.99f,-2.60f),new(.85f,.78f,.15f),shadow);B("Stone window sill",h,new(x,3.55f,-2.98f),new(1.05f,.15f,.47f),stone);}
   foreach(int side in new[]{-1,1}){
    if(damaged&&side==1)continue;
    var rot=Quaternion.Euler(0,0,-side*19);B("Warehouse terracotta roof",h,new(side*2.14f,5.33f,0),new(4.62f,.19f,6.28f),clay,false,rot);
    for(int i=0;i<17;i++)B("Warehouse roof tile",h,new(side*2.14f,5.43f,-3.04f+i*.38f),new(4.62f,.08f,.095f),clay,false,rot);
   }
   if(damaged){B("Broken rafters",h,new(1.6f,4.92f,0),new(.22f,.23f,6f),wood,false,Quaternion.Euler(7,8,7));B("Burnt doorway debris",h,new(0,.22f,-2.9f),new(2.0f,.30f,.32f),wood,false,Quaternion.Euler(0,-29,0));}
   else for(int i=0;i<7;i++)B("Storage double door planks",h,new(-1.25f+i*.41f,1.52f,-2.78f),new(.395f,2.65f,.14f),wood,true);
  }
  static Texture2D MosaicTexture(){
   const int N=384;string p=Art+"Materials/T_Original_Greek_Mosaic.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(p);if(tex)return tex;tex=new Texture2D(N,N,TextureFormat.RGBA32,true);
   var pixels=new Color[N*N];var rng=new System.Random(322);Color cream=new(.74f,.68f,.54f),ink=new(.27f,.30f,.29f),red=new(.49f,.31f,.20f),gold=new(.70f,.51f,.29f);
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){float u=(x+.5f)/N*2-1,v=(y+.5f)/N*2-1;float m=Mathf.Max(Mathf.Abs(u),Mathf.Abs(v));Color c=cream;
    if(m>.91f)c=ink;else if(m>.86f)c=gold;else if(m>.76f){int xx=(x/5)%20,yy=(y/5)%20;if(xx%10<2||yy%10<2)c=ink;else c=red;}
    else if(m>.70)c=ink;else{float r=Mathf.Sqrt(u*u+v*v);float a=Mathf.Atan2(v,u);if(Mathf.Abs(r-.46f)<.024f||Mathf.Abs(r-.39f)<.015f)c=ink;else if(r<.35f&&Mathf.Abs(Mathf.Cos(6*a))*r>.09f)c=(r>.18f?red:gold);if(r<.065f)c=ink;}
    float f=.88f+(float)rng.NextDouble()*.18f;float grout=(x%4==0||y%4==0)?.84f:1;pixels[y*N+x]=c*f*grout;
   }
   tex.SetPixels(pixels);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;AssetDatabase.CreateAsset(tex,p);return tex;
  }
  static void Mosaic(Transform p,Vector3 center,float size){
   var m=TM("M_Ruined_geometric_mosaic",Color.white);m.SetTexture("_BaseMap",MosaicTexture());EditorUtility.SetDirty(m);
   var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name="Fragments of an original geometric mosaic";g.transform.SetParent(p,false);g.transform.localPosition=center;g.transform.localRotation=Quaternion.Euler(90,0,0);g.transform.localScale=new(size,size,1);g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());
  }
  static void Cargo(Transform p,Vector3 pos){
   var o=Group("Harbor cargo",p,pos).transform;
   B("Wood crate",o,new(0,.32f,0),new(.75f,.63f,.62f),wood,true);
   for(int i=0;i<3;i++)B("Crate reinforcing slat",o,new(0,.18f+i*.21f,-.33f),new(.80f,.08f,.055f),wood);
   Jar(o,new(.73f,0,.05f),amphora,clay,1.25f);Jar(o,new(.44f,0,.75f),amphora,clay,.92f);Jar(o,new(-.58f,0,.6f),amphora,clay,.75f);
  }
  static void TorchGlow(Transform p){
   foreach(var t in p.GetComponentsInChildren<Transform>())if(t.name=="Ember heart"){
    var r=t.GetComponent<Renderer>();if(r){var m=TM("M_Brazier_warm_emission",new(.78f,.23f,.025f));m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(2.1f,.56f,.09f));r.sharedMaterial=m;EditorUtility.SetDirty(m);}
   }
  }
  public static string EnhanceDestinations(){
   if(EditorApplication.isPlaying)return "Exit play mode";var active=SceneManager.GetActiveScene().path;
   stone=Fetch("M_Coast_limestone");plaster=Fetch("M_Coast_plaster");clay=Fetch("M_Coast_terracotta");wood=Fetch("M_Coast_wood");shadow=Fetch("M_Coast_shadow");bronze=Fetch("M_Coast_bronze");rockPale=Fetch("M_Ruins_pale_limestone");rockDark=Fetch("M_Ruins_dark_limestone");rockWarm=Fetch("M_Ruins_warm_limestone");amphora=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/Coast_Amphora.asset");
   foreach(string s in new[]{"Coast","CityRuins","RockyCoast","Cave","Sanctuary","BossTemple"}){
    var scene=EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/"+s+".unity");var old=GameObject.Find("Destination craft and landmarks");if(old)Object.DestroyImmediate(old);
    var root=Group("Destination craft and landmarks").transform;var zone=Object.FindFirstObjectByType<ZoneBindings>();
    if(s=="Coast"){
      Warehouse(root,new(-17.4f,0,9.7f),78,true,Region.Harbor);Warehouse(root,new(16.8f,0,10.4f),-82,false,Region.Harbor);
      RaggedWall(root,new(-10.4f,0,8.2f),7.4f,12,2.0f);RaggedWall(root,new(12.6f,0,8.5f),5.0f,-18,1.1f);
      Cargo(root,new(-4.2f,0,-11.2f));Cargo(root,new(4.0f,0,-11.5f));Cargo(root,new(-9.0f,0,-2.2f));
      RouteSignAt(root,zone.cityGate.position+Vector3.up*2.95f,"РАЗРУШЕННЫЙ ГОРОД");RouteSignAt(root,zone.coastGate.position+Vector3.up*2.95f,"СКАЛИСТЫЙ БЕРЕГ");
      for(int i=0;i<4;i++)BrokenColumn(root,new(-12.2f+i*1.3f,0,4.7f),2.2f+(i%2)*.7f);
    }else if(s=="CityRuins"){
      Mosaic(root,new(-3.55f,.068f,4.4f),5.4f);
      for(int i=0;i<3;i++){float x=-7.65f+i*2.8f;BrokenColumn(root,new(x,0,10.55f),2.25f+i*.55f);}
      Warehouse(root,new(-18.5f,0,1.8f),80,true,Region.City);Warehouse(root,new(18.5f,0,3.0f),-80,true,Region.City);
      Cargo(root,new(-8.8f,0,-10.2f));Cargo(root,new(8.9f,0,10.5f));
    }else if(s=="RockyCoast"){
      Cargo(root,new(6.7f,0,-13.7f));BrokenColumn(root,new(6.1f,0,13.2f),2.4f,true);
      RaggedWall(root,new(10.0f,0,-14.0f),6.3f,15,1.0f);
    }else if(s=="Cave"){
      var sigil=TM("M_Cave_portal_ember",new(.39f,.12f,.48f));sigil.EnableKeyword("_EMISSION");sigil.SetColor("_EmissionColor",new Color(.44f,.13f,.61f)*1.9f);EditorUtility.SetDirty(sigil);
      for(int i=0;i<5;i++){float x=-2.8f+i*1.4f;B("Dark runic split",root,new(x,.04f,10.1f+i%2*.5f),new(.21f,.08f,2.0f),sigil,false,Quaternion.Euler(0,i*17,0));}
    }else if(s=="Sanctuary"){
      if(zone.priest)RouteSignAt(root,zone.priest.position+Vector3.up*2.3f,"ЖРЕЦ");
      if(zone.merchant)RouteSignAt(root,zone.merchant.position+Vector3.up*2.3f,"ТОРГОВЕЦ");
      if(zone.bossGate){Arch(root,new(0,0,9.3f),Quaternion.identity,true);RouteSignAt(root,zone.bossGate.position+Vector3.up*2.8f,"СВЯТИЛИЩЕ ЦИКЛОПА");}
    }else if(s=="BossTemple"){
      Mosaic(root,new(0,.265f,-.35f),8.8f);
      RaggedWall(root,new(-7.3f,0,12.5f),5.7f,0,3.9f);RaggedWall(root,new(7.3f,0,12.5f),5.7f,0,4.2f);
      for(int i=0;i<4;i++)BrokenColumn(root,new(-7.8f+i*5.2f,0,-12.1f),2.6f+i*.35f,i%2==0);
    }
    TorchGlow(root);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(active);return "Harbor landmarks, larger buildings, cargo, original mosaic and route signs installed.";
  }
 }
}
