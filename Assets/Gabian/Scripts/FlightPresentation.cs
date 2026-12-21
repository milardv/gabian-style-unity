using UnityEngine;

namespace GabianStyle {
public struct FlightRenderPose {
 public Vector3 position;
 public float heading,gamma,roll,pitch,speed,flap,time;
 public static FlightRenderPose From(FlightState state)=>new FlightRenderPose {
  position=new Vector3(state.x,state.altitude,-state.z),heading=state.heading,
  gamma=state.gamma,roll=state.roll,pitch=state.pitch,speed=state.speed,
  flap=state.flap,time=state.time
 };
}

// Present the fixed-step flight one simulation tick behind, at render frequency.
// Never extrapolate a collision or write interpolated values back into physics.
public sealed class FlightPresentation {
 FlightState source;
 FlightRenderPose previous;
 public void BeforeStep(FlightState state){source=state;previous=FlightRenderPose.From(state);}
 public void Reset(){source=null;}
 public FlightRenderPose Sample(FlightState state,float fraction){
  var current=FlightRenderPose.From(state);
  if(!ReferenceEquals(source,state)||state.collided||state.boundaryHit||(current.position-previous.position).sqrMagnitude>25)return current;
  float t=Mathf.Clamp01(fraction);
  return new FlightRenderPose {
   position=Vector3.Lerp(previous.position,current.position,t),
   heading=Mathf.LerpAngle(previous.heading*Mathf.Rad2Deg,current.heading*Mathf.Rad2Deg,t)*Mathf.Deg2Rad,
   gamma=Mathf.Lerp(previous.gamma,current.gamma,t),roll=Mathf.Lerp(previous.roll,current.roll,t),
   pitch=Mathf.Lerp(previous.pitch,current.pitch,t),speed=Mathf.Lerp(previous.speed,current.speed,t),
   flap=Mathf.Lerp(previous.flap,current.flap,t),time=Mathf.Lerp(previous.time,current.time,t)
  };
 }
}
}
