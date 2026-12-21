Shader "Gabian/Seabed" {
 Properties {_BaseColor("Fond marin généré",Color)=(.09,.24,.28,1)}
 // Drawn first and without depth: the sea surface and the port swell cover it.
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-20"} Pass {Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "PortBasins.hlsl"
 struct A{float4 p:POSITION;};struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float fog:TEXCOORD1;};float4 _BaseColor;float _GabianDay;
 V vert(A i){V o;o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{clip(portCoverage(float2(i.w.x,-i.w.z))-.01);float grain=sin(i.w.x*.041+sin(i.w.z*.029)*2)*sin(i.w.z*.034)*.035;float3 c=(_BaseColor.rgb+grain)*lerp(.08,1,_GabianDay);return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 }}
}
