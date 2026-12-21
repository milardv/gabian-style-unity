Shader "Gabian/DeckCrowd" {
 Properties {_BaseColor("Couleur",Color)=(1,1,1,1)}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;float4 c:TEXCOORD1;float fog:TEXCOORD2;};float _GabianDay;
 V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;o.p=TransformObjectToHClip(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.c=i.c;o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{Light s=GetMainLight();float3 c=i.c.rgb*(lerp(.08,.58,_GabianDay)+s.color*saturate(dot(normalize(i.n),s.direction))*.48);return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 }}
}
