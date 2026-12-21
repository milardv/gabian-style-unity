#ifndef GABIAN_SEA
#define GABIAN_SEA
#include "GabianSky.hlsl"
// One sea for the open-water plane, the port swell and the deep water of the
// orthophotos: evaluated in world coordinates, identical colour, scale and phase.
float _GabianDay;float4 _GabianSunDirection,_GabianSunColor;
// Unity world coordinates (south is -Z). The coastline mask, not this envelope,
// defines the quays. Include the eastern basin, whose water reaches X=340 m.
float vieuxPortEdge(float2 p){float2 edge=min(p-float2(-950,-600),float2(450,120)-p);return min(edge.x,edge.y);}
float vieuxPortCoverage(float2 p){return step(0,vieuxPortEdge(p));}
float2 seaWave(float2 p,float2 k,float amplitude,float time){return amplitude*k*cos(dot(p,k)-sqrt(9.81*length(k))*time);}
float seaHash(float2 p){float3 q=frac(float3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
// Gradient of a value noise, computed analytically: four hashes per octave.
float2 seaChop(float2 p){float2 c=floor(p),f=frac(p),u=f*f*(3-2*f),du=6*f*(1-f);float a=seaHash(c),b=seaHash(c+float2(1,0)),d=seaHash(c+float2(0,1)),e=seaHash(c+1);float k=a-b-d+e;return du*float2(b-a+k*u.y,d-a+k*u.x);}
float3 gabianSea(float3 world,float3 baseColor){
 // Analytic slopes of deep-water waves (omega = sqrt(g k)); short waves fade with
 // distance so the horizon keeps a stable glitter instead of shimmering.
 float3 toCamera=_WorldSpaceCameraPos-world;float dist=length(toCamera);float3 view=toCamera/max(dist,.001);float t=_Time.y;
 float port=smoothstep(0,80,vieuxPortEdge(world.xz));
 // Deep sheltered water: dark blue-green body, with the sky reflected at grazing
 // angles. Fade toward the harbour mouth rather than drawing a colour rectangle.
 baseColor=lerp(baseColor,float3(.006,.028,.035),port);
 float2 p=world.xz,q=float2(p.x*.8-p.y*.6,p.x*.6+p.y*.8);
 float swell=saturate(1-dist/9000),mid=saturate(1-dist/3500),near=saturate(1-dist/600),close=saturate(1-dist/160);
 float2 slope=(seaWave(p,float2(.05,.03),.55,t)+seaChop(p*.018+t*float2(.012,.007))*.05)*swell+(seaWave(p,float2(-.09,.14),.12,t)+seaChop(q*.07-t*float2(.035,.02))*.045)*mid+seaChop(p*.28+t*float2(.11,-.06))*.04*near+seaChop(q*1.1-t*float2(.3,.17))*.03*close;
 slope*=lerp(1,.5,port);
 float3 n=normalize(float3(-slope.x,1,-slope.y));float facing=saturate(dot(n,view));float fresnel=.02+.98*pow(1-facing,5);
 float3 sunDirection=normalize(_GabianSunDirection.xyz+float3(0,1e-4,0));float3 r=reflect(-view,n);r.y=abs(r.y);
 float3 body=baseColor*lerp(.62,1.12,facing)*lerp(float3(.06,.10,.18),float3(1,1,1),_GabianDay);
 float3 natural=lerp(body,gabianSkyGradient(r,_GabianDay,sunDirection),fresnel);float far=saturate(dist/2500);
 natural+=pow(saturate(dot(r,sunDirection)),lerp(520,70,far))*lerp(1.1,.35,far)*_GabianSunColor.rgb*saturate(sunDirection.y*6);
 return natural;
}
#endif
