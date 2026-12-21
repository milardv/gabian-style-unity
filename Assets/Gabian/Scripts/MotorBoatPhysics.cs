using UnityEngine;
namespace GabianStyle {
// Arcade hydrodynamics in metres/seconds; no full fluid simulation on mobile.
[System.Serializable]public sealed class MotorBoatState {
 public float speed,sideSpeed,yawRate,trim,trimTarget,tilt,tiltTarget,plane,pitch,roll,lift,rpm,time;
 public bool nitro,ventilating;
}
public static class MotorBoatPhysics {
 public const float TiltSpeedLimit=1.5f;
 public static bool SetTilt(MotorBoatState s,float degrees){degrees=Mathf.Clamp(degrees,0,70);if(degrees>s.tiltTarget&&Mathf.Abs(s.speed)>TiltSpeedLimit)return false;s.tiltTarget=degrees;return true;}
 public static void SetTrim(MotorBoatState s,float degrees){s.trimTarget=Mathf.Clamp(degrees,-4,16);}
 public static void Step(MotorBoatState s,HarborModel model,float throttle,float steer,bool nitro,float dt){
  if(dt<=0)return;throttle=Mathf.Clamp(throttle,-1,1);steer=Mathf.Clamp(steer,-1,1);s.time+=dt;
  s.trim=Mathf.MoveTowards(s.trim,model.HasAdjustableDrive?s.trimTarget:0,dt*8);
  // Rising trim/tilt cannot silently complete at high speed after a low-speed command.
  bool canRaise=Mathf.Abs(s.speed)<=TiltSpeedLimit;
  if(s.tiltTarget<=s.tilt||canRaise)s.tilt=Mathf.MoveTowards(s.tilt,model.HasAdjustableDrive?s.tiltTarget:0,dt*14);
  s.nitro=model.HasMotor&&nitro&&throttle>0&&s.tilt<1&&s.tiltTarget<1&&s.speed>=0;
  float forward=Mathf.Max(0,s.speed),ratio=forward/Mathf.Max(1,model.PilotSpeed);
  s.plane=Mathf.MoveTowards(s.plane,model.CanPlane?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.65f,ratio)):0,dt*1.3f);
  float trimGain=s.plane*(Mathf.Clamp(s.trim,0,10)*.012f+Mathf.Min(0,s.trim)*.02f);
  s.ventilating=model.CanPlane&&s.trim>12&&s.plane>.65f;
  if(s.ventilating)trimGain-=(s.trim-12)*.035f;
  float immersion=Mathf.Clamp01((55-s.tilt)/35);
  float top=model.PilotSpeed*(1+trimGain)*(s.nitro?1.65f:1);
  if(s.tilt>1||s.tiltTarget>1)top=Mathf.Min(top,1.25f)*immersion;
  float target=throttle>=0?top*throttle:-Mathf.Min(3,model.PilotSpeed*.25f)*-throttle*immersion;
  float inertia=Mathf.Clamp(model.length/10,.65f,18);
  float acceleration=(model.large?.8f:3.1f)/Mathf.Sqrt(inertia);
  if(model.CanPlane)acceleration*=Mathf.Lerp(Mathf.Clamp(1-s.trim*.035f,.5f,1.2f),1,s.plane);
  if(s.nitro)acceleration*=1.8f;
  if(s.ventilating)acceleration*=.75f;
  // Quadratic hull drag leaves momentum when the throttle is released.
  float drag=.12f+Mathf.Abs(s.speed)*.026f*Mathf.Lerp(1,.62f,s.plane);
  float force=throttle==0?-Mathf.Sign(s.speed)*drag:Mathf.Clamp((target-s.speed)*.7f,-acceleration*1.4f,acceleration);
  s.speed+=force*dt;if(throttle==0&&Mathf.Abs(s.speed)<drag*dt)s.speed=0;
  if(s.tilt>=55)s.speed=Mathf.MoveTowards(s.speed,0,dt*(drag+.8f));
  float authority=Mathf.Clamp01(Mathf.Abs(s.speed)/1.8f)/(1+Mathf.Abs(s.speed)*.025f);
  float wantedYaw=steer*(model.large?7:35)*authority*Mathf.Sign(s.speed);
  s.yawRate=Mathf.Lerp(s.yawRate,wantedYaw,1-Mathf.Exp(-dt*(model.large?1.2f:3.4f)));
  s.sideSpeed-=s.yawRate*Mathf.Deg2Rad*s.speed*dt;
  s.sideSpeed*=Mathf.Exp(-dt*Mathf.Lerp(5,2.8f,s.plane));s.sideSpeed=Mathf.Clamp(s.sideSpeed,-Mathf.Abs(s.speed)*.24f,Mathf.Abs(s.speed)*.24f);
  float bow=model.CanPlane?(1-s.plane)*Mathf.Clamp(forward*1.1f,0,5)+s.plane*(1.5f+s.trim*.22f):Mathf.Clamp(forward*.12f,0,1.1f);
  float wave=Mathf.Sin(s.time*(1.4f+forward*.09f))*(model.large?.08f:.5f+forward*.035f);
  if(s.ventilating)wave+=Mathf.Sin(s.time*5)*1.8f;
  s.pitch=Mathf.Lerp(s.pitch,-bow+wave,1-Mathf.Exp(-dt*3));
  s.roll=Mathf.Lerp(s.roll,Mathf.Clamp(-s.yawRate*Mathf.Abs(s.speed)*.025f,-12,12)+Mathf.Sin(s.time*.9f)*(model.large?.05f:.3f),1-Mathf.Exp(-dt*3.5f));
  s.lift=s.plane*.16f;s.rpm=Mathf.Lerp(s.rpm,Mathf.Abs(throttle)*immersion*(s.nitro?1.3f:1),1-Mathf.Exp(-dt*5));
 }
}
}
