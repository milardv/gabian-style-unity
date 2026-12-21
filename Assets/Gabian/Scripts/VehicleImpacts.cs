using System.Collections.Generic;
using UnityEngine;

namespace GabianStyle {
// Planar impulse solver shared by the custom driving models and road-following traffic.
// No Rigidbody competes with those controllers. Swept substeps cover the path between poses.
[DefaultExecutionOrder(200)]
public class VehicleImpacts : MonoBehaviour {
 public GabianGame game;
 sealed class Body {
  public TierVehicle vehicle;
  public TierFleet fleet;
  public TrafficActor actor;
  public object controller;
  public string mode;
  public bool player,seen,initialized,contact,recovered;
  public float mass,inertia,lastYaw,angular,baseAngular,height,lastHeight,halfHeight,lean,radius,broadRadius;
  float heading;Vector2 forward,right;public float yaw {get=>heading;set{heading=value;float sin=Mathf.Sin(value),cos=Mathf.Cos(value);forward=new Vector2(sin,cos);right=new Vector2(cos,-sin);}}
  public Vector2 half,center,last,position,target,velocity,baseVelocity,kick;
  public Vector2 Forward=>forward;
  public Vector2 Right=>right;
  public Vector2 Center=>position+Right*center.x+Forward*center.y;
 }
 readonly Dictionary<TierVehicle,Body> tracked=new Dictionary<TierVehicle,Body>();
 readonly List<Body> bodies=new List<Body>();
 readonly List<(Body a,Body b)> pairs=new List<(Body,Body)>();
 readonly List<TierVehicle> stale=new List<TierVehicle>();
 const float Restitution=.12f,Friction=.45f;
 static Vector2 Horizontal(Vector3 p)=>new Vector2(p.x,p.z);
 static float Cross(Vector2 arm,Vector2 force)=>arm.y*force.x-arm.x*force.y;
 static Vector2 PointVelocity(Body b,Vector2 arm)=>b.velocity+new Vector2(arm.y,-arm.x)*(b.baseAngular+b.angular);

 void LateUpdate(){
  if(!game||!game.world||!game.world.Ready)return;
  Collect();
  if(!game.started||game.paused||game.sectorLoading){foreach(var b in bodies)Remember(b);return;}
  float dt=Mathf.Min(Time.deltaTime,.1f);if(dt<.0001f)return;
  float longest=0;
  foreach(var b in bodies){
   var p=b.vehicle.transform.position;b.target=Horizontal(p);b.height=p.y;b.yaw=b.vehicle.transform.eulerAngles.y*Mathf.Deg2Rad;b.recovered=false;
   if((!b.initialized||b.player||b.contact||(b.target-b.last).sqrMagnitude>.0001f)&&SceneryCollision.RecoverBox(ref p,new Vector3(b.center.x,b.halfHeight+.08f,b.center.y),new Vector3(b.half.x*.9f,Mathf.Max(.1f,b.halfHeight-.08f),b.half.y*.9f),Quaternion.Euler(0,b.yaw*Mathf.Rad2Deg,0),b.vehicle.transform,game.world)){
    b.vehicle.transform.position=p;b.target=b.last=Horizontal(p);b.height=p.y;b.lastHeight=p.y;b.lastYaw=b.yaw;b.initialized=false;b.kick=Vector2.zero;b.angular=0;b.recovered=true;
    if(b.player&&b.mode=="car")game.car.vx=game.car.vz=game.car.speed=0;else if(b.player){game.scooter.speed=0;game.scooter.groundVelocity=game.scooter.verticalVelocity=0;game.scooter.airborne=false;}
    if(b.actor){b.actor.speed=0;b.actor.smoothVelocity=Vector3.zero;b.actor.impactRecovery=.7f;}
   }
   object controller=b.player?(b.mode=="car"?(object)game.car:game.scooter):null;
   // Teleports, respawns and changing controller are discontinuities, never impacts.
   if(!b.initialized||(b.target-b.last).sqrMagnitude>100||!ReferenceEquals(controller,b.controller)){
    b.kick=Vector2.zero;b.angular=0;b.last=b.target;b.lastYaw=b.yaw;b.lastHeight=b.height;b.controller=controller;b.initialized=true;
   }
   b.position=b.last;b.contact=false;
   b.baseVelocity=(b.target-b.last)/dt;
   b.baseAngular=Mathf.DeltaAngle(b.lastYaw*Mathf.Rad2Deg,b.yaw*Mathf.Rad2Deg)*Mathf.Deg2Rad/dt;
   b.velocity=b.baseVelocity+b.kick;
   // Sweep normal driving too, not only impulses after a vehicle-to-vehicle hit.
   if(SceneryBlocked(b,b.position,b.position+b.velocity*dt,out float clearDistance)){float travel=b.velocity.magnitude*dt;float fraction=travel>.0001f?Mathf.Clamp01((clearDistance-.025f)/travel):0;b.velocity*=fraction;b.kick=Vector2.zero;b.contact=true;}

   longest=Mathf.Max(longest,b.velocity.magnitude*dt);
   b.yaw=b.lastYaw;
  }
  // Cull swept pairs once, before the substeps. Distant parked vehicles no longer
  // repeat the same pair rejection up to 288 times per rendered frame.
  pairs.Clear();
  for(int i=0;i<bodies.Count;i++)for(int j=i+1;j<bodies.Count;j++){
   var a=bodies[i];var b=bodies[j];float reach=a.broadRadius+b.broadRadius+2+2*longest;
   if((a.position-b.position).sqrMagnitude<=reach*reach)pairs.Add((a,b));
  }
  int steps=Mathf.Clamp(Mathf.CeilToInt(longest/.12f),1,96);float h=dt/steps;
  for(int step=0;step<steps;step++){
   foreach(var b in bodies){
    var next=b.position+b.velocity*h;
    if((b.kick.sqrMagnitude>.0025f||b.contact)&&!CanMove(b,b.position,next)){b.velocity=Vector2.zero;b.kick=Vector2.zero;}
    else b.position=next;
    b.yaw+=(b.baseAngular+b.angular)*h;
   }
   // A few sequential iterations also propagate pushes through a queue of vehicles.
   for(int iteration=0;iteration<3;iteration++)foreach(var pair in pairs){
    var a=pair.a;var b=pair.b;
    // Conservative circles about controller origins reject distant pairs without
    // transforming body centres for every pair and solver iteration.
    float reach=a.broadRadius+b.broadRadius+.05f;
    if((a.position-b.position).sqrMagnitude>reach*reach)continue;
    if(a.height+2*a.halfHeight<b.height+.08f||b.height+2*b.halfHeight<a.height+.08f)continue;
    if(Contact(a,b,out var normal,out var depth,out var point))Resolve(a,b,normal,depth,point);
   }
  }
  bool playerMoved=false;
  foreach(var b in bodies){Commit(b,dt);playerMoved|=b.player;}
  if(playerMoved)game.PoseAfterImpact();
  foreach(var b in bodies)Remember(b);
 }

