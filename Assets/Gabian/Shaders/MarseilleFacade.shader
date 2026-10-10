Shader "Gabian/MarseilleFacade" {
 Properties { [MainColor] _BaseColor("Enduit",Color)=(.88,.79,.65,1) _BaseMap("Base",2D)="white"{} _WindowEmission("Lumière des appartements",Float)=3.4 }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float4 _BaseMap_ST;float _WindowEmission;
 CBUFFER_END
 ENDHLSL
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull Off
 Pass {Name "Facade" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float _GabianNight;
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 facade:TEXCOORD1;};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float2 facade:TEXCOORD3;float fog:TEXCOORD4;};
 V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=i.uv;o.facade=i.facade;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);}
 float box(float2 p,float2 extent,float2 aa){float2 b=1-smoothstep(extent-aa,extent+aa,abs(p));return b.x*b.y;}
 half4 frag(V i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target {
  float2 grid=float2(i.uv.x*4-i.facade.x,i.uv.y);float2 cell=floor(grid),p=frac(grid)-.5;
  float2 aa=max(fwidth(grid)*.75,.001);float seed=i.facade.y*71;
  float style=i.facade.x;
  float3 plaster=style<.5?float3(.82,.76,.65):style<1.5?float3(.87,.75,.58):style<2.5?float3(.80,.68,.60):float3(.83,.81,.73);
  float2 metres=grid*float2(3.4,3.2);
  float grain=lerp(.5,noise(metres*22+seed),1-saturate(length(fwidth(metres))*12));float weather=noise(metres*.45+seed);
  float3 color=plaster*(.86+.10*weather+.08*grain);
  // Limestone courses on one style, subtle plaster grain on the others.
  float2 stone=float2(metres.x/1.1+floor(metres.y/.34)*.5,metres.y/.34);float2 joint=abs(frac(stone)-.5);
  float mortar=smoothstep(.46,.49,max(joint.x,joint.y));color*=1-mortar*.12*(1-step(.5,style));
  float window=box(p,float2(.185,.295),aa);float surround=box(p,float2(.225,.335),aa);
  color=lerp(color,plaster*1.12,surround);
  float reflection=.13+.14*saturate(p.y+.5);float3 glass=float3(.075,.14,.19)*(.65+reflection);
  float occupied=step(.43,hash(cell+float2(seed,seed*.73)));float detail=1-smoothstep(.12,.5,max(fwidth(grid).x,fwidth(grid).y));occupied=lerp(.22,occupied,detail);
  float3 warmth=lerp(float3(1,.51,.16),float3(1,.82,.48),hash(cell+seed+21));
  // Every room keeps its own stable on/off state across sector reloads and hours.
  float lit=occupied*smoothstep(.03,.65,_GabianNight);
  float curtains=.65+.35*smoothstep(-.16,.15,sin(p.x*90+seed));
  float mullion=1-smoothstep(.011,.022,abs(p.x));mullion=max(mullion,1-smoothstep(.009,.019,abs(p.y-.025)));
  float3 pane=lerp(glass,warmth*.7*curtains,lit);pane=lerp(pane,plaster*.36,mullion*.85);
  color=lerp(color,pane,window);
  // Green / blue shutters flank the tall Marseille windows.
  float shutter=(box(p,float2(.34,.295),aa)-box(p,float2(.24,.31),aa));float slats=.72+.22*smoothstep(.3,.7,frac(grid.y*24));
  float3 shutterColor=style<2?float3(.17,.29,.24):float3(.20,.30,.38);color=lerp(color,shutterColor*slats,saturate(shutter));
  float ledge=box(p-float2(0,-.34),float2(.245,.024),aa);color=lerp(color,plaster*.72,ledge);
  float3 normal=normalize(i.normal)*IS_FRONT_VFACE(facing,1,-1);
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
  float3 irradiance=max(SampleSH(normal),float3(.01,.014,.022));irradiance+=sun.color*saturate(dot(normal,sun.direction))*sun.shadowAttenuation;
  #ifdef _ADDITIONAL_LIGHTS
  uint count=GetAdditionalLightsCount();for(uint lightIndex=0;lightIndex<count;lightIndex++){Light light=GetAdditionalLight(lightIndex,i.world);irradiance+=light.color*saturate(dot(normal,light.direction))*light.distanceAttenuation*light.shadowAttenuation;}
  #endif
  float3 emission=warmth*_WindowEmission*window*lit*curtains*(1-mullion*.9);
  // Soft warmth around the frame hints at light spilling onto the facade.
  emission+=warmth*.22*surround*lit;
  return half4(MixFog(color*irradiance+emission,i.fog),1);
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
