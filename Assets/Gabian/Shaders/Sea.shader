Shader "Gabian/Mediterranee" {
 Properties {_BaseColor("Mer",Color)=(.07,.35,.43,1)}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 positionOS:POSITION;};struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;};float4 _BaseColor;float _GabianDay;float4 _GabianSunDirection,_GabianSunColor;
 V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);return o;}
 half4 frag(V i):SV_Target{float ripple=sin(i.world.x*.38+i.world.z*.25-_Time.y*1.4)*sin(i.world.x*.71-i.world.z*.12+_Time.y*.7);float3 n=normalize(float3(ripple*.08,1,cos(i.world.x*.2-i.world.z*.3-_Time.y)*.06));float3 view=normalize(_WorldSpaceCameraPos-i.world);float fresnel=pow(1-saturate(dot(n,view)),3);float sun=pow(saturate(dot(reflect(-normalize(_GabianSunDirection.xyz),n),view)),120);float3 water=lerp(_BaseColor.rgb,float3(.56,.73,.79),fresnel*.72);water*=lerp(float3(.06,.10,.18),float3(1,1,1),_GabianDay);return half4(water+sun*_GabianSunColor.rgb*.23*saturate(_GabianSunDirection.y)+ripple*.012*lerp(.08,1,_GabianDay),1);}
 ENDHLSL
 }}
}
