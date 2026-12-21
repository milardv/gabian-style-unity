Shader "Gabian/Mediterranee" {
 Properties {_BaseColor("Mer naturelle",Color)=(.07,.35,.43,1) _PortTexture("Texture de houle",2D)="gray"{} _WaterMask("Masque du port",2D)="white"{} _PortPatch("Surface de port",Float)=0 _OpenSea("Mer ouverte",Float)=0}
 // Draw the fallback sea before the opaque orthophotos, not over them.
 // Port patches keep depth writes off: loaded photos and real 3D boats remain visible.
 // The open sea writes a depth just in front of the far plane: everything real still
 // draws over it, but the sky dome, rendered after the opaques, no longer erases it.
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Geometry-10"} Pass {Tags {"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite [_OpenSea] Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "PortWaves.hlsl"
 #include "GabianSea.hlsl"
 TEXTURE2D(_WaterMask);SAMPLER(sampler_WaterMask);
 struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float fog:TEXCOORD1;float2 uv:TEXCOORD2;};float4 _BaseColor;float _PortPatch;
 V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.world.y+=_PortPatch*(.075+portWaveHeight(o.world.xz,_Time.y));o.positionCS=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.positionCS.z);o.uv=i.uv;return o;}
 half4 frag(V i,out float depth:SV_Depth):SV_Target{
 #if UNITY_REVERSED_Z
 depth=1e-6;
 #else
 depth=.999999;
 #endif
 if(_PortPatch>.5)clip(SAMPLE_TEXTURE2D(_WaterMask,sampler_WaterMask,i.uv).r-.5);
 float3 natural=gabianSea(i.world,_BaseColor.rgb);
 // The sea pattern is evaluated in world coordinates on both the open-water
 // mesh and every masked port patch: identical colour, scale and phase.
 return half4(MixFog(natural,i.fog),1);}

 ENDHLSL
 }}
}
