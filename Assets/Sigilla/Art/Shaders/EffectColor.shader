Shader "Sigilla/EffectColor"
{
 Properties{_BaseColor("Tint",Color)=(1,1,1,1)}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
   struct A{float4 p:POSITION;half4 color:COLOR;};struct V{float4 p:SV_POSITION;half4 c:COLOR;};
   V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.c=i.color*_BaseColor;return o;}
   half4 frag(V i):SV_Target{return i.c;}
   ENDHLSL
  }
 }
}
