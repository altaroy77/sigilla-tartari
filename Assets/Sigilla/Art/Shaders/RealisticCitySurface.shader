Shader "Sigilla/Realistic City Surface" {
 Properties { _BaseMap("Albedo",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _BumpMap("Normal",2D)="bump"{} _BumpScale("Normal strength",Range(0,2))=.8 _Smoothness("Smoothness",Range(0,1))=.15 _Metallic("Metallic",Range(0,1))=0 _Cutoff("Cutoff",Range(0,1))=.5 }
 SubShader {
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {Name "ForwardLit" Tags{"LightMode"="UniversalForward"} 
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
 CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST,_BumpMap_ST,_BaseColor;float _BumpScale,_Smoothness,_Metallic;CBUFFER_END
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float3 t:TEXCOORD2;float3 b:TEXCOORD3;float2 uv:TEXCOORD4;half4 color:TEXCOORD5;half fog:TEXCOORD6;};
 V vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.p.xyz);VertexNormalInputs n=GetVertexNormalInputs(v.n,v.t);o.p=p.positionCS;o.world=p.positionWS;o.n=n.normalWS;o.t=n.tangentWS;o.b=n.bitangentWS;o.uv=v.uv;o.color=v.color;o.fog=ComputeFogFactor(o.p.z);return o;}
 float hash21(float2 p){p=frac(p*float2(.1031,.1030));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}float noise21(float2 p){float2 k=floor(p),u=frac(p);u=u*u*(3-2*u);return lerp(lerp(hash21(k),hash21(k+float2(1,0)),u.x),lerp(hash21(k+float2(0,1)),hash21(k+1),u.x),u.y);}
 half4 frag(V i):SV_Target{
  half3 geom=normalize(i.n);half3 norm=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,TRANSFORM_TEX(i.uv,_BumpMap)),_BumpScale);
  half3 n=normalize(i.t*norm.x+i.b*norm.y+geom*norm.z);
  half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(i.uv,_BaseMap)).rgb*_BaseColor.rgb*i.color.rgb;
  float weather=noise21(i.world.xz*.08+i.world.y*.035)*.6+noise21(i.world.xz*.35+i.world.y*.16)*.4;albedo*=lerp(half3(.81,.81,.76),half3(1.13,1.10,1.06),weather);SurfaceData s=(SurfaceData)0;s.albedo=albedo;s.metallic=_Metallic;s.specular=.04;s.smoothness=_Smoothness;s.occlusion=1;s.alpha=1;s.normalTS=half3(0,0,1);
  InputData d=(InputData)0;d.positionWS=i.world;d.normalWS=n;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);d.shadowCoord=TransformWorldToShadowCoord(i.world);d.fogCoord=i.fog;d.vertexLighting=VertexLighting(i.world,n);d.bakedGI=SampleSH(n);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);d.shadowMask=half4(1,1,1,1);
  half4 col=UniversalFragmentPBR(d,s);col.rgb=MixFog(col.rgb,i.fog);return col;
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
