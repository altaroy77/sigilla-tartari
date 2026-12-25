using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace Sigilla.EditorTools
{
    // A continuous bedrock and soil surface. Informative references: the terraces of
    // Cape Sounion and exposed Aegean limestone shorelines, not an imported DEM.
    public static class HavenReliefPass
    {
        const string Art="Assets/Sigilla/Art/";
        const float Terrace=3.65f;
        const int Angular=144, Radial=36;
        static Material M(string name,Color color){
            var p=Art+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(m);return m;
        }
        static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        static float G(float x,float z,float cx,float cz,float sx,float sz)=>Mathf.Exp(-((x-cx)*(x-cx)/(sx*sx)+(z-cz)*(z-cz)/(sz*sz)));
        static float Boundary(float a){
            float cove=Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a*Mathf.Rad2Deg,-90)/21,2));
            return 1+.14f*Mathf.Sin(3*a+.9f)+.10f*Mathf.Cos(2*a-1.6f)+.09f*Mathf.Sin(5*a+.7f)+.035f*Mathf.Sin(13*a)-.19f*cove;
        }
        static Vector3 XY(float r,float a){
            float b=Boundary(a);return new Vector3(Mathf.Cos(a)*11.8f*b*r,0,Mathf.Sin(a)*10.3f*b*r);
        }
        static float PointHeight(float r,float a){
            Vector3 p=XY(r,a);float x=p.x,z=p.z;
            float n=(Mathf.PerlinNoise(x*.38f+19,z*.42f+3)-.5f)*.9f+(Mathf.PerlinNoise(x*1.25f+38,z*1.18f+22)-.5f)*.27f;
            float massif=2.70f+3.4f*G(x,z,-6.8f,3.2f,3.8f,4.7f)+4.0f*G(x,z,5.8f,5.8f,4.0f,3.3f)
                +1.45f*G(x,z,6.6f,-2.8f,3.3f,3.6f)-1.0f*G(x,z,-5.7f,-3.3f,2.4f,3.2f)+n;
            // Flat ground only directly underneath the temple and its front porch.
            float clearance=Mathf.Max(Mathf.Abs(x)-3.04f,Mathf.Abs(z-1f)-4.45f);
            float terrace=1-Smooth(0,1.35f,clearance);
            massif=Mathf.Lerp(massif,Terrace,terrace);
            // Stepped exposed bedrock around the shelf, rather than a mound of separate props.
            float wall=1-Smooth(.77f,.985f,r);
            float y=Mathf.Lerp(-1.36f,massif,wall);
            if(r>.76f&&r<.985f){
                float bands=.24f*Mathf.Sin((r-.76f)*86+Mathf.Sin(a*11)*.85f)+.18f*Mathf.Sin(a*26+r*28);
                y+=bands*Mathf.Sin(Mathf.InverseLerp(.76f,.985f,r)*Mathf.PI);
            }
            // Natural lower beach and switchback corridor in the bay.
            if(z<-3.30f){
                float center=.64f*Mathf.Sin((z+3.3f)*.58f);
                float blend=(1-Smooth(.53f,1.65f,Mathf.Abs(x-center)))*Smooth(-3.3f,-3.9f,z);
                float front=XY(1,-Mathf.PI/2).z;
                float descent=Mathf.Clamp01((-z-3.3f)/(-front-3.3f));
                float grade=Mathf.Lerp(Terrace,-.63f,Mathf.SmoothStep(0,1,descent));
                y=Mathf.Lerp(y,grade,blend);
            }
            if(r>=1.008f)y=Mathf.Min(y,-1.34f);
            return y;
        }
        static Mesh SaveMesh(string name,List<Vector3> v,List<int>[] tris){
            var mesh=new Mesh{name=name};mesh.SetVertices(v);var uv=new List<Vector2>();foreach(var p in v)uv.Add(new(p.x*.22f,p.z*.22f));mesh.SetUVs(0,uv);
            mesh.subMeshCount=tris.Length;for(int i=0;i<tris.Length;i++)mesh.SetTriangles(tris[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            var path=Art+"Models/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static GameObject MeshObj(string name,Transform p,Mesh m,Material[] mats){
            var g=new GameObject(name);g.transform.SetParent(p,false);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterials=mats;return g;
        }
        static Mesh Terrain(){
            var v=new List<Vector3>();var tris=new List<int>[7];for(int i=0;i<tris.Length;i++)tris[i]=new();
            for(int j=0;j<=Radial;j++)for(int i=0;i<Angular;i++){
                float r=.0005f+(1.05f-.0005f)*j/Radial;float a=2*Mathf.PI*i/Angular;var p=XY(r,a);p.y=PointHeight(r,a);v.Add(p);
            }
            for(int j=0;j<Radial;j++)for(int i=0;i<Angular;i++){
                int a=j*Angular+i,b=j*Angular+(i+1)%Angular,c=(j+1)*Angular+i,d=(j+1)*Angular+(i+1)%Angular;
                void Face(int x,int y,int z){
                    var center=(v[x]+v[y]+v[z])/3;var wa=Vector3.Scale(v[y]-v[x],new(2.6f,2,3.2f));var wb=Vector3.Scale(v[z]-v[x],new(2.6f,2,3.2f));
                    float slope=Vector3.Cross(wa,wb).normalized.y;
                    float grain=Mathf.PerlinNoise(center.x*.42f+15,center.z*.45f+42);
                    float bands=Mathf.Sin(center.y*5.7f+Mathf.Sin(center.x*.65f+center.z*.6f)*1.6f);
                    int idx;
                    if(center.y<-.50f)idx=6;
                    else if(center.y<.20f&&slope>.50f)idx=5;
                    else if(slope<.68f)idx=bands>.45f?4:grain>.51f?3:2;
                    else if(grain>.58f)idx=1;
                    else if(grain<.33f)idx=2;
                    else idx=0;
                    var clear=Mathf.Max(Mathf.Abs(center.x)-3.08f,Mathf.Abs(center.z-1)-4.50f);
                    if(clear<.08f)idx=0;
                    tris[idx].AddRange(new[]{x,y,z});
                }
                Face(a,b,c);Face(b,d,c);
            }
            return SaveMesh("Aegean_Haven_Bedrock",v,tris);
        }
        static GameObject Box(string name,Transform p,Vector3 pos,Vector3 s,Material m,bool coll=false){
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;if(!coll)Object.DestroyImmediate(o.GetComponent<Collider>());return o;
        }
        static GameObject Ball(string name,Transform p,Vector3 pos,Vector3 s,Material m){
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=name;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(o.GetComponent<Collider>());return o;
        }
        static Vector3 Land(MeshCollider mc,Transform p,float x,float z){
            Vector3 w=p.TransformPoint(new(x,20,z));
            if(mc.Raycast(new Ray(w,Vector3.down),out var hit,100))return p.InverseTransformPoint(hit.point);
            return new(x,-1.35f,z);
        }
        public static string Apply(){
            if(EditorApplication.isPlaying)return "Exit play mode";
            var scene=SceneManager.GetActiveScene();if(scene.name!="Haven")return "Open Haven";
            var island=GameObject.Find("Haven - island layout").transform;var coast=island.Find("Coast and vegetation");var temple=island.Find("Temple of the returned");
            var existingTrees=new List<Transform>();foreach(Transform child in coast)if(child.name=="Wind-shaped olive")existingTrees.Add(child);
            var remove=new List<GameObject>();foreach(Transform child in coast)if(!existingTrees.Contains(child))remove.Add(child.gameObject);
            foreach(var o in remove)Object.DestroyImmediate(o);
            var ochre=M("M_Aegean_earth",new(.55f,.45f,.29f));var moss=M("M_Aegean_scrubland",new(.38f,.43f,.24f));var rockA=M("M_Aegean_bedrock_shadow",new(.40f,.35f,.29f));var rockB=M("M_Aegean_bedrock_warm",new(.62f,.53f,.41f));var rockC=M("M_Aegean_bedrock_light",new(.74f,.66f,.49f));var sand=M("M_Aegean_beach",new(.80f,.71f,.49f));var wet=M("M_Aegean_wet_rock",new(.37f,.40f,.35f));
            var terrain=MeshObj("Continuous sculpted limestone massif",coast,Terrain(),new[]{ochre,moss,rockA,rockB,rockC,sand,wet});
                        var terrainShader=Shader.Find("Sigilla/Aegean Terrain");
            if(terrainShader){var mp=Art+"Materials/M_Aegean_blended_surface.mat";var blended=AssetDatabase.LoadAssetAtPath<Material>(mp);if(!blended){blended=new Material(terrainShader);AssetDatabase.CreateAsset(blended,mp);}blended.shader=terrainShader;var all=new Material[7];for(int mi=0;mi<7;mi++)all[mi]=blended;terrain.GetComponent<MeshRenderer>().sharedMaterials=all;}
            var sea=island.Find("Aegean sea");sea.localScale=new(180,.30f,180);
            var col=terrain.AddComponent<MeshCollider>();col.sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;Physics.SyncTransforms();
            temple.localPosition=new(0,Terrace,1f);
            var player=island.Find("Player spawn");var ppos=Land(col,coast,0,-4.1f);player.localPosition=ppos+Vector3.up*.015f;
            foreach(var tree in existingTrees){
                var p=tree.localPosition;var ground=Land(col,coast,p.x,p.z);tree.localPosition=ground;
            }
            var wood=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Olive_bark.mat");
            var stone=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Weathered_limestone.mat");
            var olive=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Olive_leaf.mat");
            var oliveSun=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/M_Olive_leaf_sun.mat");
            var dockZ=XY(1,-Mathf.PI/2).z;var dock=new GameObject("Bay timber landing");dock.transform.SetParent(coast,false);
            var startZ=dockZ+.13f;var endZ=dockZ-1.35f;
            for(int i=0;i<14;i++){float z=Mathf.Lerp(startZ,endZ,i/13f);Box("Narrow weathered plank",dock.transform,new(.64f*Mathf.Sin((dockZ+3.3f)*.58f),-.45f,z),new(1.05f,.08f,.118f),wood,true);}
            for(int i=0;i<4;i++)foreach(var side in new[]{-1,1})Box("Dock foundation pile",dock.transform,new(.64f*Mathf.Sin((dockZ+3.3f)*.58f)+side*.45f,-.79f,Mathf.Lerp(startZ,endZ,i/3f)),new(.07f,.80f,.07f),wood);
            // A terrain-conforming footpath: surface at each point is sampled from the actual mesh.
            var pathV=new List<Vector3>();var pathT=new List<int>();const int pathN=64;float z0=-3.27f,z1=dockZ+.16f;
            for(int i=0;i<pathN;i++){float z=Mathf.Lerp(z0,z1,i/(float)(pathN-1));float x=.64f*Mathf.Sin((z+3.3f)*.58f);float width=.49f+.06f*Mathf.Sin(i*.21f);pathV.Add(Land(col,coast,x-width,z)+Vector3.up*.024f);pathV.Add(Land(col,coast,x+width,z)+Vector3.up*.024f);}
            for(int i=0;i<pathN-1;i++){int a=i*2,b=a+2;pathT.AddRange(new[]{a,a+1,b,a+1,b+1,b});}
            var pathMat=M("M_Aegean_Path",new(.71f,.63f,.44f));MeshObj("Winding footpath to landing",coast,SaveMesh("Haven_Winding_Path",pathV,new List<int>[] {pathT}),new[]{pathMat});
            // Small dry stone retaining courses bordering the temple terrace.
            for(int k=0;k<31;k++){float x=-3.18f+k*.212f;float z=-3.48f;var g=Land(col,coast,x,z);if(Mathf.Abs(x)<.66f)continue;
                for(int row=0;row<2;row++)Box("Terrace retaining limestone course",coast,new(x+(row%2)*.052f,g.y+.07f+row*.14f,z),new(.205f,.139f,.15f),row%2==0?rockB:rockC,true);
            }
            // Low Mediterranean scrub is attached to the exact surface, densest on gentler shoulders.
            var rng=new System.Random(611);for(int i=0;i<340;i++){
                float a=(float)rng.NextDouble()*2*Mathf.PI;float r=.36f+(float)rng.NextDouble()*.57f;var q=XY(r,a);
                if(Mathf.Abs(q.x)<3.20f&&Mathf.Abs(q.z-1)<4.60f)continue;
                if(q.z<-3&&Mathf.Abs(q.x-.64f*Mathf.Sin((q.z+3.3f)*.58f))<.8f)continue;
                var point=Land(col,coast,q.x,q.z);if(point.y<.60f)continue;
                var w=coast.TransformPoint(point+Vector3.up*5);if(!col.Raycast(new Ray(w,Vector3.down),out var hit,100)||hit.normal.y<.58f)continue;
                float k=.12f+(float)rng.NextDouble()*.23f;
                Ball("Thyme and lentisk on slope",coast,point+Vector3.up*k*.12f,new(k,k*.48f,k),i%4==0?oliveSun:olive);
            }
            // Narrow interrupted foam appears at the actual waterline rather than along an arbitrary oval.
            var foamV=new List<Vector3>();var foamT=new List<int>();
            for(int i=0;i<Angular;i++){
                float a=2*Mathf.PI*i/Angular,lo=.70f,hi=1.04f;
                for(int j=0;j<13;j++){float mid=(lo+hi)*.5f;if(PointHeight(mid,a)>-.63f)lo=mid;else hi=mid;}
                var b=XY(hi+.006f,a);var c=XY(hi+.013f,a);b.y=c.y=-.612f;foamV.Add(b);foamV.Add(c);
            }
            for(int i=0;i<Angular;i++){if(Mathf.Sin(i*.21f)<-.45f)continue;int a=i*2,b=(i+1)%Angular*2;foamT.AddRange(new[]{a,b,a+1,b,b+1,a+1});}
            var foam=M("M_Aegean_Surf",new(.51f,.72f,.68f));MeshObj("Surf along actual tidal edge",coast,SaveMesh("Haven_Tidal_Edge",foamV,new List<int>[] {foamT}),new[]{foam});
            var cam=Camera.main;cam.transform.position=new(42,32,-49);cam.transform.LookAt(new Vector3(0,8.0f,0));cam.orthographicSize=31f;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.ExecuteMenuItem("Window/General/Game");
            return $"Island vertices: {terrain.GetComponent<MeshFilter>().sharedMesh.vertexCount}; temple elevation {temple.position.y:F1} m; player height {player.position.y:F1} m";
        }
    }
}

