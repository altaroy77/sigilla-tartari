Shader "Sigilla/Painted Character"{
 Properties{_BaseMap("Painted pattern",2D)="white"{} _BaseColor("Pigment",Color)=(.75,.65,.5,1) _Cutoff("Cutoff",Range(0,1))=.5 _MapWeight("Pattern strength",Range(0,1))=0 _MaterialKind("Pigment type",Float)=0 _Brush("Paint stroke",Range(0,1))=.2 _Style("Illustration palette",Range(0,1))=0 _EmissionColor("Emissive pigment",Color)=(0,0,0,0) _InkWidth("Illustrated contour width",Range(0,.08))=.018 _InkColor("Illustrated contour pigment",Color)=(.14,.12,.17,1)}
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{Name "InkContour" Tags{"LightMode"="SRPDefaultUnlit"} Cull Front ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial) float _InkWidth;float4 _InkColor;CBUFFER_END
   struct A{float4 p:POSITION;float3 n:NORMAL;};struct V{float4 p:SV_POSITION;};
   V vert(A v){V o;float3 w=TransformObjectToWorld(v.p.xyz);w+=normalize(TransformObjectToWorldNormal(v.n))*_InkWidth;o.p=TransformWorldToHClip(w);return o;}
   half4 frag(V i):SV_Target{return half4(_InkColor.rgb,1);}
   ENDHLSL
  }
  UsePass "Sigilla/Painted Surface/PaintedForward"
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
