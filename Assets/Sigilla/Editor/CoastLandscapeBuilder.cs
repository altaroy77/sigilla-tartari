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
  enum Region { Harbor,City,Shore,Cave,Grove,Boss }
  static Material soil,rockDark,rockWarm,rockPale,plant,needle,linen,brick,ash;
  static Mesh outcrop,amphora;
  static GameObject heroAsset,hopliteAsset,shadeAsset,cyclopsAsset;
  static float G(float x,float z,float cx,float cz,float sx,float sz)=>Mathf.Exp(-((x-cx)*(x-cx)/(sx*sx)+(z-cz)*(z-cz)/(sz*sz)));
  static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
  static float H(Region region,float x,float z){
   float n=(Mathf.PerlinNoise(x*.17f+90,z*.18f+53)-.5f)*.8f;
   if(region==Region.Harbor){
     float shoreZ=-14.4f+1.35f*Mathf.Sin(x*.16f)+.55f*Mathf.Sin(x*.46f);
     if(z<shoreZ)return Mathf.Lerp(-1.85f,0,Smooth(shoreZ-2.7f,shoreZ,z));
     float apron=1-Smooth(9,15,Mathf.Abs(x));return (1-apron)*(2.8f*G(x,z,-16,11,5,9)+2.4f*G(x,z,16,15,5,8)+n);
   }
   if(region==Region.Shore){
     float edge=-14.3f+2.4f*Mathf.Sin(z*.15f)+1.2f*Mathf.Sin(z*.34f);
     if(x<edge)return Mathf.Lerp(-2.0f,.0f,Smooth(edge-3,edge,x));
     return (.15f+3.9f*G(x,z,15,3,7,18)+2.4f*G(x,z,3,16,13,5)+n)*Smooth(9,15,new Vector2(x,z).magnitude);
   }
   if(region==Region.City)return (2.5f*G(x,z,-18,8,7,15)+3.3f*G(x,z,18,14,7,9)+n)*Smooth(10,18,new Vector2(x,z).magnitude);
   if(region==Region.Cave)return (6.2f*G(x,z,-15,6,6,16)+7.1f*G(x,z,15,5,6,14)+6.0f*G(x,z,0,18,15,5)+n)*Smooth(9.8f,16,new Vector2(x,z).magnitude);
   if(region==Region.Grove)return (2.5f*G(x,z,-14,9,7,12)+3.2f*G(x,z,14,12,8,9)+n*.7f)*Smooth(9,16,new Vector2(x,z).magnitude);
   return (3.6f*G(x,z,-16,8,6,12)+3.4f*G(x,z,16,8,6,12)+5.0f*G(x,z,0,20,11,4)+n)*Smooth(10,16,new Vector2(x,z).magnitude);
  }
  static Mesh SaveRegionMesh(string n,List<Vector3> v,List<int> ti){
   var m=new Mesh{name=n};m.SetVertices(v);var uv=new List<Vector2>();foreach(var x in v)uv.Add(new(x.x*.17f,x.z*.17f));m.SetUVs(0,uv);m.SetTriangles(ti,0);m.RecalculateNormals();m.RecalculateBounds();var p=Art+"Models/"+n+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);return old;}AssetDatabase.CreateAsset(m,p);return m;
  }
  static Mesh GroundMesh(Region region){
   const int N=68;var v=new List<Vector3>();var ti=new List<int>();for(int j=0;j<=N;j++)for(int i=0;i<=N;i++){float x=-24+48f*i/N,z=-22+48f*j/N;v.Add(new(x,H(region,x,z),z));}
   for(int j=0;j<N;j++)for(int i=0;i<N;i++){int a=j*(N+1)+i,b=a+1,c=a+N+1,d=c+1;ti.AddRange(new[]{a,c,b,b,c,d});}
   return SaveRegionMesh("Landscape_"+region,v,ti);
  }
  static GameObject MeshAt(string n,Transform p,Mesh m,Material mat,Vector3 pos=default){
   var g=Group(n,p,pos);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;
  }
  static Material Surface(Region r){
   var s=Shader.Find("Sigilla/Aegean Terrain");string p=Art+"Materials/M_Landscape_"+r+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(s);AssetDatabase.CreateAsset(m,p);}m.shader=s;m.SetFloat("_Biome",r==Region.Cave?2:r==Region.Grove?1:0);EditorUtility.SetDirty(m);return m;
  }
  static void Terrain(Transform env,Region region){
   var mesh=GroundMesh(region);var g=MeshAt("Sculpted terrain and coast",env,mesh,Surface(region));g.AddComponent<MeshCollider>().sharedMesh=mesh;
   if(region==Region.Harbor||region==Region.Shore){var sea=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Aegean_water.mat");B("Aegean sea",env,new(0,-.94f,0),new(150,.12f,150),sea);}
  }
  static void Bedrock(Transform env,Region r,Vector3 pos,Vector3 size,float angle){
   pos.y=H(r,pos.x,pos.z)-size.y*.15f;var g=MeshAt("Weathered limestone ledge",env,outcrop,rockWarm,pos);g.transform.localScale=size;g.transform.localRotation=Quaternion.Euler(3,angle,7);
   // A concise physical volume prevents walking through the rock face.
   var b=g.AddComponent<BoxCollider>();b.size=new(.76f,.72f,.72f);b.center=new(0,-.02f,0);
  }
  static void Brush(Transform root,Region r,Vector3 p,float k,bool tree=false){
    p.y=H(r,p.x,p.z);var g=Group(tree?"Wind-bent olive tree":"Mediterranean scrub",root,p).transform;
    if(tree){
      Link("Crooked olive trunk",g,new(0,0,0),new(.12f,1.9f,-.10f),.31f*k,wood);
      for(int j=0;j<5;j++){float a=j*1.25f;var tip=new Vector3(Mathf.Cos(a)*.70f,2.4f+(j%3)*.18f,Mathf.Sin(a)*.63f)*k;
       Link("Olive limb",g,new(0,1.15f*k,0),tip,.12f*k,wood);for(int i=0;i<3;i++){float aa=i*2.15f;E("Irregular silver olive foliage",g,tip+new Vector3(Mathf.Cos(aa)*.30f,.13f*i,Mathf.Sin(aa)*.28f)*k,new Vector3(1.40f,.60f,1.22f)*k,i%2==0?plant:needle);}
      }
    }else{
      for(int i=0;i<3;i++){float a=i*2.1f;E("Lentisk shrub",g,new(Mathf.Cos(a)*k*.2f,k*.12f,Mathf.Sin(a)*k*.2f),new(k,k*.48f,k*.8f),i==0?needle:plant);}
    }
  }
  static void Cypress(Transform parent,Region r,Vector3 pos,float scale){
   pos.y=H(r,pos.x,pos.z);var g=Group("Sacred cypress",parent,pos).transform;
   Link("Cypress trunk",g,Vector3.zero,new(0,3.8f*scale,0),.21f*scale,wood);
   for(int i=0;i<5;i++){float y=.8f+i*.65f;float w=(1.03f-i*.145f)*scale;E("Cypress foliage",g,new(0,y*scale,0),new(w,1.7f*scale,w),i%2==0?plant:needle);}
  }
  static void RaggedWall(Transform p,Vector3 pos,float length,float angle,float high){
   var g=Group("Broken masonry wall",p,pos).transform;g.localRotation=Quaternion.Euler(0,angle,0);int n=Mathf.CeilToInt(length/.83f);
   var rng=new System.Random((int)(pos.x*71+pos.z*93+angle*19));float w=length/n;
   for(int i=0;i<n;i++){int rows=Mathf.Max(1,Mathf.RoundToInt((high/.42f)*(float)(.65+.35*rng.NextDouble())));if(i==1||i==n-2)rows=Mathf.Max(1,rows-1);
     for(int j=0;j<rows;j++){float xx=-length*.5f+(i+.5f)*w+(float)(rng.NextDouble()-.5)*.045f;
       B("Weathered masonry",g,new(xx,.21f+j*.415f,0),new(w-.037f,.405f,.52f+(float)rng.NextDouble()*.07f),rng.NextDouble()<.2?rockPale:rng.NextDouble()<.4?rockDark:stone,true,Quaternion.Euler(0,(float)(rng.NextDouble()-.5)*5,(float)(rng.NextDouble()-.5)*3));}
   }
  }
  static void BrokenColumn(Transform p,Vector3 pos,float height,bool fallen=false){
   var shaft=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/Doric_fluted_shaft.asset");
   var baseG=Group("Collapsed votive column",p,pos);
   if(!fallen){B("Column base",baseG.transform,new(0,.15f,0),new(1.05f,.30f,1.05f),stone,true);var g=MeshAt("Fluted shaft fragment",baseG.transform,shaft,stone,new(0,.30f,0));g.transform.localScale=new(.73f,height/5.4f,.73f);var cap=B("Fractured capital",baseG.transform,new(0,height+.26f,0),new(.64f,.18f,.61f),rockPale,false,Quaternion.Euler(2,8,4));}
   else{var g=MeshAt("Fallen shaft",baseG.transform,shaft,rockPale,new(0,.42f,0));g.transform.localScale=new(.63f,height/5.4f,.63f);g.transform.localRotation=Quaternion.Euler(90,18,0);g.AddComponent<BoxCollider>().size=new(.9f,5.4f,.9f);}
  }
  static void PaveRoad(Transform env,Region r,Vector3[] points,float width,int seed){
   var rng=new System.Random(seed);
   for(int seg=0;seg<points.Length-1;seg++){
    var a=points[seg];var b=points[seg+1];var d=b-a;float len=d.magnitude;var dir=d.normalized;var right=Vector3.Cross(Vector3.up,dir);int n=Mathf.CeilToInt(len/.66f),cols=Mathf.CeilToInt(width/.82f);
    for(int i=0;i<n;i++){float z=len*(i+.5f)/n;float dz=len/n;
     for(int j=0;j<cols;j++){if(rng.NextDouble()<.045)continue;var at=a+dir*z+right*((j+.5f)*width/cols-width*.5f+(i%2)*.10f);at.y=H(r,at.x,at.z)+.037f;
      var m=rng.NextDouble()<.15?rockPale:rng.NextDouble()<.3?rockWarm:stone;B("Hand-set worn paving",env,at,new(width/cols-.045f,.055f,dz-.035f),m,false,Quaternion.LookRotation(dir,Vector3.up)*Quaternion.Euler(0,(float)(rng.NextDouble()-.5)*4,0));}
    }
   }
  }
  static void Scatter(Transform env,Region r,int seed,int count,float clear=9f){
   var rng=new System.Random(seed);
   for(int i=0;i<count;i++){float a=(float)rng.NextDouble()*Mathf.PI*2;float rad=clear+(float)rng.NextDouble()*(20-clear);float x=Mathf.Cos(a)*rad,z=Mathf.Sin(a)*rad;float h=H(r,x,z);if(h<-.1f)continue;
     var p=new Vector3(x,h,z);float k=.15f+(float)rng.NextDouble()*.57f;
     if(i%3==0){var g=MeshAt("Loose fractured stone",env,outcrop,i%2==0?rockPale:rockDark,p);g.transform.localScale=new(k*1.4f,k*.55f,k);g.transform.localRotation=Quaternion.Euler(5,i*53,9);}
     else if(r!=Region.Cave)Brush(env,r,p,k);
   }
  }
  static void Pergola(Transform env,Vector3 at,bool ruined){
   var g=Group(ruined?"Damaged trading stall":"Merchant shelter",env,at).transform;
   foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){if(ruined&&x==1&&z==-1)continue;B("Timber column",g,new(x*1.55f,1.25f,z*.95f),new(.14f,2.50f,.14f),wood,true);}
   B("Rafter beam",g,new(0,2.51f,0),new(3.35f,.14f,2.18f),wood,false,Quaternion.Euler(ruined?9:0,0,ruined?7:0));
   var mm=ruined?ash:linen;B("Sun-bleached linen awning",g,new(0,2.63f,0),new(3.38f,.075f,2.20f),mm,false,Quaternion.Euler(ruined?9:5,0,ruined?7:0));
   B("Merchant counter",g,new(0,.85f,.28f),new(2.85f,.17f,.8f),wood,true);B("Counter foot left",g,new(-1,.43f,.28f),new(.17f,.85f,.7f),wood);B("Counter foot right",g,new(1,.43f,.28f),new(.17f,.85f,.7f),wood);
   Jar(g,new(-.82f,.95f,.25f),amphora,clay,.8f);Jar(g,new(.17f,.95f,.25f),amphora,clay,.7f);
  }
  static void Arch(Transform root,Vector3 p,Quaternion q,bool ruin=false){
   var g=Group(ruin?"Broken stone gate":"City stone gate",root,p).transform;g.localRotation=q;
   foreach(int s in new[]{-1,1}){B("Gate pier",g,new(s*1.45f,1.8f,0),new(.76f,3.60f,.94f),stone,true);B("Gate cornice",g,new(s*1.45f,3.73f,0),new(.99f,.26f,1.10f),rockPale);}
   if(!ruin)B("Gate lintel",g,new(0,3.83f,0),new(3.9f,.46f,1.16f),plaster);
   else B("Fractured lintel remnant",g,new(-.93f,3.79f,0),new(1.72f,.46f,1.05f),stone,false,Quaternion.Euler(0,0,-7));
  }
  static void Harbor(Transform env,ZoneBindings z){
   // A modest sheltered harbor: stone landing, patched timber, market sheds and real route landmarks.
   var quay=Group("Harbor quay",env).transform;
   B("Stone quay platform",quay,new(0,-.21f,-12.1f),new(14,.46f,4.2f),stone,true);
   for(int i=0;i<23;i++)B("Quay ashlar",quay,new(-6.6f+i*.60f,-.08f,-14.12f),new(.56f,.40f,.64f),i%3==0?rockPale:stone,true);
   for(int i=0;i<10;i++)B("Landing gangplank",quay,new(0,-.48f,-14.5f-i*.27f),new(2.0f,.16f,.25f),wood,true);
   foreach(int s in new[]{-1,1})for(int i=0;i<3;i++)B("Mooring pile",quay,new(s*.93f,-.55f,-14.6f-i*.95f),new(.16f,1.12f,.16f),wood);
   BoatBuilder.MakeBoat("Arrival skiff",new(2.03f,-.76f,-16.2f),Quaternion.identity);
   PaveRoad(env,Region.Harbor,new[]{new Vector3(0,0,-11),new(0,0,-6),new(-2,0,-1),new(-8,0,6)},2.8f,22);
   PaveRoad(env,Region.Harbor,new[]{new Vector3(0,0,-6),new(3,0,-1),new(8,0,6)},2.5f,47);
   House(env,new(-7,0,-6),90,false,amphora);House(env,new(7,0,-6),-90,true,amphora);House(env,new(-12,0,2),105,true,amphora);
   Pergola(env,new(-4.6f,0,-9.6f),true);Pergola(env,new(4.5f,0,-9.2f),false);
   RaggedWall(env,new(-9,0,2),5.5f,90,1.9f);RaggedWall(env,new(9.8f,0,2.8f),4.4f,30,1.1f);
   Arch(env,new(-8,0,6),Quaternion.Euler(0,-28,0),true);Arch(env,new(8,0,6),Quaternion.Euler(0,30,0),false);
   var left=Group("Path to ruined city",env,new(-8,0,4.7f));var right=Group("Path along the shore",env,new(8,0,4.7f));z.cityGate=left.transform;z.coastGate=right.transform;
   Torch(env,new(-6.4f,0,5.4f));Torch(env,new(6.4f,0,5.4f));
   Brush(env,Region.Harbor,new(-10,0,-10),1,true);Brush(env,Region.Harbor,new(12,0,7),1.2f,true);
   Scatter(env,Region.Harbor,81,75,12);z.arrival=Group("Fixed arrival",env,new(0,.02f,-11.2f)).transform;
  }
  static void City(Transform env,ZoneBindings z){
   // Delos-inspired urban remains: alley, impluvium, house groups and an irregular plaza.
   PaveRoad(env,Region.City,new[]{new Vector3(-2,0,-13),new(-2,0,-5),new(2,0,0),new(1,0,9)},4.6f,94);
   PaveRoad(env,Region.City,new[]{new Vector3(-11,0,1),new(1,0,0),new(11,0,3)},3.5f,17);
   House(env,new(-9.8f,0,-7.2f),66,true,amphora);House(env,new(9.9f,0,-8.6f),-40,true,amphora);
   House(env,new(-10.7f,0,6.4f),108,true,amphora);House(env,new(11.5f,0,7.8f),-90,false,amphora);
   House(env,new(-4.4f,0,12.6f),174,true,amphora);House(env,new(5.2f,0,13.3f),168,true,amphora);
   RaggedWall(env,new(-11.0f,0,0),5.5f,83,2.1f);RaggedWall(env,new(12.2f,0,.5f),5.6f,-78,1.7f);RaggedWall(env,new(0,0,14.4f),8.0f,0,1.8f);
   Arch(env,new(0,0,-13.6f),Quaternion.identity,true);
   foreach(var p in new[]{new Vector3(-7.3f,0,8),new Vector3(-6,0,9.3f),new Vector3(7.5f,0,9.8f)})BrokenColumn(env,p,2.35f);
   BrokenColumn(env,new(-8.8f,0,-1.7f),2.7f,true);BrokenColumn(env,new(9.0f,0,1.6f),1.8f,true);
   Pergola(env,new(-10,0,-2.8f),true);Torch(env,new(3,0,12));Torch(env,new(-5,0,-12));
   for(int i=0;i<9;i++){float a=i*2*Mathf.PI/9;Jar(env,new(Mathf.Cos(a)*10.8f,0,Mathf.Sin(a)*11.5f),amphora,i%2==0?clay:rockWarm,.64f+(i%3)*.13f);}
   Scatter(env,Region.City,127,110,10);z.encounter=Group("Ruined quarter encounter",env,new(0,0,-.5f)).transform;
  }
  static void Shore(Transform env,ZoneBindings z){
   // Open shore: no artificial courtyard walls, only the coastline and terraces.
   for(int i=0;i<7;i++){float z0=-14+i*4.4f;Bedrock(env,Region.Shore,new(14.5f,0,z0),new(5.0f+i%2,3.8f+i%3,4.5f),i*36);}
   for(int i=0;i<6;i++)Bedrock(env,Region.Shore,new(-8.8f+(i%2)*.6f,0,12+i*.8f),new(2.6f,2.0f,2.9f),i*54);
   PaveRoad(env,Region.Shore,new[]{new Vector3(5,0,-17),new(3,0,-12),new(5,0,-7),new(6,0,1),new(4,0,12)},1.6f,12);
   RaggedWall(env,new(9.6f,0,-4),4.6f,90,1.25f);RaggedWall(env,new(9,0,8),3.7f,27,.85f);
   BrokenColumn(env,new(10.3f,0,10),2.8f,true);BrokenColumn(env,new(11.2f,0,4),2.1f);
   BoatBuilder.MakeBoat("Abandoned fisher skiff",new(-15.2f,-.79f,-6.8f),Quaternion.Euler(0,25,0));
   Brush(env,Region.Shore,new(11,0,6.9f),1.18f,true);Brush(env,Region.Shore,new(9,0,-14),1,true);
   Scatter(env,Region.Shore,73,125,9);z.coastalEncounter=z.encounter=Group("Shore encounter",env,Vector3.zero).transform;
  }
  static void Cave(Transform env,ZoneBindings z){
   // A rocky inland cleft, the opening to Tartarus cut into the northern mass.
   for(int side=-1;side<=1;side+=2)for(int i=0;i<6;i++){Bedrock(env,Region.Cave,new(side*(12.9f+i%2),0,-11+i*5.2f),new(5.9f,5.8f+i%3,5.5f),i*31+side*22);}
   var cave=Group("Black cavern entrance",env,new(0,0,13.5f)).transform;
   B("Darkness beyond cavern",cave,new(0,2.4f,1.65f),new(6.8f,5.0f,.25f),shadow,true);
   Bedrock(env,Region.Cave,new(-4.7f,0,13.8f),new(5.5f,7.2f,5.1f),7);Bedrock(env,Region.Cave,new(4.7f,0,13.8f),new(5.6f,7.1f,5.1f),-4);
   var roof=MeshAt("Bedrock spanning the cave mouth",env,outcrop,rockDark,new(0,5.3f,14));roof.transform.localScale=new(10.7f,5.3f,5.3f);
   var glow=M("M_Cave_tartarus_crystal",new(.40f,.17f,.40f));
   for(int i=0;i<15;i++){float a=i*2*Mathf.PI/15;var p=new Vector3(Mathf.Cos(a)*10.6f,0,Mathf.Sin(a)*10.6f);var o=MeshAt("Tartarus crystal cluster",env,outcrop,glow,p);o.transform.localScale=new(.30f,.92f+(i%3)*.26f,.26f);o.transform.localRotation=Quaternion.Euler(15,i*53,26);}
   Torch(env,new(-7,0,-8));Torch(env,new(7,0,-8));Torch(env,new(-5.3f,0,11));Torch(env,new(5.3f,0,11));
   Scatter(env,Region.Cave,103,115,9);z.challenge=z.encounter=Group("Cavern clearing encounter",env,Vector3.zero).transform;
  }
  static void Grove(Transform env,ZoneBindings z){
   // Sacred woodland, loose paths, stone altar and a human-scale merchant shelter.
   for(int i=0;i<17;i++){float a=i*2*Mathf.PI/17;var p=new Vector3(Mathf.Cos(a)*(10.2f+i%3),0,Mathf.Sin(a)*(11.6f+i%2));if(i%3==0)Cypress(env,Region.Grove,p,1+(i%3)*.16f);else Brush(env,Region.Grove,p,1+(i%4)*.13f,true);}
   PaveRoad(env,Region.Grove,new[]{new Vector3(0,0,-10),new(-1,0,-3),new(0,0,5)},1.7f,6);
   RaggedWall(env,new(0,0,9.3f),7.3f,0,1.1f);
   BrokenColumn(env,new(-2.7f,0,8.0f),2.1f);BrokenColumn(env,new(2.7f,0,8),3.15f);
   B("Sanctuary stone dais",env,new(0,.12f,5.3f),new(4.1f,.24f,3.5f),stone,true);
   B("Marble altar",env,new(0,.77f,5.3f),new(2.35f,.96f,1.25f),plaster,true);B("Offering slab",env,new(0,1.37f,5.3f),new(2.85f,.19f,1.8f),bronze);
   Torch(env,new(-2.2f,.0f,5.3f));Torch(env,new(2.2f,0,5.3f));Pergola(env,new(-5.4f,0,1.4f),false);
   Scatter(env,Region.Grove,53,130,7);z.sanctuary=Group("Grove entry",env,new(0,.02f,-6)).transform;
  }
  static void BossTemple(Transform env,ZoneBindings z){
   // An ancient sanctuary laid over a naturally rising headland; broken peristyle and seal fragments.
   PaveRoad(env,Region.Boss,new[]{new Vector3(0,0,-15),new(0,0,-5),new(0,0,8)},4.0f,42);
   B("Old temple stylobate",env,new(0,.12f,1),new(20,.24f,20.0f),stone,true);
   // Wide fighting space inside the fractured colonnade, not a featureless box.
   for(int side=-1;side<=1;side+=2)for(int i=0;i<6;i++){
      float z0=-8.0f+i*3.6f;BrokenColumn(env,new(side*10.4f,0,z0),i%3==0?2.2f:4.7f);
   }
   foreach(int s in new[]{-1,1})RaggedWall(env,new(s*8.6f,0,12.1f),5.1f,0,3.2f);
   var seal=Group("Bronze gates of Tartarus",env,new(0,0,11.4f)).transform;
   foreach(int s in new[]{-1,1}){B("Monumental gate pier",seal,new(s*2.7f,2.65f,0),new(1.25f,5.3f,1.56f),stone,true);B("Broken bronze leaf",seal,new(s*1.59f,2.0f,-.1f),new(2.25f,3.95f,.22f),bronze,false,Quaternion.Euler(0,s*21,s*10));}
   B("Cracked entablature",seal,new(0,5.43f,0),new(6.9f,.66f,1.7f),rockPale);B("Tartarus darkness",seal,new(0,2.3f,.6f),new(3.0f,4.6f,.2f),shadow,true);
   var sigil=M("M_Broken_seal",new(.28f,.10f,.38f));for(int i=0;i<7;i++)B("Jagged corruption fissure",env,new(Mathf.Sin(i*.8f)*.6f,.27f,8.9f-i*.54f),new(.15f,.045f,.75f),sigil,false,Quaternion.Euler(0,i*17,0));
   for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f+.6f;Torch(env,new(Mathf.Cos(a)*10.8f,0,Mathf.Sin(a)*10.4f));}
   Scatter(env,Region.Boss,67,84,11);z.boss=Group("Cyclops sacred court",env,new(0,.25f,0)).transform;
  }
  static void InitMaterials(){
   stone=M("M_Coast_limestone",new(.66f,.62f,.53f));plaster=M("M_Coast_plaster",new(.84f,.81f,.70f));clay=M("M_Coast_terracotta",new(.54f,.23f,.13f));wood=M("M_Coast_wood",new(.28f,.21f,.14f));earth=M("M_Coast_earth",new(.52f,.45f,.34f));bronze=M("M_Coast_bronze",new(.58f,.39f,.17f));shadow=M("M_Coast_shadow",new(.10f,.12f,.15f));corruption=M("M_Corrupt_violet",Palette.Corruption);green=M("M_Coast_olive",new(.27f,.34f,.19f));cloth=M("M_Coast_bloodcloth",new(.38f,.13f,.12f));skin=M("M_Corrupt_skin",new(.48f,.38f,.32f));
   rockDark=M("M_Ruins_dark_limestone",new(.39f,.37f,.32f));rockWarm=M("M_Ruins_warm_limestone",new(.57f,.51f,.42f));rockPale=M("M_Ruins_pale_limestone",new(.74f,.72f,.64f));plant=M("M_Mediterranean_leaf",new(.20f,.30f,.15f));needle=M("M_Mediterranean_sunlit_leaf",new(.35f,.42f,.19f));linen=M("M_Harbor_woven_linen",new(.59f,.42f,.24f));ash=M("M_Harbor_scorched_cloth",new(.29f,.22f,.19f));outcrop=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/Haven_Fractured_Rock.asset");
   amphora=Lathe("Coast_Amphora",new[]{0f,.06f,.18f,.37f,.54f,.63f,.70f,.75f},new[]{.08f,.12f,.25f,.31f,.26f,.13f,.13f,.19f});
  }
  static string MakeScene(Region r,string name){
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=r==Region.Cave?new(.29f,.35f,.52f):new(.53f,.67f,.81f);RenderSettings.ambientEquatorColor=r==Region.Cave?new(.25f,.23f,.32f):new(.47f,.46f,.40f);RenderSettings.ambientGroundColor=new(.16f,.19f,.24f);
   var sun=Group("Region sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=r==Region.Cave?.68f:1.55f;sun.color=r==Region.Cave?new(.59f,.65f,.92f):new(1,.90f,.76f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(42,-53,0);RenderSettings.sun=sun;
   var env=Group(name+" landscape").transform;Terrain(env,r);
   var bind=Group(name+" bindings").AddComponent<ZoneBindings>();bind.soldierPrefab=hopliteAsset;bind.shadePrefab=shadeAsset;bind.cyclopsPrefab=cyclopsAsset;
   switch(r){case Region.Harbor:Harbor(env,bind);break;case Region.City:City(env,bind);break;case Region.Shore:Shore(env,bind);break;case Region.Cave:Cave(env,bind);break;case Region.Grove:Grove(env,bind);break;case Region.Boss:BossTemple(env,bind);break;}
   Vector3 start=r==Region.Harbor?bind.arrival.position:r==Region.Grove?bind.sanctuary.position:r==Region.Boss?bind.boss.position+new Vector3(0,0,-6):bind.encounter.position;
   var hero=(GameObject)PrefabUtility.InstantiatePrefab(heroAsset);hero.transform.position=start;bind.hero=hero.GetComponent<HeroMotor>();
   var cameraGo=Group("Main Camera");cameraGo.tag="MainCamera";var cam=cameraGo.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=8.6f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=r==Region.Cave?Palette.Shadow:Palette.Sea;cameraGo.AddComponent<AudioListener>();cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
   var f=cameraGo.AddComponent<IsometricFollow>();f.target=hero.transform;f.size=8.6f;cameraGo.transform.position=start+f.offset;cameraGo.transform.rotation=Quaternion.LookRotation(-f.offset);
   var volume=Group("Color and atmosphere").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art+"Materials/HavenLook.asset");
   string path="Assets/Sigilla/Scenes/"+name+".unity";EditorSceneManager.SaveScene(scene,path);return path;
  }
  [MenuItem("Sigilla Tartari/Build expedition landscapes")]
  public static string BuildLandscape(){
   if(EditorApplication.isPlaying)return "Exit play mode";
   if(SceneManager.GetActiveScene().name!="Haven")EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");
   InitMaterials();
   heroAsset=HeroPrefab(GameObject.Find("Returned hero").transform);hopliteAsset=SoldierPrefab(heroAsset,false);shadeAsset=SoldierPrefab(heroAsset,true);cyclopsAsset=CyclopsPrefab();
   SetupHaven(heroAsset,hopliteAsset,shadeAsset,cyclopsAsset);BoatBuilder.ApplyHaven();
   var scenes=new List<EditorBuildSettingsScene>{new("Assets/Sigilla/Scenes/Haven.unity",true)};
   foreach(var p in new[]{(Region.Harbor,"Coast"),(Region.City,"CityRuins"),(Region.Shore,"RockyCoast"),(Region.Cave,"Cave"),(Region.Grove,"Sanctuary"),(Region.Boss,"BossTemple")})scenes.Add(new EditorBuildSettingsScene(MakeScene(p.Item1,p.Item2),true));
   EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Sigilla/Scenes/Haven.unity");return "Seven connected scenes built.";
  }
 }
}

