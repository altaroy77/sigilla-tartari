Shader "Sigilla/Grass Paint"{
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{Tags{"LightMode"="UniversalForward"}Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 p:POSITION;float4 c:COLOR;};struct V{float4 p:SV_POSITION;half3 c:TEXCOORD0;};
   V vert(A v){V o;float3 w=TransformObjectToWorld(v.p.xyz);float f=v.c.a;float wind=sin(_Time.y*1.7+w.x*.56+w.z*.28)+.34*sin(_Time.y*3.1+w.z*.91);w.x+=wind*.08*f;w.z+=wind*.04*f;o.p=TransformWorldToHClip(w);o.c=v.c.rgb;return o;}
   half4 frag(V i):SV_Target{return half4(i.c,1);}
   ENDHLSL
  }
 }
}
