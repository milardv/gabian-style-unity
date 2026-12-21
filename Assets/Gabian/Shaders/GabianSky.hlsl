#ifndef GABIAN_SKY
#define GABIAN_SKY
// Shared by the sky dome and the sea reflection. The horizon is the fog colour:
// distant fogged relief dissolves into the sky without a visible seam.
float3 gabianSkyGradient(float3 d,float day,float3 sunDirection){
 float horizon=pow(1-saturate(d.y),3);
 float3 zenith=lerp(float3(.006,.012,.036),float3(.16,.42,.72),day);
 float3 color=lerp(zenith,unity_FogColor.rgb,horizon);
 float sunset=(1-smoothstep(.02,.35,sunDirection.y))*day;
 float toward=saturate(dot(normalize(d.xz+1e-5),normalize(sunDirection.xz+1e-5))*.5+.5);
 return lerp(color,float3(.92,.42,.20),sunset*horizon*toward*toward*.55*smoothstep(-.05,.08,d.y));
}
#endif