 void Collect(){
  foreach(var b in tracked.Values)b.seen=false;bodies.Clear();
  if(game.cityTraffic)foreach(var a in game.cityTraffic.Actors)if(a)Add(a.vehicle,a.mode,false,null,a);
  if(game.tierFleet){foreach(var v in game.tierFleet.ParkedVehicles)Add(v,"tier",false,game.tierFleet,null);if(game.tierFleet.active)Add(game.tierFleet.active,"tier",game.vehicle=="tier",game.tierFleet,null);}
  if(game.vespaFleet){foreach(var v in game.vespaFleet.ParkedVehicles)Add(v,"scooter",false,game.vespaFleet,null);if(game.vespaFleet.active)Add(game.vespaFleet.active,"scooter",game.vehicle=="scooter",game.vespaFleet,null);}
  foreach(var c in game.OwnedCars)if(c&&c.gameObject.activeInHierarchy)Add(c,"car",game.vehicle=="car"&&c==game.mustang,null,null);
  stale.Clear();foreach(var entry in tracked)if(!entry.Key||!entry.Value.seen)stale.Add(entry.Key);foreach(var v in stale)tracked.Remove(v);
 }
 void Add(TierVehicle v,string mode,bool player,TierFleet fleet,TrafficActor actor){
  if(!v||(!player&&!v.gameObject.activeInHierarchy))return;
  if(!tracked.TryGetValue(v,out var b)){
   b=new Body{vehicle=v};tracked.Add(v,b);
   var car=v as CarVehicle;
   b.half=car?new Vector2(car.bodyExtents.x,car.bodyExtents.z):new Vector2(.31f,mode=="scooter"?.975f:.625f);
   b.center=car?new Vector2(car.bodyCenter.x,car.bodyCenter.z):new Vector2(0,(v.frontContact.z+v.rearContact.z)*.5f);
   b.radius=b.half.magnitude;
  }
  if(b.seen)return;b.seen=true;b.player=player;b.actor=actor;b.fleet=fleet;b.mode=mode;
  b.halfHeight=mode=="car"?.62f:(actor||player?.85f:.58f);
  b.mass=mode=="car"?1450:mode=="scooter"?(actor||player?200:115):(actor||player?100:25);
  b.inertia=b.mass*(b.half.x*b.half.x+b.half.y*b.half.y)/3;
  b.broadRadius=b.radius+b.center.magnitude;
  bodies.Add(b);
 }
 static void Remember(Body b){b.last=Horizontal(b.vehicle.transform.position);b.lastYaw=b.vehicle.transform.eulerAngles.y*Mathf.Deg2Rad;b.lastHeight=b.vehicle.transform.position.y;b.initialized=true;}

