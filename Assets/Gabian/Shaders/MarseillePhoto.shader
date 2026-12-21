Shader "Gabian/MarseillePhoto" {
 Properties {[MainTexture]_MainTex("Orthophoto",2D)="white"{} _WaterMask("Masque maritime",2D)="black"{} _BaseColor("Couleur",Color)=(1,1,1,1)}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {Tags {"LightMode"="UniversalForward"} Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "GabianSea.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_WaterMask);SAMPLER(sampler_WaterMask);
 struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;float3 world:TEXCOORD3;};
 V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.world=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;o.fog=ComputeFogFactor(o.p.z);return o;}
 // Replace the Vieux-Port water only: boats in the orthophoto otherwise duplicate
 // the instanced fleet. The coastline mask preserves quays and land imagery.
 // Orthophotos already contain lighting: no camera-dependent shadow cascades.
 half4 frag(V i):SV_Target{float3 photo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;float3 color=photo*lerp(float3(.035,.05,.085),float3(1,1,1),_GabianDay);
 float port=vieuxPortCoverage(i.world.xz);
 float water=step(.5,SAMPLE_TEXTURE2D(_WaterMask,sampler_WaterMask,i.uv).r)*port*step(i.world.y,.2);
 if(water>.5)return half4(MixFog(gabianSea(i.world,float3(.006,.1,.155)),i.fog),1);
 // Deep water is almost black in the orthophotos: at sea level it becomes the animated
 // sea, on the terrain surface itself so that it still hides what lies under water.
 // Photographed shallows and shores are kept.
 if(i.world.y<.2){float deep=1-smoothstep(.03,.1,max(photo.r,max(photo.g,photo.b)));if(deep>0)color=lerp(color,gabianSea(i.world,float3(.006,.1,.155)),deep);}
 return half4(MixFog(color,i.fog),1);}
 ENDHLSL
 }}
}
