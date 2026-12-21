Shader "Gabian/SkidMarks" {
SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass {Tags {"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1,-1
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A {float4 p:POSITION;float2 uv:TEXCOORD0;float2 stamp:TEXCOORD1;float4 color:COLOR;};
struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 stamp:TEXCOORD1;float4 color:COLOR;};
V vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);o.uv=a.uv;o.stamp=a.stamp;o.color=a.color;return o;}
half4 frag(V i):SV_Target {float edge=smoothstep(0,.18,i.uv.x)*smoothstep(1,.82,i.uv.x);float grain=.75+.25*sin(i.uv.y*82+i.uv.x*51);float age=saturate(1-(_Time.y-i.stamp.x)/90);return half4(.045,.04,.035,edge*grain*age*i.color.a);}
ENDHLSL
}}}