 static float Radius(Body b,Vector2 axis)=>Mathf.Abs(Vector2.Dot(b.Right,axis))*b.half.x+Mathf.Abs(Vector2.Dot(b.Forward,axis))*b.half.y;
 static bool Axis(Body a,Body b,Vector2 axis,Vector2 delta,ref Vector2 normal,ref float depth){
  float separation=Vector2.Dot(delta,axis),overlap=Radius(a,axis)+Radius(b,axis)-Mathf.Abs(separation);
  if(overlap<=0)return false;if(overlap<depth){depth=overlap;normal=separation>=0?axis:-axis;}return true;
 }
 // Support face point closest to the other centre: centred hits cause no arbitrary spin.
 static Vector2 FacePoint(Body b,Vector2 outward,Vector2 other){
  float x=Vector2.Dot(outward,b.Right),z=Vector2.Dot(outward,b.Forward);
  return b.Center+b.Right*(Mathf.Abs(x)>.001f?Mathf.Sign(x)*b.half.x:Mathf.Clamp(Vector2.Dot(other-b.Center,b.Right),-b.half.x,b.half.x))
   +b.Forward*(Mathf.Abs(z)>.001f?Mathf.Sign(z)*b.half.y:Mathf.Clamp(Vector2.Dot(other-b.Center,b.Forward),-b.half.y,b.half.y));
 }
 static bool Contact(Body a,Body b,out Vector2 normal,out float depth,out Vector2 point){
  normal=Vector2.zero;depth=float.PositiveInfinity;point=Vector2.zero;var delta=b.Center-a.Center;
  if(!Axis(a,b,a.Right,delta,ref normal,ref depth)||!Axis(a,b,a.Forward,delta,ref normal,ref depth)||!Axis(a,b,b.Right,delta,ref normal,ref depth)||!Axis(a,b,b.Forward,delta,ref normal,ref depth))return false;
  point=(FacePoint(a,normal,b.Center)+FacePoint(b,-normal,a.Center))*.5f;return true;
 }
 void Resolve(Body a,Body b,Vector2 normal,float depth,Vector2 point){
  float ia=1/a.mass,ib=1/b.mass,total=ia+ib;
  var correction=normal*Mathf.Max(0,depth-.002f)*.85f/total;
  var pa=a.position-correction*ia;var pb=b.position+correction*ib;
  if(CanMove(a,a.position,pa))a.position=pa;
  if(CanMove(b,b.position,pb))b.position=pb;
  var ra=point-a.Center;var rb=point-b.Center;
  float relative=Vector2.Dot(PointVelocity(b,rb)-PointVelocity(a,ra),normal);if(relative>=0)return;
  float ca=Cross(ra,normal),cb=Cross(rb,normal);
  float impulse=-(1+(relative<-.75f?Restitution:0))*relative/(total+ca*ca/a.inertia+cb*cb/b.inertia);
  Apply(a,-normal*impulse,ra);Apply(b,normal*impulse,rb);
  var tangent=new Vector2(-normal.y,normal.x);float ta=Cross(ra,tangent),tb=Cross(rb,tangent);
  float friction=-Vector2.Dot(PointVelocity(b,rb)-PointVelocity(a,ra),tangent)/(total+ta*ta/a.inertia+tb*tb/b.inertia);
  friction=Mathf.Clamp(friction,-impulse*Friction,impulse*Friction);
  Apply(a,-tangent*friction,ra);Apply(b,tangent*friction,rb);
  if(impulse>20){a.contact=b.contact=true;if(a.actor)a.actor.impactRecovery=.7f;if(b.actor)b.actor.impactRecovery=.7f;}
 }
 static void Apply(Body b,Vector2 impulse,Vector2 arm){
  var dv=impulse/b.mass;b.velocity+=dv;b.kick+=dv;
  b.angular=Mathf.Clamp(b.angular+Cross(arm,impulse)/b.inertia,-4,4);
  b.lean=Mathf.Clamp(b.lean+Vector2.Dot(dv,b.Right)*2,-18,18);
 }
 bool CanMove(Body b,Vector2 from,Vector2 to){
  var delta=to-from;if(delta.sqrMagnitude<1e-8f)return true;
  var world=game.world;if(!world.Contains(to.x,-to.y)||!world.HasGround(to.x,-to.y)||!world.Driveable(to.x,-to.y,b.height))return false;
  if(Mathf.Abs(world.GroundHeight(to.x,-to.y,b.height)-world.GroundHeight(from.x,-from.y,b.height))>.4f+delta.magnitude*.65f)return false;
  return !SceneryBlocked(b,from,to,out _);
 }
 bool SceneryBlocked(Body b,Vector2 from,Vector2 to,out float distance){return SceneryCollision.Box(new Vector3(from.x,b.height,from.y),new Vector3(to.x,b.height,to.y),new Vector3(b.center.x,b.halfHeight+.08f,b.center.y),new Vector3(b.half.x*.9f,Mathf.Max(.1f,b.halfHeight-.08f),b.half.y*.9f),Quaternion.Euler(0,b.yaw*Mathf.Rad2Deg,0),b.vehicle.transform,out distance);}

