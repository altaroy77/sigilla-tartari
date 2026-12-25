Shader "Sigilla/Painted Flame"{
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;half4 c:COLOR;float2 uv:TEXCOORD0;};
   V vert(A v){V o;o.p=TransformObjectToHClip(v.p.xyz);o.c=v.c;o.uv=v.uv;return o;}
   half4 frag(V i):SV_Target{float2 p=(i.uv-.5)*2;float a=1-smoothstep(.35,1,length(p*float2(1.25,.84)));half3 color=lerp(i.c.rgb,half3(1,.83,.44),saturate(1-length(p))*0.4);return half4(color,i.c.a*a);}
   ENDHLSL
  }
 }
}
