Shader "Gabian/KitFacade" {
 // Façades modulaires du quartier (vieux-port-3d/scripts/kit_facade.py) : couleur par sommet, même éclairage que
 // MarseilleFacade et PhotoFacade (jour uniforme, soleil de 0,70 à 1,22) ; le relief est dans la géométrie.
 Properties { [MainColor] _BaseColor("Couleur",Color)=(1,1,1,1) _Smoothness("Lissage",Range(0,1))=.12 _Metallic("Métal",Range(0,1))=0 _Cull("Faces",Float)=0 }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float _Smoothness,_Metallic,_Cull;
 CBUFFER_END
 ENDHLSL
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull [_Cull]
  Pass {Name "KitFacade" Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   float4 _GabianSunDirection;float _GabianDay;
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 positionCS:SV_POSITION;float3 normal:TEXCOORD0;float4 color:TEXCOORD1;float fog:TEXCOORD2;};
   V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.normal=TransformObjectToWorldNormal(i.normalOS);o.color=i.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 frag(V i,bool front:SV_IsFrontFace):SV_Target{
    float3 n=normalize(i.normal)*(front?1:-1);float3 sun=normalize(_GabianSunDirection.xyz);
    float sunUp=saturate(sun.y*5)*_GabianDay;float direct=saturate(dot(n,sun));
    // Faces horizontales tournées vers le bas (sous-faces de balcons, de corniches) un peu plus sombres.
    // Couleurs de sommet en sRVB (teintes relevées sur les photos) : conversion en linéaire avant éclairage.
    float3 color=pow(max(i.color.rgb,1e-4),2.2)*_BaseColor.rgb*lerp(1,.72,saturate(-n.y));
    color*=lerp(1,.70+.52*direct,sunUp);
    float3 irradiance=lerp(float3(.035,.05,.085),float3(1,1,1),_GabianDay);
    return half4(MixFog(color*irradiance,i.fog),1);
   }
   ENDHLSL
  }
  Pass {Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma vertex ShadowPassVertex
   #pragma fragment ShadowPassFragment
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
   ENDHLSL
  }
  Pass {Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma vertex depthVert
   #pragma fragment depthFrag
   struct DA{float4 p:POSITION;};float4 depthVert(DA i):SV_POSITION{return TransformObjectToHClip(i.p.xyz);}half depthFrag():SV_Target{return 0;}
   ENDHLSL
  }
 }
}
