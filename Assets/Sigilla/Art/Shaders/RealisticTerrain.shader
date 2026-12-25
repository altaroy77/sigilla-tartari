Shader "Sigilla/Realistic Terrain" {
 Properties {
  _BaseMap("Base",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _Cutoff("Cutoff",Range(0,1))=.5
  _Region("Landscape region",Float)=0 _GeoBiome("Geographic vegetation material",Range(0,1))=0 _GeoNativeDetail("Native landscape detail",Range(0,1))=0
  _Earth("Dry ground",2D)="white"{} _EarthN("Ground normal",2D)="bump"{} _EarthR("Ground roughness",2D)="white"{}
  _Grass("Sparse grass",2D)="white"{} _GrassN("Grass normal",2D)="bump"{} _GrassR("Grass roughness",2D)="white"{}
  _Rock("Rock",2D)="white"{} _RockN("Rock normal",2D)="bump"{} _RockR("Rock roughness",2D)="white"{}
  _Sand("Sand",2D)="white"{} _SandN("Sand normal",2D)="bump"{} _SandR("Sand roughness",2D)="white"{}
  _NormalStrength("Normal strength",Range(0,2))=.8 _TrailStrength("Worn earth trail",Range(0,1))=0 _SiteTrail("Site terrain trail",Range(0,1))=0 _SiteTrailEnds("Native-scale trail endpoints XZ",Vector)=(0,0,0,0) _SiteTrailWidth("Native-scale trail width",Float)=3.2 _SiteRoadMap("Native-scale urban roads",2D)="black"{} _SiteRoadRect("Road map local bounds",Vector)=(-1500,-1500,3000,3000) _SiteRoadMapStrength("Urban road mask",Range(0,1))=0
 }
 SubShader {
 Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Name "ForwardLit" Tags{"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
 TEXTURE2D(_Earth); SAMPLER(sampler_Earth); TEXTURE2D(_SiteRoadMap);SAMPLER(sampler_SiteRoadMap);
 TEXTURE2D(_EarthN);TEXTURE2D(_EarthR);TEXTURE2D(_Grass);TEXTURE2D(_GrassN);TEXTURE2D(_GrassR);
 TEXTURE2D(_Rock);TEXTURE2D(_RockN);TEXTURE2D(_RockR);TEXTURE2D(_Sand);TEXTURE2D(_SandN);TEXTURE2D(_SandR);
 CBUFFER_START(UnityPerMaterial) float _GeoNativeDetail,_GeoBiome,_Region,_NormalStrength,_TrailStrength,_SiteTrail,_SiteTrailWidth,_SiteRoadMapStrength;float4 _BaseColor,_SiteTrailEnds,_SiteRoadRect; CBUFFER_END
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
 struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;float4 col:TEXCOORD2;half fog:TEXCOORD3;float3 local:TEXCOORD4;};
 V vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.p.xyz);o.p=p.positionCS;o.world=p.positionWS;o.n=TransformObjectToWorldNormal(v.n);o.col=v.c;o.local=v.p.xyz;o.fog=ComputeFogFactor(o.p.z);return o;}
 half3 RockMix(float3 p,float3 w){return SAMPLE_TEXTURE2D(_Rock,sampler_Earth,p.zy*.28).rgb*w.x+SAMPLE_TEXTURE2D(_Rock,sampler_Earth,p.xz*.28).rgb*w.y+SAMPLE_TEXTURE2D(_Rock,sampler_Earth,p.xy*.28).rgb*w.z;}
 half RockRough(float3 p,float3 w){return SAMPLE_TEXTURE2D(_RockR,sampler_Earth,p.zy*.28).r*w.x+SAMPLE_TEXTURE2D(_RockR,sampler_Earth,p.xz*.28).r*w.y+SAMPLE_TEXTURE2D(_RockR,sampler_Earth,p.xy*.28).r*w.z;}
 half3 RockPerturb(float3 p,float3 w){half3 a=UnpackNormalScale(SAMPLE_TEXTURE2D(_RockN,sampler_Earth,p.zy*.28),_NormalStrength);half3 b=UnpackNormalScale(SAMPLE_TEXTURE2D(_RockN,sampler_Earth,p.xz*.28),_NormalStrength);half3 c=UnpackNormalScale(SAMPLE_TEXTURE2D(_RockN,sampler_Earth,p.xy*.28),_NormalStrength);return half3(0,a.y,a.x)*w.x+half3(b.x,0,b.y)*w.y+half3(c.x,c.y,0)*w.z;}
 float H21(float2 p){p=frac(p*float2(.1031,.1030));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}
 float N21(float2 p){float2 i=floor(p),u=frac(p);u=u*u*(3-2*u);return lerp(lerp(H21(i),H21(i+float2(1,0)),u.x),lerp(H21(i+float2(0,1)),H21(i+1),u.x),u.y);}
 half4 frag(V i):SV_Target{
  float3 p=i.world;half3 geom=normalize(i.n);float steep=smoothstep(.10,.52,1-geom.y);float grass=(1-steep)*saturate(.07+i.col.g*.92);float beach=(1-smoothstep(-.7,1.35,p.y))*(1-steep*.55);float cave=0;float geoForest=0;float geoConifer=0;
  if(_Region>6.5){steep=max(steep,saturate(i.col.a)*.70);grass=(1-steep)*saturate(.13+i.col.g*.89)*smoothstep(.15,1.8,p.y);cave=saturate(i.col.r);beach*=1-cave;}
  if(_GeoBiome>.5){geoForest=saturate(i.col.r);geoConifer=saturate(i.col.b);cave=0;steep=max(steep,saturate(i.col.a)*.82);grass=saturate(max(i.col.g,geoForest*.90))*(1-steep*.7);}
  float macro=N21(p.xz*.071)*.60+N21(p.xz*.18+float2(12,19))*.26+N21(p.xz*.58)*.14;
  float stratum=N21(float2(p.x*.095+p.z*.035,p.y*.52+p.x*.018))*0.68+N21(p.xz*.26)*.32;
  if(_Region<.5){steep=smoothstep(.075,.35,1-geom.y);float exposed=smoothstep(.35,.76,macro)*.43;steep=max(steep,exposed*(1-i.col.g*.73)*smoothstep(1,4,p.y));grass=(1-steep)*saturate(i.col.g*(.64+macro*1.25));}
  if(_Region>1.5&&_Region<2.5){steep=1;grass=0;beach=0;}
  float3 w=pow(max(abs(geom),.001),4);w/=w.x+w.y+w.z;
  float2 uvE=p.xz*.43,uvG=p.xz*.53,uvS=p.xz*.46;
  half3 earth=SAMPLE_TEXTURE2D(_Earth,sampler_Earth,uvE).rgb;half3 meadow=SAMPLE_TEXTURE2D(_Grass,sampler_Earth,uvG).rgb;half3 sand=SAMPLE_TEXTURE2D(_Sand,sampler_Earth,uvS).rgb;
  half3 rock=RockMix(p,w);
  // Fade tiled high-frequency albedo into the corresponding physical pigment at map-view distance.
  float detail=1-smoothstep(78,180,distance(p,_WorldSpaceCameraPos));if(_Region<2.5)detail=lerp(.24,1,1-smoothstep(90,310,distance(p,_WorldSpaceCameraPos)));
  earth=lerp(half3(.313,.183,.084),earth,detail);
  half3 distanceMeadow=_Region>6.5?lerp(half3(.16,.14,.065),half3(.09,.18,.075),saturate(i.col.g)):half3(.16,.14,.065);meadow=lerp(distanceMeadow,meadow*half3(.88,1.13,.91),detail);
  rock=lerp(half3(.438,.296,.201),rock,detail)*half3(.94,1.04,1.12);
  sand=lerp(half3(.227,.174,.110),sand,detail);
  if(_Region<2.5){earth*=lerp(half3(.63,.62,.56),half3(1.09,1.08,1.06),macro);rock*=lerp(half3(.70,.71,.72),half3(1.17,1.15,1.11),stratum);meadow*=lerp(.68,1.12,macro);}
  if(_Region>6.5){earth*=lerp(half3(.76,.76,.72),half3(1.11,1.08,1.03),macro);rock*=lerp(half3(.78,.79,.80),half3(1.19,1.13,1.07),stratum);meadow*=lerp(.78,1.12,macro);}
  float2 ta=_SiteTrailEnds.xy,tb=_SiteTrailEnds.zw,td=tb-ta;float tt=saturate(dot(i.local.xz-ta,td)/max(dot(td,td),.0001));float siteTrail=(1-smoothstep(_SiteTrailWidth*.32,_SiteTrailWidth*.5,length(i.local.xz-(ta+td*tt))))*_SiteTrail;float2 ru=(i.local.xz-_SiteRoadRect.xy)/_SiteRoadRect.zw;float urbanRoad=0;if(_SiteRoadMapStrength>.001&&min(ru.x,ru.y)>=0&&max(ru.x,ru.y)<=1)urbanRoad=SAMPLE_TEXTURE2D(_SiteRoadMap,sampler_SiteRoadMap,ru).r*_SiteRoadMapStrength;float trail=max(max(saturate(_TrailStrength*i.col.b),siteTrail),urbanRoad)*lerp(.65,1,macro);grass*=1-trail*.94;steep*=1-trail*.46;earth*=lerp(half3(1,1,1),half3(.84,.80,.76),trail);
  half3 albedo=lerp(lerp(earth,meadow,grass),rock,steep);
  if(_GeoBiome>.5){
   // Forest canopy is a terrain pigment at national overview scale, not a fictional tree model or ancient observation.
   half3 oak=half3(.115,.19,.075),fir=half3(.055,.105,.065),wooded=lerp(oak,fir,geoConifer);
   float tone=lerp(.83,1.15,macro);half3 ground=lerp(half3(.36,.245,.125),half3(.18,.24,.082),i.col.g)*tone;
   half3 forest=wooded*lerp(.78,1.25,macro);geoForest*=1-trail;ground=lerp(ground,half3(.33,.255,.16),trail);half3 bare=lerp(half3(.44,.35,.245),half3(.44,.43,.38),i.col.a);
   half3 eco=lerp(lerp(ground,forest,geoForest),bare,steep);albedo=lerp(eco,albedo,detail*lerp(.2,.9,_GeoNativeDetail));
  }albedo=lerp(albedo,sand,beach);albedo=lerp(albedo,rock*half3(.33,.37,.45),cave*.88);
  half re=SAMPLE_TEXTURE2D(_EarthR,sampler_Earth,uvE).r,rg=SAMPLE_TEXTURE2D(_GrassR,sampler_Earth,uvG).r,rs=SAMPLE_TEXTURE2D(_SandR,sampler_Earth,uvS).r;
  half rough=lerp(lerp(re,rg,grass),RockRough(p,w),steep);rough=lerp(rough,rs,beach);
  half3 ne=UnpackNormalScale(SAMPLE_TEXTURE2D(_EarthN,sampler_Earth,uvE),_NormalStrength),ng=UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassN,sampler_Earth,uvG),_NormalStrength),ns=UnpackNormalScale(SAMPLE_TEXTURE2D(_SandN,sampler_Earth,uvS),_NormalStrength);
  half2 perturb=lerp(ne.xy,ng.xy,grass);half3 dw=lerp(half3(perturb.x,0,perturb.y),RockPerturb(p,w),steep);dw=lerp(dw,half3(ns.x,0,ns.y),beach);
  half3 n=normalize(geom+(dw-geom*dot(geom,dw))*.64*detail);
  SurfaceData surface=(SurfaceData)0;surface.albedo=albedo*_BaseColor.rgb;surface.metallic=0;surface.specular=half3(.04,.04,.04);surface.smoothness=saturate(1-rough)*.65;surface.occlusion=_Region<2.5?lerp(.76,1,macro):1;surface.alpha=1;surface.normalTS=half3(0,0,1);
  InputData data=(InputData)0;data.positionWS=p;data.normalWS=n;data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(p);data.shadowCoord=TransformWorldToShadowCoord(p);data.fogCoord=i.fog;data.vertexLighting=VertexLighting(p,n);data.bakedGI=SampleSH(n);data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);data.shadowMask=half4(1,1,1,1);
  half4 col=UniversalFragmentPBR(data,surface);col.rgb=MixFog(col.rgb,i.fog);return col;
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
