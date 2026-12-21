using System;using UnityEngine;
namespace GabianStyle {
[Serializable] public class AircraftState {
 public float x,z,altitude,heading,speed,verticalSpeed,pitch,roll,throttle=.65f,flaps,flapsTarget,gear,gearTarget,rpm,time;
 public bool onGround,stalled,crashed,engineOn=true;
}
// Assisted flight: real scale and power, simplified longitudinal trim for an arcade controller.
public static class AircraftPhysics {
 public const float Mass=7940,Power=2200000,WingArea=30.43f;
 public static float StallSpeed(AircraftState s)=>Mathf.Lerp(49,36,s.flaps);
 public static void Step(AircraftState s,float turn,float pull,bool brake,float dt,float ground,bool water,float restHeight){
  if(s.crashed)return;dt=Mathf.Clamp(dt,0,.05f);s.time+=dt;s.throttle=Mathf.Clamp01(s.throttle);
  s.gear=Mathf.MoveTowards(s.gear,s.gearTarget,dt*.35f);s.flaps=Mathf.MoveTowards(s.flaps,s.flapsTarget,dt*.4f);
  float power=s.engineOn?s.throttle:0;s.rpm=Mathf.MoveTowards(s.rpm,s.engineOn?700+power*2100:0,dt*1300);
  float density=1.225f*Mathf.Exp(-Mathf.Max(0,s.altitude)/8500),v=Mathf.Max(1,s.speed);
  float thrust=Mathf.Min(35000,.78f*Power*power/Mathf.Max(40,v));
  float liftCoefficient=Mathf.Clamp(2*Mass*9.81f/(density*v*v*WingArea),.15f,2.2f);
  float drag=.5f*density*v*v*WingArea*(.0268f+.042f*liftCoefficient*liftCoefficient+s.gear*.025f+s.flaps*.075f);
  float targetPitch=pull*(pull>=0?14:18)*Mathf.Deg2Rad;
  s.pitch=Mathf.Lerp(s.pitch,targetPitch,1-Mathf.Exp(-1.5f*dt));
  s.roll=Mathf.Lerp(s.roll,(s.onGround?0:turn*42)*Mathf.Deg2Rad,1-Mathf.Exp(-2*dt));
  float stall=StallSpeed(s);s.stalled=!s.onGround&&s.speed<stall;
  s.speed=Mathf.Max(0,s.speed+(thrust-drag)/Mass*dt-(s.onGround?0:Mathf.Sin(s.pitch)*9.81f*dt));
  if(s.onGround){s.altitude=ground+restHeight;s.verticalSpeed=0;s.speed=Mathf.Max(0,s.speed-(brake?7:power<.01f?.9f:.15f)*dt);
   s.heading+=turn*Mathf.Min(.45f,s.speed*.025f)*dt;
   if(water){s.crashed=true;return;}
   if(s.speed>stall*1.12f&&pull>.15f){s.onGround=false;s.verticalSpeed=1.5f;}
  }else{
   s.heading+=9.81f*Mathf.Tan(s.roll)/Mathf.Max(25,s.speed)*dt;
   float climb=s.speed*Mathf.Sin(s.pitch)*Mathf.Cos(s.roll)-Mathf.Max(0,stall-s.speed)*.8f-(1-Mathf.Cos(s.roll))*3-Mathf.Clamp((drag-thrust)*v/(Mass*9.81f),0,5);
   s.verticalSpeed=Mathf.Lerp(s.verticalSpeed,climb,1-Mathf.Exp(-1.2f*dt));s.altitude+=s.verticalSpeed*dt;
   if(s.altitude<=ground+restHeight){bool safe=!water&&s.gear>.95f&&Mathf.Abs(s.roll)<12*Mathf.Deg2Rad&&s.verticalSpeed>-5&&s.speed<65&&s.pitch>-3*Mathf.Deg2Rad;
    s.altitude=ground+restHeight;s.onGround=safe;s.crashed=!safe;s.verticalSpeed=0;
   }
  }
  s.x+=Mathf.Sin(s.heading)*s.speed*dt;s.z-=Mathf.Cos(s.heading)*s.speed*dt;
 }
 public static bool SetGear(AircraftState s,bool down){if(down&&s.speed>78||!down&&s.onGround)return false;s.gearTarget=down?1:0;return true;}
 public static bool SetFlaps(AircraftState s,float value){if(value>s.flapsTarget&&s.speed>67)return false;s.flapsTarget=Mathf.Clamp01(value);return true;}
 public static bool CanExit(AircraftState s)=>s.onGround&&!s.crashed&&s.speed<1&&s.throttle<.02f;
}
}