 void Commit(Body b,float dt){
  var original=Horizontal(b.vehicle.transform.position);var shift=b.position-original;
  float yawShift=Mathf.DeltaAngle(b.vehicle.transform.eulerAngles.y,b.yaw*Mathf.Rad2Deg);
  bool displaced=shift.sqrMagnitude>.000001f||Mathf.Abs(yawShift)>.001f;
  if(b.player&&b.mode=="car"){
   var s=game.car;s.x=b.position.x;s.z=-b.position.y;s.heading=b.yaw;
   var impulseVelocity=b.velocity-b.baseVelocity;s.vx+=impulseVelocity.x;s.vz-=impulseVelocity.y;if(b.recovered){s.vx=s.vz=s.speed=s.verticalVelocity=0;s.altitude=b.height;s.airborne=false;}
   s.speed=Vector2.Dot(new Vector2(s.vx,-s.vz),b.Forward);
   if(displaced&&!s.airborne)s.altitude=game.world.GroundHeight(s.x,s.z,s.altitude)+.04f;
   s.rollVelocity=Mathf.Clamp(s.rollVelocity+b.lean*.01f,-2,2);
   // Translational momentum now belongs to CarState, do not apply it twice next frame.
   b.kick=Vector2.zero;
  }else if(b.player){
   var s=game.scooter;s.x=b.position.x;s.z=-b.position.y;s.heading=b.yaw;
   var impulseVelocity=b.velocity-b.baseVelocity;float forwardChange=Vector2.Dot(impulseVelocity,b.Forward);
   float prior=s.speed;s.speed=Mathf.Max(0,s.speed+forwardChange);b.kick-=b.Forward*(s.speed-prior);
   if(b.recovered){s.speed=s.verticalVelocity=0;s.altitude=s.contactHeight=b.height;s.airborne=false;}
   if(displaced&&!s.airborne){s.altitude=game.world.GroundHeight(s.x,s.z,s.altitude)+.04f;s.contactHeight=s.altitude;}
   s.leanVelocity=Mathf.Clamp(s.leanVelocity+b.lean*.015f,-2,2);
  }else{
   var p=b.vehicle.transform.position;p.x=b.position.x;p.z=b.position.y;
   if(displaced)p.y=game.world.GroundHeight(p.x,-p.z,p.y)+.04f;
   var rotation=b.vehicle.transform.eulerAngles;rotation.y=b.yaw*Mathf.Rad2Deg;
   b.vehicle.transform.SetPositionAndRotation(p,Quaternion.Euler(rotation));
   if(b.actor){
    b.actor.impactOffset+=new Vector3(shift.x,0,shift.y);b.actor.impactYaw+=yawShift;b.actor.impactLean=b.lean;
    if(b.contact){b.actor.speed=0;b.actor.smoothVelocity=Vector3.zero;b.kick=b.velocity;}
    // Road following resumes gently instead of teleporting an impacted driver to their lane.
    if(b.actor.impactRecovery<=0&&b.kick.sqrMagnitude<.25f){
     var correction=Vector3.MoveTowards(b.actor.impactOffset,Vector3.zero,dt*.8f)-b.actor.impactOffset;
     if(CanMove(b,b.position,b.position+Horizontal(correction))){b.actor.impactOffset+=correction;b.vehicle.transform.position+=correction;}
     float next=Mathf.MoveTowards(b.actor.impactYaw,0,dt*25);b.vehicle.transform.Rotate(0,next-b.actor.impactYaw,0,Space.World);b.actor.impactYaw=next;
    }
    b.actor.Pose(0);
   }else if(b.fleet&&displaced)b.fleet.RecordImpact(b.vehicle);
  }
  // Tyres scrub lateral momentum; parked brakes bring a pushed vehicle to rest.
  float damping=b.player?3.5f:b.actor?1.8f:2.2f;
  b.kick*=Mathf.Exp(-damping*dt);b.angular*=Mathf.Exp(-3*dt);b.lean*=Mathf.Exp(-5*dt);
  if(b.kick.sqrMagnitude<.0004f)b.kick=Vector2.zero;if(Mathf.Abs(b.angular)<.002f)b.angular=0;
 }
}
}
