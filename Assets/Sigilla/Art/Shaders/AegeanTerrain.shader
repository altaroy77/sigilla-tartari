Shader "Sigilla/Aegean Terrain"
{
 Properties { _BaseMap("Base",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _Cutoff("Cutoff",Range(0,1))=.5
 _Biome("Biome",Float)=0 _Region("Region",Float)=0 _Style("Illustration palette",Range(0,1))=0
 _RockTex("Painted limestone",2D)="white"{} _GroundTex("Painted dry earth",2D)="white"{} _ForestTex("Painted grass",2D)="white"{} _SandTex("Painted sand",2D)="white"{} _DetailStrength("Painted ground detail",Range(0,1))=0 }
 SubShader {
  Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Name "TerrainForward" Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
   TEXTURE2D(_GroundTex); SAMPLER(sampler_GroundTex);
   TEXTURE2D(_ForestTex); SAMPLER(sampler_ForestTex);
   TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
   CBUFFER_START(UnityPerMaterial) float _Biome,_Region,_Style,_DetailStrength;float4 _BaseColor; CBUFFER_END
   struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 paint:COLOR;};
   struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half fog:TEXCOORD2;float4 shadowCoord:TEXCOORD3;float4 paint:TEXCOORD4;};
   Varyings vert(Attributes i){Varyings o;VertexPositionInputs vp=GetVertexPositionInputs(i.positionOS.xyz);o.positionWS=vp.positionWS;o.positionCS=vp.positionCS;o.shadowCoord=GetShadowCoord(vp);o.normalWS=TransformObjectToWorldNormal(i.normalOS);o.paint=i.paint;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
   half4 frag(Varyings i):SV_Target {
    float3 p=i.positionWS;half3 n=normalize(i.normalWS);
    float wash=Noise(p.xz*.19)*.64+Noise(p.xz*.48+19)*.36;
    float stroke=Noise(float2(p.x*3.2+p.z*.8,p.z*7.7+p.y*.8));
    float patch=wash;float steep=smoothstep(.13,.62,1-n.y);
    float strata=Noise(float2(p.x*.44+p.z*.32,p.y*2.7+Noise(p.xz*.32)*1.5));
    float band=smoothstep(.36,.43,strata)*.55+smoothstep(.66,.73,strata)*.45;
    half3 earth=lerp(half3(.36,.25,.15),half3(.44,.32,.19),patch)*(.97+.065*stroke);
    half3 lawn=lerp(half3(.19,.31,.14),half3(.30,.39,.18),patch)*(.97+.065*stroke);
    half3 stone=lerp(half3(.32,.33,.32),half3(.52,.46,.37),band)*(.97+.065*stroke);
    float grass=(1-steep)*smoothstep(2.5,8.5,p.y)*.34;float beachMix=0;float cavernMix=0;
    if(_Region<.5){float court=1-smoothstep(0,2.8,max(abs(p.x)-9.0,abs(p.z-3.2)-14.3));
     grass=(1-steep)*saturate(.06+i.paint.g*.96)*smoothstep(.45,2.0,p.y);grass*=1-court;
    }
    if(_Region>3.5&&_Region<4.5)grass=max(grass,(.72+.12*wash)*(1-steep));
    if(_Region>1.5&&_Region<2.5)grass*=.18;
    half3 col=lerp(lerp(earth,lawn,grass),stone,steep);
    if(_Region>4.5&&_Region<5.5){cavernMix=1;half3 caveFloor=lerp(half3(.055,.058,.09),half3(.125,.12,.16),patch);half3 rocky=lerp(half3(.045,.054,.10),half3(.16,.14,.19),band);col=lerp(caveFloor,rocky,steep)*(.9+.16*stroke);}
    if(_Region<.5){beachMix=(1-smoothstep(-.5,1.3,p.y))*(1-steep*.55);col=lerp(col,half3(.63,.49,.30)*(.95+.07*stroke),beachMix);}
    if(_Region>.5&&_Region<1.5){float edge=-14.4+1.35*sin(p.x*.16)+.55*sin(p.x*.46);beachMix=(1-smoothstep(0,3.8,p.z-edge))*(1-steep*.6);col=lerp(col,half3(.66,.50,.29),beachMix);}
    if(_Region>2.5&&_Region<3.5){float edge=-14.3+2.4*sin(p.z*.15)+1.2*sin(p.z*.34);beachMix=(1-smoothstep(0,4.0,p.x-edge))*(1-steep*.6);col=lerp(col,half3(.62,.48,.28),beachMix);}
    if(_Region>6.5){
     float woodland=saturate(i.paint.g);float cavern=saturate(i.paint.r);float detail=saturate(i.paint.b);steep=max(steep*lerp(.30,1,detail),saturate(i.paint.a)*.74);float upland=smoothstep(.35,6.0,p.y);float naturalGrass=(1-steep)*saturate(.14+upland*.20+woodland*.76)*smoothstep(.15,1.8,p.y);grass=naturalGrass;cavernMix=cavern;
     half3 forestPigment=lerp(lawn,half3(.14,.28,.14),saturate(woodland*.66));col=lerp(lerp(earth,forestPigment,naturalGrass),stone,steep);
     half3 caveFloor=lerp(half3(.055,.058,.09),half3(.125,.12,.16),patch);half3 rocky=lerp(half3(.045,.054,.10),half3(.16,.14,.19),band);col=lerp(col,lerp(caveFloor,rocky,steep),cavern);
     beachMix=(1-smoothstep(-.7,1.15,p.y))*(1-steep*.55)*(1-cavern);col=lerp(col,half3(.60,.47,.29),beachMix);
    }
    // Genuine small painted mineral/vegetation texture, mixed by landform, not large unrelated pigment spots.
    if(_DetailStrength>.001){
     float earthDetail=SAMPLE_TEXTURE2D(_GroundTex,sampler_GroundTex,p.xz*.40).r;
     float grassDetail=SAMPLE_TEXTURE2D(_ForestTex,sampler_ForestTex,p.xz*.52).r;
     float sandDetail=SAMPLE_TEXTURE2D(_SandTex,sampler_SandTex,p.xz*.46).r;
     float3 nabs=abs(n);float3 weights=pow(max(nabs,.001),4);weights/=weights.x+weights.y+weights.z;
     float rockDetail=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,p.zy*float2(.33,.51)).r*weights.x+
                      SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,p.xz*.35).r*weights.y+
                      SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,p.xy*float2(.33,.51)).r*weights.z;
     float grain=lerp(lerp(earthDetail,grassDetail,saturate(grass)),rockDetail,saturate(steep+cavernMix*.8));
     grain=lerp(grain,sandDetail,saturate(beachMix));col*=lerp(1,lerp(.76,1.18,grain),_DetailStrength);
    }
    Light l=GetMainLight(TransformWorldToShadowCoord(p));half ndl=saturate(dot(n,l.direction))*l.shadowAttenuation;
    half tone0=smoothstep(.18,.36,ndl),tone1=smoothstep(.66,.79,ndl);
    half3 cool=lerp(half3(.39,.48,.67),half3(.53,.58,.67),_Style);
    half3 tone=lerp(lerp(cool,half3(.81,.81,.76),tone0),half3(1.11,1.03,.86),tone1);
    half3 finalColor=col*tone;
    #if defined(_ADDITIONAL_LIGHTS)
    uint count=GetAdditionalLightsCount();for(uint j=0;j<count;j++){Light a=GetAdditionalLight(j,p);finalColor+=col*a.color*saturate(dot(n,a.direction))*(a.distanceAttenuation*a.shadowAttenuation)*.6;}
    #endif
    return half4(MixFog(finalColor,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}

