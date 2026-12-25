using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Sigilla.EditorTools
{
    public static class FirstSceneBuilder
    {
        const string Root = "Assets/Sigilla/Art/Materials/";
        static Material Stone,Plaster,Earth,Sea,Olive,Wood,Clay,Gold,Dark;
        static Material Make(string name, Color c)
        {
            var path=Root+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { var shader=Shader.Find("Universal Render Pipeline/Lit"); if(!shader) throw new System.InvalidOperationException("URP Lit shader missing"); m=new Material(shader); AssetDatabase.CreateAsset(m,path); }
            m.SetColor("_BaseColor",c); m.SetFloat("_Smoothness",.13f);m.SetFloat("_Metallic",0f);EditorUtility.SetDirty(m);return m;
        }
        static GameObject Shape(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material,Transform parent,bool collision=false,Quaternion? rotation=null)
        {
            var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=scale;o.transform.localRotation=rotation??Quaternion.identity;o.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision){var collider=o.GetComponent<Collider>(); if(collider) Object.DestroyImmediate(collider);}
            return o;
        }
        static void Box(string n,Vector3 p,Vector3 s,Material m,Transform t,bool coll=false) => Shape(n,PrimitiveType.Cube,p,s,m,t,coll);
        static GameObject Group(string name,Vector3 position,Transform parent=null){var o=new GameObject(name); if(parent)o.transform.SetParent(parent,false);o.transform.localPosition=position;return o;}
        static void Pillar(Vector3 pos,Transform parent)
        {
            var p=Group("Doric column (layout reference)",pos,parent).transform;
            Shape("shaft",PrimitiveType.Cylinder,new Vector3(0,1.30f,0),new Vector3(.66f,1.3f,.66f),Stone,p,true);
            Shape("capital",PrimitiveType.Cylinder,new Vector3(0,2.50f,0),new Vector3(.85f,.12f,.85f),Plaster,p);
            Box("abacus",new Vector3(0,2.7f,0),new Vector3(.98f,.15f,.98f),Plaster,p);
        }
        static void Tree(Vector3 pos,Transform parent)
        {
            var t=Group("Olive tree",pos,parent).transform;
            Shape("trunk",PrimitiveType.Cylinder,new Vector3(0,.8f,0),new Vector3(.22f,.8f,.22f),Wood,t);
            Shape("crown a",PrimitiveType.Sphere,new Vector3(-.25f,1.65f,.1f),new Vector3(1.7f,.80f,1.25f),Olive,t);
            Shape("crown b",PrimitiveType.Sphere,new Vector3(.45f,1.85f,-.2f),new Vector3(1.35f,.80f,1.20f),Olive,t);
            Shape("crown c",PrimitiveType.Sphere,new Vector3(.05f,2.08f,.1f),new Vector3(1.35f,.8f,1.25f),Olive,t);
        }
        [MenuItem("Sigilla Tartari/Create island scene")]
        public static string Build()
        {
            var path="Assets/Sigilla/Scenes/Haven.unity";
            if(System.IO.File.Exists(path)) return "Haven already exists. Open the saved scene; no overwrite.";
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Stone=Make("M_Limestone",Palette.Limestone); Plaster=Make("M_Plaster",Palette.Plaster); Earth=Make("M_Earth",Palette.Earth);Sea=Make("M_Sea",Palette.Sea);Olive=Make("M_Olive",Palette.Olive);Wood=Make("M_Wood",Palette.Wood);Clay=Make("M_Terracotta",Palette.Terracotta);Gold=Make("M_Gold",Palette.Gold);Dark=Make("M_Shadow",Palette.Shadow);
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Palette.Sky;RenderSettings.ambientEquatorColor=Palette.Limestone*0.62f;RenderSettings.ambientGroundColor=Palette.Shadow; RenderSettings.ambientIntensity=1f;
            var sun=new GameObject("Aegean afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;sun.color=Palette.WarmSun;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(44,-35,0);RenderSettings.sun=sun;
            var cameraObject=new GameObject("Main Camera");cameraObject.tag="MainCamera";var camera=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();camera.orthographic=true;camera.orthographicSize=11.4f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Palette.Sea;camera.transform.position=new Vector3(13.5f,18,-16);camera.transform.LookAt(new Vector3(0,.1f,0));camera.allowHDR=true;camera.allowMSAA=true;camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var volume=new GameObject("Warm sunlight look").AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;var look=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(look,Root+"HavenLook.asset");
            var tone=look.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);var bloom=look.Add<Bloom>(true);bloom.intensity.Override(.30f);bloom.threshold.Override(1.1f);var vignette=look.Add<Vignette>(true);vignette.intensity.Override(.19f);var colors=look.Add<ColorAdjustments>(true);colors.saturation.Override(7f);colors.contrast.Override(5f);volume.sharedProfile=look;EditorUtility.SetDirty(look);
            var island=Group("Haven - island layout",Vector3.zero).transform;
            Box("Aegean sea",new Vector3(0,-1.15f,0),new Vector3(65,.3f,65),Sea,island);
            Shape("Island limestone foundation",PrimitiveType.Cylinder,new Vector3(0,-.55f,0),new Vector3(21,.50f,18),Stone,island);
            Shape("Island walking surface",PrimitiveType.Cylinder,new Vector3(0,-.10f,0),new Vector3(19.2f,.10f,16.3f),Earth,island);
            Box("Playable surface",new Vector3(0,-.06f,0),new Vector3(13,.12f,12),Earth,island,true);
            var temple=Group("Temple of the returned",new Vector3(0,0,2.0f),island).transform;
            Box("Stylobate step 1",new Vector3(0,.09f,0),new Vector3(9,.18f,6.6f),Stone,temple,true);
            Box("Stylobate step 2",new Vector3(0,.24f,0),new Vector3(8.5f,.14f,6.1f),Plaster,temple,true);
            Box("Temple floor",new Vector3(0,.36f,0),new Vector3(8,.10f,5.7f),Stone,temple,true);
            for(int i=0;i<5;i++){Pillar(new Vector3(-3.55f,.42f,-2.4f+i*1.18f),temple);Pillar(new Vector3(3.55f,.42f,-2.4f+i*1.18f),temple);}
            for(int i=0;i<3;i++) Pillar(new Vector3(-1.75f+i*1.75f,.42f,2.4f),temple);
            Box("Rear architrave",new Vector3(0,3.38f,2.4f),new Vector3(8,.42f,.8f),Plaster,temple);
            Box("North freize",new Vector3(-3.55f,3.38f,0),new Vector3(.74f,.42f,5.8f),Plaster,temple);
            Box("East freize",new Vector3(3.55f,3.38f,0),new Vector3(.74f,.42f,5.8f),Plaster,temple);
            for(int i=0;i<7;i++)Box("Triglpyh",new Vector3(-3.0f+i,3.43f,1.96f),new Vector3(.19f,.32f,.11f),Dark,temple);
            Box("Altar base",new Vector3(0,.51f,1.15f),new Vector3(1.65f,.18f,1.2f),Stone,temple,true);Box("Altar body",new Vector3(0,.90f,1.15f),new Vector3(1.25f,.62f,.85f),Plaster,temple,true);Box("Altar cap",new Vector3(0,1.28f,1.15f),new Vector3(1.65f,.17f,1.2f),Stone,temple);
            Shape("Brazier bowl",PrimitiveType.Cylinder,new Vector3(0,1.52f,1.15f),new Vector3(.62f,.12f,.62f),Gold,temple);
            for(int i=0;i<9;i++)Box("Path slab",new Vector3(0,.015f,-6.2f+i*.65f),new Vector3(2.4f,.03f,.59f),Stone,island);
            Tree(new Vector3(-6,0,-1.6f),island);Tree(new Vector3(6,0,-1.3f),island);Tree(new Vector3(-5.4f,0,3.1f),island);
            var random=new System.Random(2144);for(int i=0;i<24;i++){float angle=i*360f/24;float a=angle*Mathf.Deg2Rad;float radius=7.8f+(float)random.NextDouble();var rock=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius*.83f);if(rock.z < -5.8f && Mathf.Abs(rock.x)<2.1f) continue;float k=.45f+(float)random.NextDouble()*.65f;Shape("Coastal stone",PrimitiveType.Cube,rock+Vector3.up*k*.23f,new Vector3(k,k*.65f,k*.8f),Stone,island,false,Quaternion.Euler(10+(float)random.NextDouble()*18,angle,12));}
            var spawn=Group("Player spawn",new Vector3(0,0,-4),island);Shape("Player silhouette (temporary)",PrimitiveType.Capsule,new Vector3(0,.9f,0),new Vector3(.62f,.9f,.62f),Dark,spawn.transform);
            var marker=Shape("Journey departure marker",PrimitiveType.Cylinder,new Vector3(0,.04f,-6.1f),new Vector3(1.8f,.035f,1.8f),Gold,island);
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp){urp.renderScale=.90f;urp.shadowDistance=32f;EditorUtility.SetDirty(urp);}
            PlayerSettings.productName="Sigilla Tartari";PlayerSettings.companyName="Sigilla";PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            EditorSceneManager.SaveScene(s,path);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};AssetDatabase.SaveAssets();EditorApplication.ExecuteMenuItem("Window/General/Game");
            return path;
        }
    }
}