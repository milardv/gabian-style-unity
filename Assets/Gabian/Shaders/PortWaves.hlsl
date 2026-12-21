#ifndef GABIAN_PORT_WAVES
#define GABIAN_PORT_WAVES
float portWaveHeight(float2 p,float time){return .035*sin(dot(p,float2(.28,.16))-time*1.15)+.020*sin(dot(p,float2(-.19,.33))-time*1.42)+.008*sin(dot(p,float2(.83,.55))-time*2.8);}
float2 portWaveSlope(float2 p,float time){return .035*float2(.28,.16)*cos(dot(p,float2(.28,.16))-time*1.15)+.020*float2(-.19,.33)*cos(dot(p,float2(-.19,.33))-time*1.42)+.008*float2(.83,.55)*cos(dot(p,float2(.83,.55))-time*2.8);}
#endif
