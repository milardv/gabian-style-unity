using UnityEngine;
namespace GabianStyle {
[System.Serializable] public class ScooterState {
 public float x,z,altitude,heading,speed,nitroPower,airHeading,groundVelocity,contactHeight,landingCompression,drift,slipAngle,slipVelocity,steering,steeringVelocity,yawRate,lean,leanVelocity,pitch,pitchVelocity,verticalVelocity,acceleration,throttle,brake;public float wheelieAngle,wheelieVelocity,riderLean;public bool wheelieFallen,wasWheeliePulling;public bool airborne,hasContact,boundaryHit;public float reverseWait;public bool reversing;
}
[System.Serializable] public class SailState {
 public float x,z,heading,altitude=.35f,time,speed,vx,vz,trim=.8f,rudder,rudderVelocity,yawRate,heel,heelVelocity,pitch,pitchVelocity,heaveVelocity,boom=.45f,boomVelocity,windAngle,apparentWind,power;public bool luffing=true,grounded,boundaryHit;
}
public static class VehicleModels {
 public const float Gravity=9.81f,Wheelbase=1.41f,MaxLean=.58f,MaxMistral=200/3.6f;
 public static readonly float WindDirection=Mathf.Atan2(.55f,-.83f);
 static float Approach(float a,float b,float k,float dt)=>a+(b-a)*(1-Mathf.Exp(-k*dt));
 public static void Damped(ref float value,ref float velocity,float target,float frequency,float dt){float offset=value-target,decay=Mathf.Exp(-frequency*dt),c=velocity+frequency*offset;value=target+(offset+c*dt)*decay;velocity=(velocity-frequency*c*dt)*decay;}
 // Small road defects are supported by the tyre footprint; compensation is bounded
 // so the vehicle still follows the terrain rather than hovering over deep holes.
 static float WheelHeight(MarseilleWorld world,float x,float z,float fallback,float referenceY){
  if(!world.HasGround(x,z))return fallback;
  float center=world.GroundHeight(x,z,referenceY),support=center;
  foreach(var offset in WheelFootprint){float nx=x+offset.x,nz=z+offset.y;if(world.HasGround(nx,nz)&&world.Driveable(nx,nz,referenceY))support=Mathf.Max(support,world.GroundHeight(nx,nz,referenceY));}
  return Mathf.Min(support,center+.3f);
 }
 static readonly Vector2[] WheelFootprint={new Vector2(.35f,0),new Vector2(-.35f,0),new Vector2(0,.35f),new Vector2(0,-.35f)};
 static void ScooterGround(ScooterState s,MarseilleWorld world,float wheelbase,float rearOffset,bool rearOnly,out float roadPitch,out float contact){
  float fallback=world.GroundHeight(s.x,s.z,s.altitude),frontOffset=rearOffset+wheelbase;
  float front=WheelHeight(world,s.x+Mathf.Sin(s.heading)*frontOffset,s.z-Mathf.Cos(s.heading)*frontOffset,fallback,s.altitude),rear=WheelHeight(world,s.x+Mathf.Sin(s.heading)*rearOffset,s.z-Mathf.Cos(s.heading)*rearOffset,fallback,s.altitude);
  roadPitch=Mathf.Atan2(front-rear,wheelbase);contact=(rearOnly?rear:(front+rear)*.5f)+.04f;
 }
 public static void Scooter(ScooterState s,float throttle,float brake,float turn,bool drift,bool nitro,float dt,MarseilleWorld world,float wheelbase=Wheelbase,float rearOffset=float.NaN,bool rearOnly=false,float tractionLimit=float.PositiveInfinity,float controlResponse=1,float steeringGain=1){
  if(dt<=0)return;s.throttle=Approach(s.throttle,Mathf.Clamp01(throttle),5*controlResponse,dt);s.brake=Approach(s.brake,Mathf.Clamp01(brake),10*controlResponse,dt);s.drift=Approach(s.drift,drift&&s.speed>3&&!s.airborne?1:0,drift?12:7,dt);s.nitroPower=Approach(s.nitroPower,nitro&&s.throttle>.01f&&!s.airborne?1:0,4,dt);s.landingCompression=Approach(s.landingCompression,0,10,dt);
  if(float.IsNaN(rearOffset))rearOffset=-wheelbase*.5f;
  ScooterGround(s,world,wheelbase,rearOffset,rearOnly,out float roadPitch,out float contact);
  // Spatial wheel slope remains stable at low speed. A climbing assist leaves
  // enough motor force to restart on the steep lip of a pothole.
  float slopeResistance=Mathf.Min(3f,Gravity*Mathf.Sin(roadPitch));
  float resistance=s.speed>.02f?.35f+.0018f*s.speed*s.speed+s.drift*8f:0,oldSpeed=s.speed,topSpeed=nitro?70:34;
  // Marche arrière : frein maintenu à l'arrêt, le pilote recule en poussant avec les pieds (2,2 m/s au plus).
  if(!s.airborne&&brake>.5f&&throttle<.1f&&s.speed<.3f)s.reverseWait+=dt;else if(brake<.5f||throttle>.1f)s.reverseWait=0;s.reversing=s.reverseWait>.35f;
  s.acceleration=s.airborne?-.0018f*s.speed*s.speed:s.throttle*(4.8f+s.nitroPower*11)-s.brake*8.5f-resistance-slopeResistance-Mathf.Max(0,s.speed-topSpeed)*.7f;
  if(s.reversing)s.acceleration=(-2.2f*s.brake-s.speed)*2.5f;else if(s.speed<0)s.acceleration=Mathf.Min(4,-s.speed/dt);
  if(!s.airborne)s.acceleration=Mathf.Min(s.acceleration,tractionLimit);if(!s.airborne&&oldSpeed>topSpeed)s.acceleration=Mathf.Min(s.acceleration,-Mathf.Max(.8f,(oldSpeed-topSpeed)*.7f));s.speed=Mathf.Clamp(s.speed+s.acceleration*dt,s.reversing||oldSpeed<0?-2.4f:0,Mathf.Max(topSpeed,oldSpeed));if(!s.reversing&&s.throttle<.01f&&Mathf.Abs(s.speed)<.02f)s.speed=0;s.acceleration=(s.speed-oldSpeed)/dt;
  float limit=Gravity*Mathf.Tan(MaxLean)*steeringGain,assist=1+s.drift*1.6f,steeringLimit=Mathf.Min(.58f*steeringGain,Mathf.Atan(wheelbase*limit*assist/Mathf.Max(s.speed*s.speed,1)));Damped(ref s.steering,ref s.steeringVelocity,Mathf.Clamp(turn,-1,1)*steeringLimit,(10+s.drift*10)*controlResponse,dt);
  float maxYaw=limit*assist/Mathf.Max(s.speed,.5f),yawTarget=s.speed/wheelbase*Mathf.Tan(s.steering);s.yawRate=s.airborne?Approach(s.yawRate,0,5,dt):Mathf.Clamp(Approach(s.yawRate,Mathf.Clamp(yawTarget,-maxYaw,maxYaw),(9+s.drift*9)*controlResponse,dt),-maxYaw,maxYaw);if(Mathf.Abs(s.speed)<.02f)s.yawRate=0;
  Damped(ref s.slipAngle,ref s.slipVelocity,s.airborne?s.slipAngle:Mathf.Clamp(turn,-1,1)*s.drift*.55f*Mathf.Clamp01((s.speed-2)/8),7,dt);float lateral=s.speed*(s.yawRate-s.slipVelocity);Damped(ref s.lean,ref s.leanVelocity,s.airborne?0:Mathf.Clamp(Mathf.Atan(lateral/Gravity),-Mathf.Atan(limit/Gravity),Mathf.Atan(limit/Gravity))*(1-s.drift*.2f),8,dt);
  float middle=s.airborne?s.airHeading:s.heading+s.yawRate*dt*.5f-s.slipAngle,travel=(oldSpeed+s.speed)*.5f*dt,nx=s.x+Mathf.Sin(middle)*travel,nz=s.z-Mathf.Cos(middle)*travel;
  s.boundaryHit=!world.Driveable(nx,nz,s.altitude);if(s.boundaryHit){s.speed=Mathf.Max(0,s.speed-10*dt);s.yawRate=Approach(s.yawRate,0,12,dt);}else{s.x=nx;s.z=nz;s.heading+=s.yawRate*dt;}
  float prior=contact;ScooterGround(s,world,wheelbase,rearOffset,rearOnly,out roadPitch,out contact);
  prior=s.hasContact?s.contactHeight:prior;float velocity=(contact-prior)/dt;bool coherent=Mathf.Abs(contact-prior)<Mathf.Max(.5f,s.speed*dt*1.5f);
  if(!s.airborne&&s.hasContact&&coherent&&s.speed>4){float free=prior+s.groundVelocity*dt-Gravity*dt*dt*.5f;if(free-contact>.008f&&(s.groundVelocity>.5f||velocity<-1.5f)){s.airborne=true;s.airHeading=middle;s.altitude=Mathf.Max(s.altitude,prior);s.verticalVelocity=s.groundVelocity;}}
  if(s.airborne){s.altitude+=s.verticalVelocity*dt-Gravity*dt*dt*.5f;s.verticalVelocity-=Gravity*dt;if(s.altitude<=contact&&s.verticalVelocity<=velocity){float impact=Mathf.Max(0,velocity-s.verticalVelocity);s.airborne=false;s.altitude=contact;s.verticalVelocity=velocity;s.landingCompression=Mathf.Min(.12f,impact*.008f);s.speed*=1-Mathf.Min(.18f,impact*.008f);s.slipAngle=s.heading-s.airHeading;s.slipVelocity=0;}}
  else Damped(ref s.altitude,ref s.verticalVelocity,contact,18,dt);s.groundVelocity=coherent?Approach(s.groundVelocity,velocity,35,dt):0;s.contactHeight=contact;s.hasContact=true;Damped(ref s.pitch,ref s.pitchVelocity,s.airborne?Mathf.Clamp(Mathf.Atan2(s.verticalVelocity,Mathf.Max(s.speed,1)),-.65f,.5f):Mathf.Clamp(roadPitch+s.acceleration*.006f,-.3f,.3f),9,dt);
 }
 public static float Angle(float a,float b)=>Mathf.Atan2(Mathf.Sin(b-a),Mathf.Cos(b-a));
 public static float Wave(float x,float z,float time,float wind){float a=Mathf.Clamp(wind,0,12)*.018f;return .35f+a*Mathf.Sin(x*.11f+z*.16f-time*1.55f)+a*.45f*Mathf.Sin(x*.29f-z*.08f-time*2.1f);}
 public static float Polar(float angle){float a=Mathf.Abs(angle);if(a<Mathf.PI*40/180)return 0;return Mathf.Clamp01((a-Mathf.PI*40/180)/.3f)*(.55f+.45f*Mathf.Sin(a));}
 public static void Sail(SailState s,float turn,float trim,float wind,float dt,MarseilleWorld world){if(dt<=0||s.grounded)return;wind=Mathf.Clamp(wind,0,MaxMistral);s.time+=dt;s.trim=Mathf.Clamp(s.trim+trim*dt*.35f,.05f,1);Damped(ref s.rudder,ref s.rudderVelocity,Mathf.Clamp(turn,-1,1)*.52f,7,dt);
  float wx=Mathf.Sin(WindDirection)*wind-s.vx,wz=-Mathf.Cos(WindDirection)*wind-s.vz;s.apparentWind=Mathf.Sqrt(wx*wx+wz*wz);s.windAngle=Angle(s.heading,Mathf.Atan2(-wx,wz));float ideal=Mathf.Clamp((Mathf.Abs(s.windAngle)-.6f)*.65f,.08f,1),eff=Mathf.Exp(-Mathf.Pow((s.trim-ideal)*2.3f,2)),polar=Polar(s.windAngle);s.power=polar*eff;s.luffing=polar<.12f||s.trim>ideal+.3f;
  float forward=s.vx*Mathf.Sin(s.heading)-s.vz*Mathf.Cos(s.heading),thrust=s.apparentWind*s.apparentWind*.009f*s.power,drag=.065f*forward*Mathf.Abs(forward)+Mathf.Pow(Mathf.Max(0,forward-3.2f),3)*.8f,drive=thrust-.11f*forward-drag,side=Mathf.Sign(Mathf.Sin(s.windAngle)),leeway=-side*wind*.012f*s.power;
  s.vx+=((Mathf.Sin(s.heading)*Mathf.Max(0,forward)+Mathf.Cos(s.heading)*leeway-s.vx)*1.8f+Mathf.Sin(s.heading)*drive)*dt;s.vz+=((-Mathf.Cos(s.heading)*Mathf.Max(0,forward)+Mathf.Sin(s.heading)*leeway-s.vz)*1.8f-Mathf.Cos(s.heading)*drive)*dt;s.yawRate=Approach(s.yawRate,s.rudder*Mathf.Max(0,forward)/4.8f,3,dt);s.heading+=s.yawRate*dt;float x=s.x+s.vx*dt,z=s.z+s.vz*dt;
  foreach(var o in new[]{Vector2.zero,new Vector2(0,-3),new Vector2(0,2.5f),new Vector2(-1,0),new Vector2(1,0)})if(!world.IsWater(x+o.x*Mathf.Cos(s.heading)-o.y*Mathf.Sin(s.heading),z+o.x*Mathf.Sin(s.heading)+o.y*Mathf.Cos(s.heading))){s.grounded=true;s.vx=s.vz=s.speed=s.yawRate=0;return;}
  s.boundaryHit=!world.Contains(x,z);if(s.boundaryHit){s.vx*=Mathf.Exp(-6*dt);s.vz*=Mathf.Exp(-6*dt);}else{s.x=x;s.z=z;}s.speed=Mathf.Sqrt(s.vx*s.vx+s.vz*s.vz);
  float fx=Mathf.Sin(s.heading),fz=-Mathf.Cos(s.heading),rx=Mathf.Cos(s.heading),rz=Mathf.Sin(s.heading),bow=Wave(s.x+fx*2.5f,s.z+fz*2.5f,s.time,wind),stern=Wave(s.x-fx*2.5f,s.z-fz*2.5f,s.time,wind),port=Wave(s.x-rx,s.z-rz,s.time,wind),starboard=Wave(s.x+rx,s.z+rz,s.time,wind);Damped(ref s.altitude,ref s.heaveVelocity,(bow+stern+port+starboard)/4,5,dt);Damped(ref s.pitch,ref s.pitchVelocity,Mathf.Atan2(bow-stern,5),4,dt);Damped(ref s.heel,ref s.heelVelocity,Mathf.Clamp(-side*s.apparentWind*s.apparentWind*.0022f*s.power*Mathf.Sin(Mathf.Abs(s.windAngle)),-.38f,.38f)+Mathf.Atan2(starboard-port,2),3.5f,dt);Damped(ref s.boom,ref s.boomVelocity,-side*s.trim*1.25f,3,dt);
 }
}
}
