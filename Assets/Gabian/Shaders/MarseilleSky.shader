Shader "Gabian/MarseilleSky" {
 Properties { _Day("Jour",Range(0,1))=1 _SunDirection("Direction solaire",Vector)=(0,1,0,0) _SunColor("Soleil",Color)=(1,.9,.7,1) _Clouds("Nuages",Range(0,1))=.4 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;};struct V{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
 #include "GabianSky.hlsl"
 float _Day,_Clouds;float4 _SunDirection,_SunColor;
 V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.direction=i.positionOS.xyz;return o;}
 float hash12(float2 p){float3 q=frac(float3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
 float valueNoise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash12(c),hash12(c+float2(1,0)),f.x),lerp(hash12(c+float2(0,1)),hash12(c+1),f.x),f.y);}
 float fbm(float2 p){float v=0,a=.5;for(int k=0;k<4;k++){v+=a*valueNoise(p);p=p*2.03+float2(17.3,9.1);a*=.5;}return v;}
 half4 frag(V i):SV_Target{
  float3 d=normalize(i.direction);float3 sunDirection=_SunDirection.xyz;
  float3 color=gabianSkyGradient(d,_Day,sunDirection);
  float sunDot=dot(d,sunDirection);float visible=smoothstep(-.025,.01,sunDirection.y);
  float disc=smoothstep(.99994,.99998,sunDot);float halo=pow(saturate(sunDot),180)*.16+pow(saturate(sunDot),14)*.045;
  color+=_SunColor.rgb*(disc*5+halo)*visible;
  float3 moon=normalize(float3(-.4,.65,-.35));float moonDisc=smoothstep(.99988,.99995,dot(d,moon));color+=float3(.65,.72,.88)*moonDisc*(1-_Day);
  float2 starUV=float2(atan2(d.x,d.z),asin(d.y))*180;float2 cell=floor(starUV);float hash=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
  float star=step(.994,hash)*pow(saturate(1-length(frac(starUV)-.5)*2),8)*smoothstep(0,.2,d.y);
  color+=star*(1-_Day)*float3(.7,.8,1);
  // Thin fair-weather clouds on a flattened dome, drifting with the mistral.
  float density=fbm(d.xz/(max(d.y,0)+.14)*1.15+_Time.y*float2(.006,.0025));float edge=lerp(.75,.42,_Clouds);
  float cloud=smoothstep(edge,edge+.28,density)*smoothstep(.015,.2,d.y);float thick=smoothstep(edge,edge+.45,density);
  float3 lit=lerp(unity_FogColor.rgb*1.1,float3(1,1,1),.7)*lerp(float3(1,1,1),_SunColor.rgb,.55)*lerp(1,.72,thick);
  float3 cloudColor=lerp(float3(.03,.04,.065),lit,_Day)+_SunColor.rgb*pow(saturate(sunDot),10)*.35*(1-thick)*visible;
  color=lerp(color,cloudColor,cloud*.9);
  return half4(color,1);
 }
 ENDHLSL
 }}
}
