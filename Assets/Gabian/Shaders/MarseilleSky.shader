Shader "Gabian/MarseilleSky" {
 Properties { _Day("Jour",Range(0,1))=1 _SunDirection("Direction solaire",Vector)=(0,1,0,0) _SunColor("Soleil",Color)=(1,.9,.7,1) }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;};struct V{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
 float _Day;float4 _SunDirection,_SunColor;
 V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.direction=i.positionOS.xyz;return o;}
 half4 frag(V i):SV_Target{
  float3 d=normalize(i.direction);float horizon=pow(1-saturate(d.y),3);
  float3 night=lerp(float3(.006,.012,.036),float3(.045,.065,.11),horizon);
  float3 day=lerp(float3(.16,.42,.72),float3(.64,.80,.86),horizon);
  float sunset=(1-smoothstep(.02,.35,_SunDirection.y))*_Day;
  day=lerp(day,float3(.92,.42,.20),sunset*horizon*.7);
  float3 color=lerp(night,day,_Day);
  float sunDot=dot(d,_SunDirection.xyz);float disc=smoothstep(.99994,.99998,sunDot);float halo=pow(saturate(sunDot),180)*.16;
  color+=_SunColor.rgb*(disc*5+halo)*smoothstep(-.025,.01,_SunDirection.y);
  float3 moon=normalize(float3(-.4,.65,-.35));float moonDisc=smoothstep(.99988,.99995,dot(d,moon));color+=float3(.65,.72,.88)*moonDisc*(1-_Day);
  float2 starUV=float2(atan2(d.x,d.z),asin(d.y))*180;float2 cell=floor(starUV);float hash=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
  float star=step(.994,hash)*pow(saturate(1-length(frac(starUV)-.5)*2),8)*smoothstep(0,.2,d.y);
  color+=star*(1-_Day)*float3(.7,.8,1);
  return half4(color,1);
 }
 ENDHLSL
 }}
}
