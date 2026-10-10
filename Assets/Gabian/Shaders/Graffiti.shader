Shader "Gabian/Graffiti" {Properties{[MainColor]_BaseColor("Couleur",Color)=(.08,.3,.8,1)}SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}Pass{Tags{"LightMode"="UniversalForward"}Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1,-1
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _BaseColor;float _GabianDay;struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};V vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);o.uv=a.uv;return o;}half4 frag(V i):SV_Target{float r=length(i.uv-.5)*2;clip(.99-r);float n=frac(sin(dot(i.uv,float2(127.1,311.7)))*43758.5453);return half4(_BaseColor.rgb*lerp(.055,1,_GabianDay),saturate((1-r)*4)*(.65+.3*n));}
ENDHLSL
}}}
