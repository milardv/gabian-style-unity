Shader "Gabian/DeliveryBeacon" {
 Properties { _Color("Color",Color)=(1,0.65,0.12,1) }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
   struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
   CBUFFER_START(UnityPerMaterial)
   float4 _Color;
   CBUFFER_END
   Varyings vert(Attributes input) { Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.uv=input.uv;return o; }
   half4 frag(Varyings input):SV_Target {
    float radius=abs(input.uv.x*2-1);
    float halo=pow(saturate(1-radius),2);
    float core=pow(saturate(1-radius),16);
    float top=1-smoothstep(.85,1,input.uv.y);
    return half4(_Color.rgb*1.4+core*2,halo*top*.8);
   }
   ENDHLSL
  }
 }
}
