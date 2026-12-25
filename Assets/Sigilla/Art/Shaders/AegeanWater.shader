Shader "Sigilla/Aegean Water"
{
 Properties { _BaseColor("Deep water",Color)=(.07,.35,.40,1) _ShallowColor("Sunlit water",Color)=(.15,.59,.63,1) }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Tags{"LightMode"="UniversalForward"} Cull Back
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial) half4 _BaseColor;half4 _ShallowColor;CBUFFER_END
   struct A{float4 pos:POSITION;};struct V{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;};
   float Wave(float2 p,float t){return sin(p.x*.76+p.y*.46+t*.75)*.013+sin(p.x*1.94-p.y*1.37+t*1.12)*.009;}
   V vert(A i){V o;o.wp=TransformObjectToWorld(i.pos.xyz);o.wp.y+=Wave(o.wp.xz,_Time.y);o.pos=TransformWorldToHClip(o.wp);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+float2(1,1)),f.x),f.y);}
   half4 frag(V i):SV_Target{
    float2 p=i.wp.xz; float t=_Time.y;float a=sin(dot(p,float2(.76,.46))+t*.75),b=sin(dot(p,float2(1.94,-1.37))+t*1.12);
    float v=N(p*.18+float2(t*.012,0))*.66+N(p*.45-float2(t*.024,t*.014))*.34;
    half3 n=normalize(half3(.016*a+.027*b,1,.018*a-.023*b));half3 view=normalize(_WorldSpaceCameraPos-i.wp);Light l=GetMainLight();half3 h=normalize(l.direction+view);
    half sparkle=pow(saturate(dot(n,h)),48)*.35;half foam=pow(max(0,sin(dot(p,float2(4.3,1.7))+N(p*.6)*4+t*1.1)),24)*.032;
    half3 shade=lerp(_BaseColor.rgb,_ShallowColor.rgb,smoothstep(.15,.80,v)*.62+a*.035+b*.024);shade+=sparkle*l.color+foam;
    return half4(shade,1);
   }
   ENDHLSL
  }
 }
}
