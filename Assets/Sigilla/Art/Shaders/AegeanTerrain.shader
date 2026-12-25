Shader "Sigilla/Aegean Terrain"
{
 Properties { _BaseMap("Base",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _Cutoff("Cutoff",Range(0,1))=.5 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Name "TerrainForward"
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
   struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; };
   Varyings vert(Attributes i){Varyings o;o.positionWS=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(i.normalOS);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+float2(1,1)),f.x),f.y);}
   half4 frag(Varyings i):SV_Target
   {
    float3 p=i.positionWS;half3 n=normalize(i.normalWS);
    float broad=Noise(p.xz*.19)+.38*Noise(p.xz*.51+13);
    float grain=Noise(p.xz*1.35+float2(p.y*.38,p.y*.24))*.62+.38*Noise(p.xz*3.1+p.y*.46);
    float strata=sin(p.y*2.7 + Noise(p.xz*.22)*4 + p.x*.08 +p.z*.07);
    float sharp=smoothstep(.24,.76,1-n.y);
    float grass=smoothstep(.70,1.02,broad)*(1-sharp)*smoothstep(1,3,p.y);
    // Dry courtyard occupies only the actual temple footprint and approach.
    float inside=1-smoothstep(0,2.4,max(abs(p.x)-8.0,abs(p.z-3.2)-14.3));
    grass*=1-inside;
    half3 ochre=half3(.45,.32,.17)*(0.86+grain*.22);
    half3 olive=lerp(half3(.22,.25,.10),half3(.32,.33,.14),grain);
    half3 stone=lerp(half3(.29,.24,.18),half3(.53,.44,.30),smoothstep(.20,.80,grain*.65+strata*.12+.12));
    half3 col=lerp(lerp(ochre,olive,grass),stone,sharp);
    half3 sand=half3(.59,.48,.28)*(0.9+.12*grain);
    col=lerp(col,sand,(1-smoothstep(-.5,1.0,p.y))*(1-sharp*.65));
    col=lerp(col,half3(.20,.25,.22),1-smoothstep(-1.6,-.65,p.y));
    Light light=GetMainLight(TransformWorldToShadowCoord(p));
    half ndl=saturate(dot(n,light.direction));
    half3 diffuse=col*(half3(.42,.45,.50)+light.color*ndl*light.shadowAttenuation*.72);
    return half4(diffuse,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
