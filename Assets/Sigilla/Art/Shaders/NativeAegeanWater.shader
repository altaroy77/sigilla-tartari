Shader "Sigilla/Native Aegean Water" {
 Properties { _BaseColor("Deep Mediterranean blue",Color)=(.014,.078,.125,1) _ShallowColor("Coastal blue green",Color)=(.055,.165,.185,1) _DepthMap("Coastal depth reference",2D)="white"{} _MapRect("World extents",Vector)=(0,0,1,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Pass { Tags { "LightMode"="UniversalForward" } Cull Back
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
 CBUFFER_START(UnityPerMaterial) float4 _MapRect; half4 _BaseColor,_ShallowColor; CBUFFER_END
 struct A { float4 position:POSITION; }; struct V { float4 position:SV_POSITION; float3 wp:TEXCOORD0; };
 V vert(A v) { V o;o.wp=TransformObjectToWorld(v.position.xyz);o.position=TransformWorldToHClip(o.wp);return o; }
 float Hash(float2 p){p=frac(p*float2(.1031,.1030));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}
 float N(float2 p){float2 i=floor(p),u=frac(p);u=u*u*u*(u*(u*6-15)+10);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),u.x),lerp(Hash(i+float2(0,1)),Hash(i+1),u.x),u.y);}
 float Height(float2 p,float t){float2 a=float2(p.x*.62+p.y*.19,-p.x*.15+p.y*.73);return .10*N(a*.095+float2(t*.06,-t*.04))+.045*N(a*.34+float2(-t*.11,t*.085))+.012*N(a*.92+float2(t*.24,t*.12));}
 half4 frag(V i):SV_Target { float2 p=i.wp.xz;float t=_Time.y;float fade=1-smoothstep(150,900,distance(i.wp,_WorldSpaceCameraPos));float h=Height(p,t),a=Height(p+float2(.2,0),t),b=Height(p+float2(0,.2),t);float3 n=normalize(float3((h-a)*5*fade,1,(h-b)*5*fade));float3 view=GetWorldSpaceNormalizeViewDir(i.wp);half depth=SAMPLE_TEXTURE2D(_DepthMap,sampler_DepthMap,saturate((p-_MapRect.xy)/_MapRect.zw)).r;half3 water=lerp(_ShallowColor.rgb,_BaseColor.rgb,smoothstep(.02,.85,depth));float fresnel=.025+.975*pow(1-saturate(dot(view,n)),5);half3 sky=half3(.23,.36,.48);float macro=N(p*.014+float2(t*.015,-t*.01));half3 col=lerp(water*(.92+.13*macro),sky,fresnel*.64);Light sun=GetMainLight();float3 halfdir=normalize(sun.direction+view);float highlight=pow(saturate(dot(n,halfdir)),96)*.14*fade;col+=sun.color*highlight;return half4(col,1); }
 ENDHLSL
 } }
}
