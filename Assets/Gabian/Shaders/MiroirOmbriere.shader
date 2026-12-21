Shader "Gabian/MiroirOmbriere" {
 // Sous-face en inox poli de l'ombrière du Vieux-Port : miroir horizontal. Pour chaque pixel, le rayon réfléchi est
 // prolongé jusqu'au sol (altitude _Zone.w) et le sol y est lu sur l'orthophoto du quai (_BaseMap, carré de _Zone.z m
 // depuis (_Zone.x, _Zone.y) en coordonnées monde Unity). Au-delà de la zone : façades et ciel du port, estompés.
 Properties { [MainTexture] _BaseMap("Sol vu d'en haut",2D)="grey"{} _Zone("Zone (x0, z0, taille, sol)",Vector)=(0,0,200,0) _Reflet("Pouvoir réfléchissant",Range(0,1))=.88 _Cull("Faces",Float)=0 [MainColor] _BaseColor("Couleur",Color)=(1,1,1,1) }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST;float4 _Zone;float _Reflet,_Cull;float4 _BaseColor;
 CBUFFER_END
 ENDHLSL
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull [_Cull]
  Pass {Name "Miroir" Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);float _GabianDay;
   struct A{float4 positionOS:POSITION;};
   struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float fog:TEXCOORD1;};
   V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 frag(V i):SV_Target{
    float3 cam=GetCameraPositionWS();float H=i.world.y,e=cam.y,g0=_Zone.w;
    float3 c;
    if(e<H-.05){
     // Spectateur réfléchi à 2H - e ; le rayon passant par le pixel atteint le sol à cette distance horizontale.
     float k=(2*H-e-g0)/max(H-e,.05);float2 g=cam.xz+(i.world.xz-cam.xz)*k;
     float2 uv=(g-_Zone.xy)/_Zone.z;float dans=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
     float3 sol=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,saturate(uv),0).rgb;
     float loin=saturate(length(g-cam.xz)/260);float3 horizon=lerp(float3(.62,.55,.45),float3(.55,.68,.85),loin);
     c=lerp(horizon,sol,dans*(1-loin*.6));
    } else c=float3(.55,.57,.6);
    c*=_Reflet*_BaseColor.rgb;
    float3 irradiance=lerp(float3(.035,.05,.085),float3(1,1,1),_GabianDay);
    return half4(MixFog(c*irradiance,i.fog),1);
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
