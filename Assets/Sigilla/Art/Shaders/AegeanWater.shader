Shader "Sigilla/Aegean Water"
{
 Properties { _BaseColor("Deep pigment",Color)=(.025,.18,.23,1) _ShallowColor("Shallow pigment",Color)=(.09,.49,.48,1) _DepthMap("Shoreline depth",2D)="white"{} _MapRect("World extents",Vector)=(-70,-50,140,130) _WaveHeight("Swell amplitude",Range(0,.3))=.12 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Tags{"LightMode"="UniversalForward"} Cull Back
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
   CBUFFER_START(UnityPerMaterial) float4 _MapRect; half4 _BaseColor;half4 _ShallowColor;float _WaveHeight;CBUFFER_END
   struct A{float4 pos:POSITION;};struct V{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;};
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
   float wave(float2 p,float t){return sin(p.x*.33+p.y*.23+t*.85)*.56+sin(p.x*.64-p.y*.48+t*1.25)*.29+sin(-p.x*.15+p.y*.89+t*1.05)*.15;}
   V vert(A i){V o;o.wp=TransformObjectToWorld(i.pos.xyz);o.wp.y+=wave(o.wp.xz,_Time.y)*_WaveHeight;o.pos=TransformWorldToHClip(o.wp);return o;}
   half4 frag(V i):SV_Target{
    float2 p=i.wp.xz;float t=_Time.y;float2 uv=(p-_MapRect.xy)/_MapRect.zw;float depth=6;
    if(min(uv.x,uv.y)>=0&&max(uv.x,uv.y)<=1)depth=6*SAMPLE_TEXTURE2D(_DepthMap,sampler_DepthMap,uv).r;
    float swell=wave(p,t);float wash=N(p*.09+float2(t*.012,0))*.68+N(p*.26-float2(t*.025,t*.014))*.32;
    half3 col=lerp(_ShallowColor.rgb,_BaseColor.rgb,smoothstep(.15,4.7,depth));
    col*=.83+.25*smoothstep(.28,.65,wash)+swell*.11;
    // Short, curved, imperfect painted wave crests rather than a repeating grid.
    float ridges=sin(dot(p,float2(.96,-1.55))+N(p*.32)*3.2+t*1.15);
    float streak=smoothstep(.86,.99,ridges)*smoothstep(.48,.8,N(p*.37+float2(t*.028,2)));float crest=streak*(.12+.18*smoothstep(.15,.55,swell));
    col=lerp(col,half3(.63,.86,.84),crest);
    float roll=depth+.14*sin(t*1.2+N(p*.4)*4.0);float foam=(1-smoothstep(.10,.51,roll))*smoothstep(-.06,.07,roll);
    float wisps=(1-smoothstep(.045,.15,abs(roll-.68)))*smoothstep(.34,.66,N(p*.63+t*.02));
    col=lerp(col,half3(.72,.89,.81),saturate(foam*.83+wisps*.37));
    return half4(col,1);
   }
   ENDHLSL
  }
 }
}
