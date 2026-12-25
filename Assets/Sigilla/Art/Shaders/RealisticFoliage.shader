Shader "Sigilla/Realistic Foliage" {
 Properties { _BaseColor("Leaf reflectance",Color)=(.14,.20,.09,1) _BaseMap("Base",2D)="white"{} _Cutoff("Cutoff",Range(0,1))=.5 _Wind("Canopy sway",Range(0,.4))=.035 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass { Name "ForwardLit" Tags {"LightMode"="UniversalForward"} Cull Off
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor;float _Wind;CBUFFER_END
 struct A {float4 pos:POSITION;float3 n:NORMAL;};
 struct V {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;half fog:TEXCOORD2;};
 V vert(A v){V o;o.wp=TransformObjectToWorld(v.pos.xyz);float t=_Time.y;float sway=(sin(o.wp.x*.37+o.wp.z*.15+t*1.4)+.43*sin(o.wp.z*.66-t*2.35))*_Wind;o.wp.x+=sway;o.wp.z+=sway*.46;o.pos=TransformWorldToHClip(o.wp);o.n=TransformObjectToWorldNormal(v.n);o.fog=ComputeFogFactor(o.pos.z);return o;}
 half4 frag(V i):SV_Target {half3 n=normalize(i.n);half3 view=GetWorldSpaceNormalizeViewDir(i.wp);n*=dot(n,view)<0?-1:1;Light l=GetMainLight(TransformWorldToShadowCoord(i.wp));half nd=dot(n,l.direction);half lit=saturate(nd*.72+.28);half trans=saturate(-nd)*.10;half noise=frac(sin(dot(floor(i.wp*6.8),float3(12.9898,36.233,78.233)))*43758.5453);half3 pigment=_BaseColor.rgb*lerp(.83,1.12,noise);half3 amb=max(SampleSH(n),half3(.09,.11,.08));half3 col=pigment*(amb*.80+l.color*(lit+trans)*l.shadowAttenuation*.80);return half4(MixFog(col,i.fog),1);}
 ENDHLSL }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
