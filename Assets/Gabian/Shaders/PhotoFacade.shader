Shader "Gabian/PhotoFacade" {
 // Bâtiments reconstruits d'après photo (vieux-port-3d) : même éclairage que MarseilleFacade pour rester cohérent
 // avec les façades générées — lumière du jour uniforme (_GabianDay), soleil modulant de 0,70 à 1,22 selon
 // l'orientation, sans assombrissement complet à contre-jour.
 Properties { [MainColor] _BaseColor("Couleur",Color)=(1,1,1,1) [MainTexture] _BaseMap("Photo",2D)="white"{} _Smoothness("Lissage",Range(0,1))=.12 _Metallic("Métal",Range(0,1))=0 _Cull("Faces",Float)=0
  _Relief("Profondeur déduite de la photo (m)",Range(0,1))=.32 _ReliefNormal("Force du relief",Range(0,4))=1.6 }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float4 _BaseMap_ST;float4 _BaseMap_TexelSize;float _Smoothness,_Metallic,_Cull,_Relief,_ReliefNormal;
 CBUFFER_END
 ENDHLSL
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull [_Cull]
  Pass {Name "PhotoFacade" Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   float4 _GabianSunDirection;float _GabianDay;
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 positionCS:SV_POSITION;float3 normal:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;float3 world:TEXCOORD3;};
   V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 frag(V i,bool front:SV_IsFrontFace):SV_Target{
    float3 n=normalize(i.normal)*(front?1:-1);float3 sun=normalize(_GabianSunDirection.xyz);
    float sunUp=saturate(sun.y*5)*_GabianDay;
    // Relief déduit de la photo : hauteur = luminance lissée (embrasures sombres en creux, pierre claire en saillie).
    // Repère tangent tiré des dérivées écran (mètres par unité d'UV), parallaxe et normales en mètres, coupés au loin.
    float3 p1=ddx(i.world),p2=ddy(i.world);float2 u1=ddx(i.uv),u2=ddy(i.uv);float det=u1.x*u2.y-u1.y*u2.x;
    float3 view=normalize(GetCameraPositionWS()-i.world);float range=distance(GetCameraPositionWS(),i.world);float fade=saturate(1.6-range/90)*step(1e-12,abs(det));
    float2 uv=i.uv;float3 tangent=0,bitangent=0;
    if(fade>0){float sd=det<0?-1:1;tangent=(p1*u2.y-p2*u1.y)/det;bitangent=(p2*u1.x-p1*u2.x)/det;
     float lt=max(length(tangent),1e-3),lb=max(length(bitangent),1e-3);float3 tn=tangent/lt,bn=bitangent/lb;
     float3 l=float3(.3,.59,.11);float h=dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv,1.5).rgb,l);
     float vz=max(.35,abs(dot(view,n)));uv+=float2(dot(view,tn)/lt,dot(view,bn)/lb)/vz*(h-.55)*_Relief*fade;
     float2 e=_BaseMap_TexelSize.xy*2;float hx=dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv+float2(e.x,0),1.5).rgb,l)-dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv-float2(e.x,0),1.5).rgb,l);
     float hy=dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv+float2(0,e.y),1.5).rgb,l)-dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv-float2(0,e.y),1.5).rgb,l);
     float sx=_Relief/max(2*e.x*lt,1e-3),sy=_Relief/max(2*e.y*lb,1e-3);
     n=normalize(n-(hx*sx*tn+hy*sy*bn)*_ReliefNormal*fade*.5);}
    float direct=saturate(dot(n,sun));
    float3 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb*_BaseColor.rgb;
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
