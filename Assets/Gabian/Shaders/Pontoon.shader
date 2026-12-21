Shader "Gabian/Pontoon" {
 Properties { _BaseColor("Bois",Color)=(1,1,1,1) }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};float _GabianDay;
 V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;o.p=TransformObjectToHClip(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{
  // Pontons flottants du Vieux-Port : caissons béton gris clair, joints entre éléments, rives plus claires, flancs sombres.
  float side=1-saturate(abs(normalize(i.n).y)*2-.6);float joint=smoothstep(.0,.04,frac(i.uv.y*60))*smoothstep(1,.96,frac(i.uv.y*60));
  float edge=step(i.uv.x,.07)+step(.93,i.uv.x);float grain=frac(sin(dot(floor(i.uv*float2(14,900)),float2(12.9898,78.233)))*43758.5)*.05;
  float3 c=lerp(float3(.20,.20,.19),float3(.38,.38,.36),edge)*(lerp(.72,1,joint)+grain);c=lerp(c,float3(.07,.075,.08),side);
  Light s=GetMainLight();c*=lerp(.07,.52,_GabianDay)+s.color*saturate(dot(normalize(i.n),s.direction))*.55;return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 }}
}
