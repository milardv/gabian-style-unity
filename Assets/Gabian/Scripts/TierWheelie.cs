using UnityEngine;
namespace GabianStyle {
// Reduced planar rigid-body model about the rear tyre contact, integrated at 60 Hz.
// Angles are radians; mass in kg; length in metres; acceleration in m/s².
public static class TierWheelie {
 const float RiderMass=75,VehicleMass=22,RearGrip=.9f;
 public static void Step(ScooterState s,TierVehicle tier,bool pull,float throttle,float brake,float turn,bool drift,bool nitro,float dt,MarseilleWorld world){
  bool rearOnly=s.wheelieAngle>.015f;float steeringAuthority=Mathf.Clamp01(1-s.wheelieAngle/.18f);
  VehicleModels.Scooter(s,throttle,brake,turn*steeringAuthority,drift&&!rearOnly,nitro,dt,world,tier.Wheelbase,tier.rearContact.z,rearOnly,RearGrip*VehicleModels.Gravity,1.8f,1.25f);
  bool canPull=pull&&s.speed>1.8f&&!s.boundaryHit&&!s.wheelieFallen;
  s.riderLean=Mathf.MoveTowards(s.riderLean,canPull?1:0,dt*(canPull?5:14));
  // Releasing the command immediately initiates a forward return assist.
  // This is an explicit gameplay assist, not a passive rigid-body torque.
  bool returning=!canPull&&s.wheelieAngle>0;
  if(returning&&s.wasWheeliePulling)s.wheelieVelocity=Mathf.Min(s.wheelieVelocity,-.35f);
  s.wasWheeliePulling=canPull;
  float mass=RiderMass+VehicleMass;
  // The rider moves the combined centre of mass rearward, without setting a target angle.
  var deck=tier.transform.InverseTransformPoint(tier.deck.position);float riderX=deck.z-tier.rearContact.z+.24f-s.riderLean*.38f;
  float x=(RiderMass*riderX+VehicleMass*tier.Wheelbase*.47f)/mass;
  float height=(RiderMass*(deck.y+.95f)+VehicleMass*.38f)/mass;
  float angle=s.pitch+s.wheelieAngle;
  float horizontal=x*Mathf.Cos(angle)-height*Mathf.Sin(angle);
  float vertical=x*Mathf.Sin(angle)+height*Mathf.Cos(angle);
  float inertiaPerMass=x*x+height*height+.16f;
  if(!s.airborne){
   // Rear-ground acceleration produces a nose-up torque; gravity and braking oppose it.
   float inertialArm=vertical*Mathf.Cos(s.pitch)-horizontal*Mathf.Sin(s.pitch);float angularAcceleration=(s.acceleration*inertialArm-VehicleModels.Gravity*horizontal)/inertiaPerMass-.75f*s.wheelieVelocity;
   if(!canPull){float returnAcceleration=-36*s.wheelieAngle-12*s.wheelieVelocity;angularAcceleration=Mathf.Min(angularAcceleration,returnAcceleration);if(s.wheelieAngle<=0)angularAcceleration=Mathf.Min(angularAcceleration,0);}
   s.wheelieVelocity+=angularAcceleration*dt;
  }else {if(returning)s.wheelieVelocity+=(-36*s.wheelieAngle-12*s.wheelieVelocity)*dt;else s.wheelieVelocity*=Mathf.Exp(-.12f*dt);} // no gravity torque about a ground pivot in free flight
  s.wheelieAngle+=s.wheelieVelocity*dt;
  if(s.wheelieAngle<=0&&!s.airborne){float impact=Mathf.Max(0,-s.wheelieVelocity);if(rearOnly&&!s.airborne){s.landingCompression=Mathf.Max(s.landingCompression,Mathf.Min(.12f,impact*.035f));s.speed*=1-Mathf.Min(.1f,impact*.025f);}s.wheelieAngle=0;s.wheelieVelocity=0;}
  // Reaching the rear tip-over angle is a fall, rather than a hidden angle clamp/auto-balance.
  if(!s.airborne&&s.wheelieAngle>1.22f){s.wheelieFallen=true;s.wheelieAngle=1.22f;s.wheelieVelocity=0;}
 }
 public static float VisualAltitude(ScooterState s,TierVehicle tier){if(s.wheelieAngle<=0)return s.altitude;var rear=tier.rearContact;var rotation=Quaternion.Euler(-(s.pitch+s.wheelieAngle)*Mathf.Rad2Deg,0,-s.lean*Mathf.Rad2Deg);return s.altitude-(rotation*rear).y;}
}
}
