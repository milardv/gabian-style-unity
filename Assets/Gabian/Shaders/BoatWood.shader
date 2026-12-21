Shader "Gabian/BoisMarseillais" {
 Properties { [MainColor] _BaseColor("Base",Color)=(1,1,1,1) _BaseMap("Palette originale",2D)="white"{} _Blue("Peinture bleue",Color)=(.035,.16,.42,1) _Cream("Liseres ecrus",Color)=(.9,.84,.65,1) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull Off
 Pass {Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);float4 _Blue,_Cream;float _GabianDay;
 struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 positionCS:SV_POSITION;float3 normal:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
 V vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=i.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 half4 frag(V i):SV_Target{float3 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;if(c.g>c.r*1.1&&c.g>c.b*1.15)c=_Blue.rgb*(.8+.2*max(c.r,max(c.g,c.b)));else if(c.r>.45&&c.g>.45&&c.b<min(c.r,c.g)*.45)c=_Cream.rgb;Light sun=GetMainLight();float diffuse=saturate(dot(normalize(i.normal),sun.direction));c*=lerp(float3(.025,.04,.075),float3(.48,.55,.62),_GabianDay)+sun.color*diffuse*.48;return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 } }
}
