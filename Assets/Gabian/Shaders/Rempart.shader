Shader "Gabian/Rempart" {
 // Relief sculpté des forts (vieux-port-3d/scripts/monuments.py, MNT LiDAR HD) : projection triplanaire. Dessus :
 // orthophoto (_BaseMap, carré de _Zone.z m depuis (_Zone.x, _Zone.y) en coordonnées monde) ; parois : pierre de
 // taille (_Pierre, un motif tous les _Echelle m), teintée ; même éclairage que Gabian/KitFacade.
 Properties { [MainTexture] _BaseMap("Orthophoto",2D)="grey"{} _Zone("Zone (x0, z0, taille, -)",Vector)=(0,0,256,0) _Pierre("Pierre",2D)="grey"{} _Echelle("Taille du motif (m)",Float)=4
  _Teinte("Teinte de la pierre",Color)=(1,1,1,1) _Cull("Faces",Float)=0 [MainColor] _BaseColor("Couleur",Color)=(1,1,1,1) }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST;float4 _Zone;float _Echelle,_Cull;float4 _Teinte;float4 _BaseColor;
 CBUFFER_END
 ENDHLSL
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull [_Cull]
  Pass {Name "Rempart" Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Pierre);SAMPLER(sampler_Pierre);
   float4 _GabianSunDirection;float _GabianDay;
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float fog:TEXCOORD2;};
   V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 frag(V i,bool front:SV_IsFrontFace):SV_Target{
    float3 n=normalize(i.normal)*(front?1:-1);
    float3 dessus=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,saturate((i.world.xz-_Zone.xy)/_Zone.z)).rgb;
    float2 uvx=i.world.zy/_Echelle,uvz=i.world.xy/_Echelle;float bx=abs(n.x)/(abs(n.x)+abs(n.z)+1e-4);
    float3 pierre=lerp(SAMPLE_TEXTURE2D(_Pierre,sampler_Pierre,uvz).rgb,SAMPLE_TEXTURE2D(_Pierre,sampler_Pierre,uvx).rgb,smoothstep(.3,.7,bx))*_Teinte.rgb;
    float haut=smoothstep(.55,.8,n.y);float3 color=lerp(pierre,dessus,haut)*_BaseColor.rgb;
    float3 sun=normalize(_GabianSunDirection.xyz);float sunUp=saturate(sun.y*5)*_GabianDay;float direct=saturate(dot(n,sun));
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
