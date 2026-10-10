using UnityEngine;
namespace GabianStyle {
// Port of public/flight/physics.js. These are illustrative gull parameters, not biological measurements.
[System.Serializable] public class FlightState {
 public float x,z,altitude=120,heading=Mathf.PI/2,speed=14,roll,gamma,pitch,flap,thrust,time,climb;
 public bool nitro,boost,stalled,collided,boundaryHit;
}
[System.Serializable] public struct FlightInput { public float turn,climb,targetSpeed;public bool glide,boost,nitro; }
public static class FlightModel {
 static float Approach(float a,float b,float k,float dt)=>a+(b-a)*(1-Mathf.Exp(-k*dt));
 public static void Step(FlightState s,FlightInput input,float dt,System.Func<float,float,float> surface,System.Func<float,float,bool> contains){
  const float mass=1,gravity=9.81f,density=1.225f,wingArea=.25f;
  s.time+=dt;s.roll=Approach(s.roll,Mathf.Clamp(input.turn,-1,1)*1.02f,3.5f,dt);
  float q=.5f*density*s.speed*s.speed,desiredGamma=input.climb*.43f+(input.glide?-.065f:0),gammaRate=Mathf.Clamp((desiredGamma-s.gamma)*1.1f,-.35f,.35f);
  float requiredCl=(mass*gravity*Mathf.Cos(s.gamma)+mass*s.speed*gammaRate)/Mathf.Max(.5f,q*wingArea*Mathf.Cos(s.roll)),cl=Mathf.Clamp(requiredCl,.005f,1.6f),lift=q*wingArea*cl,drag=q*wingArea*(.035f+.06f*cl*cl)+.001f*s.speed*s.speed;
  float target=input.nitro?100:Mathf.Clamp(input.targetSpeed==0?14:input.targetSpeed,6,input.boost?62:28),maxThrust=input.nitro?140:input.boost?42:6;s.nitro=input.nitro;s.boost=input.boost;
  s.thrust=input.glide&&!input.nitro?0:Mathf.Clamp(drag+mass*gravity*Mathf.Sin(s.gamma)+(target-s.speed)*.9f,0,maxThrust);
  float ceiling=input.nitro?110:input.boost?Mathf.Max(70,s.speed):Mathf.Max(34,s.speed);
  s.speed=Mathf.Clamp(s.speed+(s.thrust-drag-mass*gravity*Mathf.Sin(s.gamma))/mass*dt,3,ceiling);
  s.gamma=Mathf.Clamp(s.gamma+(lift*Mathf.Cos(s.roll)-mass*gravity*Mathf.Cos(s.gamma))/(mass*Mathf.Max(s.speed,3))*dt,-.75f,.6f);
  s.heading+=lift*Mathf.Sin(s.roll)/(mass*Mathf.Max(s.speed*Mathf.Cos(s.gamma),3))*dt;s.pitch=s.gamma+cl/6.2f;s.stalled=requiredCl>1.6f||s.speed<6.5f;
  s.flap=Approach(s.flap,input.glide&&!input.nitro?0:Mathf.Clamp01(s.thrust/3.5f),2.5f,dt);
  float horizontal=s.speed*Mathf.Cos(s.gamma),nx=s.x+Mathf.Sin(s.heading)*horizontal*dt,nz=s.z-Mathf.Cos(s.heading)*horizontal*dt;
  s.boundaryHit=contains!=null&&!contains(nx,nz);if(s.boundaryHit){s.heading+=Mathf.PI;s.roll=0;}else{s.x=nx;s.z=nz;}
  s.climb=s.speed*Mathf.Sin(s.gamma);s.altitude+=s.climb*dt;float ground=surface==null?-1000:surface(s.x,s.z);
  if(s.altitude<ground+1.2f){s.altitude=ground+1.2f;s.collided=true;}
 }
}
}
