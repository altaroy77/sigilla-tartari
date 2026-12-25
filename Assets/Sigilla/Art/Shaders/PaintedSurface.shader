Shader "Sigilla/Painted Surface"
{
 Properties {
  _BaseMap("Painted pattern",2D)="white"{} _BaseColor("Pigment",Color)=(.75,.65,.5,1) _Cutoff("Cutoff",Range(0,1))=.5
  _MapWeight("Pattern strength",Range(0,1))=0 _MaterialKind("Pigment type",Float)=0 _Brush("Paint stroke",Range(0,1))=.35
  _Style("Illustration palette",Range(0,1))=0 _EmissionColor("Emissive pigment",Color)=(0,0,0,0)
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "PaintedForward" Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST; half4 _BaseColor; half4 _EmissionColor; half _MapWeight,_MaterialKind,_Brush,_Style,_Cutoff;
   CBUFFER_END
   struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;float4 shadowCoord:TEXCOORD4;};
   float hash(float2 x){return frac(sin(dot(x,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
   V vert(A v){V o;VertexPositionInputs vp=GetVertexPositionInputs(v.p.xyz);o.world=vp.positionWS;o.p=vp.positionCS;o.shadowCoord=GetShadowCoord(vp);o.n=TransformObjectToWorldNormal(v.n);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(o.p.z);return o;}
   half4 frag(V i):SV_Target {
    half3 n=normalize(i.n); float3 p=i.world; half3 v=normalize(_WorldSpaceCameraPos-p);
    float2 q=(abs(n.y)>.62)?p.xz:(abs(n.x)>.62?p.zy:p.xy);
    float variation=noise(q*.85)*.60+noise(q*2.7+float2(7,3))*.4;
    float stroke=noise(q*float2(2.2,11)+variation*.6);
    float kind=_MaterialKind;
    if(kind>.5&&kind<1.5){stroke=noise(float2(q.x*9+noise(q*.8)*.9,q.y*.9));}
    else if(kind>1.5&&kind<2.5){stroke=noise(q*float2(8,19));}
    else if(kind>4.5&&kind<5.5){stroke=noise(float2(q.x*4,q.y*14));}
    float pigment=1+_Brush*((variation-.45)*.26+(stroke-.5)*.11);
    half3 pattern=half3(1,1,1);if(_MapWeight>.001)pattern=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half3 base=_BaseColor.rgb*lerp(half3(1,1,1),pattern,_MapWeight)*pigment;
    Light l=GetMainLight(i.shadowCoord);
    float ndl=saturate(dot(n,l.direction)); float illuminated=ndl*l.shadowAttenuation;
    float b0=smoothstep(.22,.38,illuminated),b1=smoothstep(.62,.79,illuminated);
    float3 shade=lerp(float3(.35,.47,.65),float3(.17,.28,.48),saturate(_Style));
    float3 paintTone=lerp(shade,lerp(float3(.82,.83,.80),float3(.62,.67,.76),_Style),b0); paintTone=lerp(paintTone,float3(1.13,1.04,.89),b1);
    half3 color=base*paintTone;
    half rim=pow(saturate(1-dot(n,v)),2.3); color=lerp(color,color*.68,rim*(.25+.35*_Style));
    if(kind>2.5&&kind<3.5){half3 hv=normalize(l.direction+v);half spec=smoothstep(.78,.89,dot(n,hv))*l.shadowAttenuation;color+=spec*half3(.27,.20,.09);}
    #if defined(_ADDITIONAL_LIGHTS)
    uint count=GetAdditionalLightsCount();for(uint j=0;j<count;j++){Light a=GetAdditionalLight(j,p);color+=base*a.color*saturate(dot(n,a.direction))*(a.distanceAttenuation*a.shadowAttenuation)*.45;}
    #endif
    return half4(color+_EmissionColor.rgb,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
