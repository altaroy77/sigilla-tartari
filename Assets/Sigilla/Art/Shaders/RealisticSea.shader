Shader "Sigilla/Realistic Sea" {
 Properties {
 _BaseColor("Deep sea",Color)=(.016,.12,.19,1) _ShallowColor("Shallow sea",Color)=(.10,.38,.34,1)
 _DepthMap("Bathymetry",2D)="white"{} _MapRect("World extents",Vector)=(-70,-50,140,130) _WaveHeight("Swell",Range(0,.3))=.12 _RockyCoast("Rocky exposed coast",Range(0,1))=0 _FoamStrength("Foam strength",Range(0,1))=1 _SpecularStrength("Sun glint",Range(0,1))=1
 }
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}Pass{Tags{"LightMode"="UniversalForward"}Cull Back
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
 CBUFFER_START(UnityPerMaterial) float4 _MapRect;half4 _BaseColor,_ShallowColor;float _WaveHeight,_RockyCoast,_FoamStrength,_SpecularStrength;CBUFFER_END
 struct A{float4 pos:POSITION;};struct V{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;float fog:TEXCOORD1;};
 float wave(float2 p,float t){return sin(p.x*.33+p.y*.23+t*.85)*.56+sin(p.x*.64-p.y*.48+t*1.25)*.29+sin(-p.x*.15+p.y*.89+t*1.05)*.15;}
 V vert(A i){V o;o.wp=TransformObjectToWorld(i.pos.xyz);o.wp.y+=wave(o.wp.xz,_Time.y)*_WaveHeight;o.pos=TransformWorldToHClip(o.wp);o.fog=ComputeFogFactor(o.pos.z);return o;}
 float Detail(float2 p,float t){return sin(dot(p,float2(2.4,1.3))+t*1.4)*.023+sin(dot(p,float2(-3.3,1.9))-t*1.1)*.014+sin(dot(p,float2(5.2,.7))+t*2.7)*.006;}
 half4 frag(V i):SV_Target {
 float2 p=i.wp.xz;float t=_Time.y;float detail=1-smoothstep(160,850,distance(i.wp,_WorldSpaceCameraPos));float2 uv=(p-_MapRect.xy)/_MapRect.zw;float depth=6;
 if(min(uv.x,uv.y)>=0&&max(uv.x,uv.y)<=1)depth=6*SAMPLE_TEXTURE2D(_DepthMap,sampler_DepthMap,uv).r;
 float h=(wave(p,t)*_WaveHeight+Detail(p,t))*detail;float a=(wave(p+float2(.075,0),t)*_WaveHeight+Detail(p+float2(.075,0),t))*detail;float b=(wave(p+float2(0,.075),t)*_WaveHeight+Detail(p+float2(0,.075),t))*detail;
 half3 n=normalize(half3(-(a-h)/.075,1,-(b-h)/.075));half3 v=GetWorldSpaceNormalizeViewDir(i.wp);
 half fresnel=.025+.975*pow(1-saturate(dot(n,v)),5);half3 diffuse=lerp(_ShallowColor.rgb,_BaseColor.rgb,smoothstep(.10,lerp(5,2.1,_RockyCoast),depth));float macro=sin(dot(p,float2(.055,.032))+t*.11)+.45*sin(dot(p,float2(-.031,.076))-t*.08);diffuse*=1+detail*(.045*macro+.035*wave(p,t));
 half3 sky=lerp(half3(.54,.65,.79),half3(.16,.29,.43),saturate(n.y));half3 col=lerp(diffuse,sky,fresnel*.7);float ripple=sin(dot(p,float2(.91,.42))+t*.9)*.45+sin(dot(p,float2(1.75,-.51))-t*1.17)*.32+sin(dot(p,float2(3.55,.76))+t*1.8)*.23;col*=1+_RockyCoast*.055*ripple;
 Light sun=GetMainLight();half3 H=normalize(sun.direction+v);half glint=pow(saturate(dot(n,H)),128)*.65+pow(saturate(dot(n,H)),35)*.10;col+=sun.color*glint*detail*_SpecularStrength;
 float shore=depth+.12*wave(p,t);float foam=(1-smoothstep(.05,lerp(.45,.22,_RockyCoast),shore))*smoothstep(-.08,.06,shore);float breaks=smoothstep(-.15,.45,sin(p.x*.9+p.y*.63+t*.85)+.40*sin(p.x*2.7-p.y*.39-t*1.12));foam*=lerp(1,breaks,_RockyCoast);col=lerp(col,half3(.60,.78,.76),foam*lerp(.70,.40,_RockyCoast)*detail*_FoamStrength);
 return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 }}
}
