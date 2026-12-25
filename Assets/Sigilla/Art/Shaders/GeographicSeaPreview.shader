Shader "Sigilla/Geographic Sea Preview" {
 Properties { _BaseColor("Deep sea",Color)=(.025,.12,.19,1) _ShallowColor("Shallows",Color)=(.10,.32,.32,1) _DepthMap("Bathymetry",2D)="white"{} _MapRect("World extents",Vector)=(0,0,1,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Pass { Tags { "LightMode"="UniversalForward" } Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
 CBUFFER_START(UnityPerMaterial) float4 _MapRect; half4 _BaseColor,_ShallowColor; CBUFFER_END
 struct A { float4 position:POSITION; }; struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
 V vert(A v) { V o;float3 w=TransformObjectToWorld(v.position.xyz);o.position=TransformWorldToHClip(w);o.uv=(w.xz-_MapRect.xy)/_MapRect.zw;return o; }
 half4 frag(V i):SV_Target { half d=SAMPLE_TEXTURE2D(_DepthMap,sampler_DepthMap,saturate(i.uv)).r;return half4(lerp(_ShallowColor.rgb,_BaseColor.rgb,smoothstep(.03,.85,d)),1); }
 ENDHLSL
 } }
}
