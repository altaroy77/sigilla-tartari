Shader "Sigilla/Foliage"
{
 Properties { _BaseColor("Leaf pigment",Color)=(.4,.5,.25,1) _BaseMap("Base",2D)="white"{} _Cutoff("Cutoff",Range(0,1))=.5 _Wind("Canopy sway",Range(0,.4))=.18 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Name "LeafForward" Tags{"LightMode"="UniversalForward"} Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial) float4 _BaseColor;float _Wind;CBUFFER_END
   struct A{float4 pos:POSITION;float3 n:NORMAL;};struct V{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;};
   V vert(A v){V o;o.wp=TransformObjectToWorld(v.pos.xyz);float t=_Time.y;float sway=(sin(o.wp.x*.37+o.wp.z*.15+t*1.4)+.43*sin(o.wp.z*.66-t*2.35))*_Wind;float strength=saturate(v.pos.y*.56);o.wp.x+=sway*strength;o.wp.z+=sway*.46*strength;o.pos=TransformWorldToHClip(o.wp);o.n=TransformObjectToWorldNormal(v.n);return o;}
   half4 frag(V i):SV_Target{half3 n=normalize(i.n);Light l=GetMainLight();float f=abs(dot(n,l.direction));float band=smoothstep(.31,.52,f);float high=smoothstep(.72,.86,f);half3 col=_BaseColor.rgb*lerp(lerp(half3(.43,.58,.68),half3(.86,.88,.68),band),half3(1.13,1.05,.75),high);return half4(col,1);}
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
