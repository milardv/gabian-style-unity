Shader "Gabian/StreetGlow" {
 Properties { [MainColor] _Color("Lumière",Color)=(1,.65,.2,1) _Billboard("Halo aérien",Float)=0 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Pass {
  Blend SrcAlpha One
  ZWrite Off
  Cull Off
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
  CBUFFER_START(UnityPerMaterial)
  float4 _Color;float _Billboard;
  CBUFFER_END
  float _GabianNight;
  V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;float3 p=TransformObjectToWorld(i.positionOS.xyz);
   if(_Billboard>.5){float3 center=TransformObjectToWorld(float3(0,0,0));float size=max(.8,distance(center,_WorldSpaceCameraPos)*.0025);p=center+(UNITY_MATRIX_I_V._m00_m10_m20*i.positionOS.x+UNITY_MATRIX_I_V._m01_m11_m21*i.positionOS.y)*size;}
   o.positionCS=TransformWorldToHClip(p);o.uv=i.uv;return o;}
  half4 frag(V i):SV_Target{float radius=length(i.uv*2-1);float alpha=pow(saturate(1-radius),_Billboard>.5?2:.85);float core=pow(saturate(1-radius),12);return half4(_Color.rgb*(1+core*3),alpha*_GabianNight);}
  ENDHLSL
 }}
}
