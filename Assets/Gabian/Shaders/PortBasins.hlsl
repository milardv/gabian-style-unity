#ifndef GABIAN_PORT_BASINS
#define GABIAN_PORT_BASINS
float portBasin(float2 p,float4 rect){float2 edge=min(p-rect.xy,rect.zw-p);return smoothstep(-8,12,min(edge.x,edge.y));}
float portCoverage(float2 p){float h=portBasin(p,float4(-660,-15,285,475));h=max(h,portBasin(p,float4(-5450,1920,-4740,2300)));h=max(h,portBasin(p,float4(-575,5740,-100,6110)));h=max(h,portBasin(p,float4(-2120,8820,-1840,9110)));h=max(h,portBasin(p,float4(-1750,1120,-1450,1350)));h=max(h,portBasin(p,float4(-1600,7000,-1290,7240)));h=max(h,portBasin(p,float4(-1430,9300,-1160,9770)));return max(h,portBasin(p,float4(-1150,-3200,-300,-400)));}
#endif
