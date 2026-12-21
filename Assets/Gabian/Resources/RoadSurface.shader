Shader "Gabian/RoadSurface" {
Properties {[MainTexture]_MainTex("Couleur (A = rugosité)",2D)="white"{} [MainColor]_BaseColor("Couleur",Color)=(1,1,1,1) [NoScaleOffset]_NormalMap("Relief",2D)="bump"{} _Tile("Taille du motif (m)",Float)=1 _Relief("Force du relief",Range(0,3))=0 _Reflets("Reflets du soleil",Range(0,2))=0}
SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {Tags {"LightMode"="UniversalForward"} Cull Off Offset -1,-1
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);float4 _BaseColor;float _Tile,_Relief,_Reflets;float _GabianDay;float4 _GabianHeadPosition,_GabianHeadDirection,_GabianSunDirection,_GabianSunColor;
struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;float3 world:TEXCOORD3;};
V vert(A a){V o;o.world=TransformObjectToWorld(a.p.xyz);o.p=TransformObjectToHClip(a.p.xyz);o.n=TransformObjectToWorldNormal(a.n);o.uv=TransformObjectToWorld(a.p.xyz).xz;o.fog=ComputeFogFactor(o.p.z);return o;}
half4 frag(V i):SV_Target{
 float3 face=normalize(i.n);
 // Bordures verticales : la texture suit la hauteur au lieu de s'étirer.
 float2 uv=(abs(face.y)>.5?i.uv:float2(i.world.x+i.world.z,i.world.y))/max(.01,_Tile);half4 base=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);float3 albedo=base.rgb*_BaseColor.rgb;float3 color=albedo;
 if(_Relief+_Reflets>0){
  // La texture est plaquée sur le plan XZ du monde : X = tangente, Z = bitangente.
  float3 bump=SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv).xyz*2-1;float3 flat=face*(face.y<0?-1:1);
  float3 normal=flat.y>.5?normalize(float3(bump.x*_Relief,max(.05,bump.z),bump.y*_Relief)):flat;
  float3 sun=normalize(_GabianSunDirection.xyz);float up=saturate(sun.y*5);
  // Le relief module l'éclairage autour de celui d'un sol plat : la teinte moyenne reste celle de la photo.
  float shade=(.45+.55*saturate(dot(normal,sun)))/(.45+.55*saturate(sun.y));color*=lerp(1,clamp(shade,.55,1.5),saturate(_Relief)*_GabianDay*up);
  float3 view=normalize(_WorldSpaceCameraPos-i.world);float gloss=1-base.a;
  float glint=pow(saturate(dot(normal,normalize(sun+view))),lerp(14,110,gloss))*(.05+.6*gloss);
  color+=_GabianSunColor.rgb*glint*_Reflets*_GabianDay*up*.35;
 }
 color*=lerp(float3(.035,.05,.085),float3(1,1,1),_GabianDay);float3 delta=i.world-_GabianHeadPosition.xyz;float distance=length(delta);float beam=smoothstep(.86,.98,dot(delta/max(.001,distance),_GabianHeadDirection.xyz))*saturate(1-distance/65)*_GabianHeadPosition.w;color+=albedo*beam*1.9;return half4(MixFog(color,i.fog),1);}
ENDHLSL
}}}
