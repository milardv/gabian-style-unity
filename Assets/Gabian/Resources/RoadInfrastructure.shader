Shader "Gabian/RoadInfrastructure" {
Properties {[MainTexture]_MainTex("Texture",2D)="white"{} [MainColor]_BaseColor("Couleur",Color)=(1,1,1,1) _Tunnel("Tunnel",Float)=0}
SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {Tags {"LightMode"="UniversalForward"} Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);float4 _BaseColor;float _Tunnel,_GabianDay,_GabianTunnelSpeed;float4 _GabianHeadPosition,_GabianHeadDirection,_GabianTunnelDirection;
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
V vert(A a){V o;o.world=TransformObjectToWorld(a.p.xyz);o.uv=a.uv;o.p=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.p.z);return o;}
half4 frag(V i):SV_Target{float3 color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.world.xz).rgb*_BaseColor.rgb;if(_Tunnel>4.5){float stripe=step(.5,frac(i.uv.x*16+i.uv.y*.25));return half4(lerp(float3(.9,.95,1),float3(1,.04,.1),stripe),1);}if(_Tunnel>3.5){float2 cell=i.uv/float2(4,6),edge=min(frac(cell),1-frac(cell));float grid=max(1-smoothstep(.015,.055,edge.x),1-smoothstep(.015,.055,edge.y));float center=1-smoothstep(.035,.085,abs(i.uv.x));float3 base=float3(.008,.015,.045)+color*.06;float3 blue=float3(.035,.34,.85)*grid*1.8;float3 magenta=float3(.95,.025,.48)*center*.8;return half4(base+blue+magenta,1);}if(_Tunnel>2.5){float along=dot(i.world.xz,_GabianTunnelDirection.xz);float pulse=frac(along*.075-_Time.y*(.5+_GabianTunnelSpeed*.11));float glow=1-smoothstep(.05,.34,abs(pulse-.5));return half4(color*(.7+glow*1.35),1);}if(_Tunnel>1.5){float along=dot(i.world.xz,_GabianTunnelDirection.xz);float pulse=frac(along*.075-_Time.y*(.5+_GabianTunnelSpeed*.11));float glow=1-smoothstep(.05,.34,abs(pulse-.5));return half4(color*(1.1+glow*1.5),1);}float light=_Tunnel>.5?.22:lerp(.07,1,_GabianDay);float3 delta=i.world-_GabianHeadPosition.xyz;float distance=length(delta);float beam=smoothstep(.86,.98,dot(delta/max(.001,distance),_GabianHeadDirection.xyz))*saturate(1-distance/65)*_GabianHeadPosition.w;return half4(MixFog(color*(light+beam*1.9),i.fog),1);}
ENDHLSL
}}}
