Shader "Sigilla/Foliage"
{
 Properties { _BaseColor("Leaf tint",Color)=(.4,.5,.25,1) _BaseMap("Base",2D)="white"{} _Cutoff("Cutoff",Range(0,1))=.5 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Name "LeafForward" Tags{"LightMode"="UniversalForward"} Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
   struct A{float4 pos:POSITION;float3 n:NORMAL;};struct V{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;};
   V vert(A v){V o;o.wp=TransformObjectToWorld(v.pos.xyz);o.pos=TransformWorldToHClip(o.wp);o.n=TransformObjectToWorldNormal(v.n);return o;}
   half4 frag(V i):SV_Target{half3 n=normalize(i.n);Light l=GetMainLight(TransformWorldToShadowCoord(i.wp));half wrap=.38+.62*abs(dot(n,l.direction));half3 c=_BaseColor.rgb*(half3(.60,.66,.65)+l.color*wrap*lerp(.55,1,l.shadowAttenuation)*.62);return half4(c,1);}
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
