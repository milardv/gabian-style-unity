using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GabianStyle {
public sealed partial class GabianAgents {
 public void CarryGondola(TransporterBridge bridge,Vector3 delta){foreach(var r in residents.Values)if(r.spawned&&r.rideKind=="human"&&bridge.OnGondola(r.foot)){bool enabled=r.foot.body.enabled;r.foot.body.enabled=false;r.foot.transform.position+=delta;r.foot.body.enabled=enabled;}}
 readonly Dictionary<string,Component> vehicleChoices=new Dictionary<string,Component>();
 string VehicleId(Component c)=>"vehicle-"+c.GetEntityId();
 bool PlayerOwns(Component c)=>c&&(c==game.mustang&&game.vehicle=="car"||c==game.tierFleet?.active||c==game.vespaFleet?.active||c==game.marine?.ActiveBoat||c==game.aircraftRig&&game.vehicle=="plane");
 string Kind(Component c){if(c is CarVehicle)return "car";if(c is HarborVessel)return "boat";if(c is AircraftRig)return "plane";if(c is TierVehicle tier){if(game.tierFleet&&game.tierFleet.IsParked(tier))return "tier";var actor=tier.GetComponent<TrafficActor>();return actor?actor.mode:"scooter";}return "human";}
 VehicleOption[] VehicleOptions(Resident r){
  var list=new List<VehicleOption>();var p=r.foot.transform.position;
  IEnumerable<Component> candidates=FindObjectsByType<TierVehicle>().Cast<Component>();
  if(game.marine)candidates=candidates.Concat(game.marine.AgentBoats.Cast<Component>());
  if(game.aircraftRig&&game.aircraft!=null&&game.aircraft.onGround&&!game.aircraft.crashed)candidates=candidates.Append(game.aircraftRig);
  foreach(var c in candidates){if(!c||!c.gameObject.activeInHierarchy)continue;float distance=Vector3.Distance(p,c.transform.position);var collider=c.GetComponent<Collider>();if(collider&&collider.enabled)distance=Vector3.Distance(p,collider.ClosestPoint(p));if(distance>45)continue;var id=VehicleId(c);vehicleChoices[id]=c;string kind=Kind(c);list.Add(new VehicleOption{id=id,name=kind=="car"?"Mustang":kind=="tier"?"TIER":kind=="boat"?"Bateau "+((HarborVessel)c).model:kind=="plane"?"Avion":"Vespa",kind=kind,distance=distance,occupied=PlayerOwns(c)||AgentVehicleOccupant.IsOccupied(c)});}
  if(vehicleChoices.Count>256)foreach(var id in vehicleChoices.Where(e=>!e.Value).Select(e=>e.Key).ToArray())vehicleChoices.Remove(id);
  return list.OrderBy(v=>v.distance).Take(8).ToArray();
 }
 string[] Capabilities(Resident r){
  if(r.rideKind=="human")return new[]{"explore","move","follow","walk","run","jump","spray","enter","interact","swim","wait","speak"};
  if(r.rideKind=="tier")return new[]{"drive","nitro","brake","reverse","wheelie","exit","wait","speak"};
  if(r.rideKind=="boat")return new[]{"drive","nitro","brake","reverse","exit","wait","speak"};
  if(r.rideKind=="plane")return new[]{"drive","takeoff","land","brake","exit","wait","speak"};
  return new[]{"drive","nitro","drift","brake","reverse","exit","wait","speak"};
 }
 void NextOrder(Resident r){
  r.order=null;r.corners=new Vector3[0];r.corner=0;r.repathAt=0;r.orderElapsed=0;r.goal=null;r.result="";
  if(r.orders.Count==0){r.mode="wait";HaltVehicle(r);Result(r,"Séquence terminée");return;}
  var o=r.orders.Dequeue();r.order=o;o.seconds=Mathf.Clamp(o.seconds,1,60);o.turn=Mathf.Clamp(o.turn,-1,1);r.target=o.target??"";r.mode=o.action;r.status="Exécute : "+o.action;
  if(!Capabilities(r).Contains(o.action)){FailOrder(r,"Action impossible en "+r.rideKind+" : "+o.action);return;}
  if(o.action=="move"||o.action=="run"||o.action=="follow"||o.action=="walk"||o.action=="explore"||o.action=="enter"){
   if(o.action=="enter"){
    if(!vehicleChoices.TryGetValue(r.target,out var vehicle)||!vehicle||PlayerOwns(vehicle)||AgentVehicleOccupant.IsOccupied(vehicle)){FailOrder(r,"Véhicule occupé ou perdu de vue");return;}
    var p=vehicle.transform.position;o.seconds=Mathf.Max(o.seconds,Mathf.Min(60,Vector3.Distance(p,r.foot.transform.position)/2.1f+5));if(!Sample(p+vehicle.transform.right*(vehicle is CarVehicle?2.3f:1.4f),6,out var spot)&&!Sample(p,6,out spot)){FailOrder(r,"Accès au véhicule introuvable");return;}r.goal=new Destination{name="Véhicule",x=spot.x,y=spot.y,z=-spot.z};r.mode="move";
   }else if(o.action=="follow")r.mode="follow";
   else if(!string.IsNullOrEmpty(r.target)&&r.known.TryGetValue(r.target,out var goal)){r.goal=goal;r.mode="move";}
   else if(!string.IsNullOrEmpty(r.target)){
    Vector3 point;bool found=false;point=Vector3.zero;
    if(vehicleChoices.TryGetValue(r.target,out var vehicle)&&vehicle){point=vehicle.transform.position+vehicle.transform.right*2;found=true;}
    else if(r.target=="player"){point=new Vector3(game.state.x,game.state.altitude,-game.state.z);found=true;}
    else if(residents.TryGetValue(r.target,out var other)&&other.spawned){point=other.foot.transform.position;found=true;}
    if(!found||!Sample(point,6,out var spot)){FailOrder(r,"Lieu perdu de vue");return;}r.goal=new Destination{name="Cible proche",x=spot.x,y=spot.y,z=-spot.z};r.mode="move";
   }
   else r.mode="explore";
  }
  if(o.action=="interact"){if(!game.transporter||!game.transporter.Interact(r.foot)){FailOrder(r,"Aucune interaction disponible ici");return;}NextOrder(r);return;}
  if(o.action=="jump"){r.foot.Jump();r.wasJumping=true;}
 }
 void FailOrder(Resident r,string reason){r.orders.Clear();r.order=null;r.mode="wait";r.corners=new Vector3[0];HaltVehicle(r);Result(r,reason);}
 void Execute(Resident r,float dt){
  if(r.claimed==null&&r.rideKind!="human"){r.ride=null;r.boat=null;r.rideKind="human";var p=r.foot.transform.position;r.foot.Spawn(p.x,-p.z,p.y,r.foot.heading);FailOrder(r,"Véhicule disparu");return;}
  var o=r.order;if(o==null){if(r.rideKind=="human")Move(r,dt);else HaltVehicle(r);return;}
  r.orderElapsed+=dt;
  if(o.action=="enter"){
   if(!vehicleChoices.TryGetValue(r.target,out var vehicle)||!vehicle||PlayerOwns(vehicle)||AgentVehicleOccupant.IsOccupied(vehicle)){FailOrder(r,"Véhicule pris par quelqu’un d’autre");return;}
   var col=vehicle.GetComponent<Collider>();float distance=col?Vector3.Distance(r.foot.transform.position,col.ClosestPoint(r.foot.transform.position)):Vector3.Distance(r.foot.transform.position,vehicle.transform.position);
   if(distance<=4.5f){if(EnterVehicle(r,vehicle)){NextOrder(r);return;}FailOrder(r,"Embarquement refusé");return;}
  }
  if(o.action=="exit"){
   HaltVehicle(r);if(ExitVehicle(r)){NextOrder(r);return;}if(r.orderElapsed>8){FailOrder(r,"Aucune sortie libre autour du véhicule");return;}return;
  }else if(r.rideKind!="human")DriveVehicle(r,o,dt);
  else if(o.action=="spray"){
   r.foot.Step(0,o.turn,false,true,dt,game.world);if(r.foot.painter)r.foot.painter.Spray(r.foot.transform.position+Vector3.up*1.35f,r.foot.transform.forward);
  }else if(o.action=="interact"){if(!game.transporter||!game.transporter.Interact(r.foot)){FailOrder(r,"Aucune interaction disponible ici");return;}NextOrder(r);return;}
  if(o.action=="jump"){
   r.foot.Step(0,0,false,false,dt,game.world);if(r.orderElapsed>.3f&&!r.foot.airborne){NextOrder(r);return;}
  }else if(o.action=="swim"){
   if(!r.foot.swimming){FailOrder(r,"Le personnage n’est pas dans l’eau");return;}r.foot.Step(1,o.turn,false,false,dt,game.world);
  }else Move(r,dt);
  if(r.order!=o)return;
  if(r.resultSeq>0&&!string.IsNullOrEmpty(r.result)&&r.mode=="wait"&&o.action!="wait"&&o.action!="enter"){NextOrder(r);return;}
  if(r.result.StartsWith("Obstacle")||r.result.StartsWith("Aucun passage")){FailOrder(r,r.result);return;}
  // Exploration without a next instruction keeps running entirely in the motor.
  if((o.action=="explore"||o.action=="wait")&&r.orders.Count==0)return;
  if(r.orderElapsed>=o.seconds){if(o.action=="enter"){FailOrder(r,"Véhicule non atteint dans le temps imparti");return;}if(o.action=="move"||o.action=="run"&&r.goal!=null){FailOrder(r,"Cible non atteinte : observer avant de poursuivre");return;}NextOrder(r);}
 }
 bool EnterVehicle(Resident r,Component c){
  if(PlayerOwns(c)||AgentVehicleOccupant.IsOccupied(c))return false;
  if(c is HarborVessel boat){if(!game.marine.AgentTakeBoat(boat))return false;r.boat=boat;r.rideKind="boat";r.foot.body.enabled=false;}
  else if(c is AircraftRig){if(game.aircraft==null||!game.aircraft.onGround)return false;r.rideKind="plane";r.foot.body.enabled=false;}
  else if(c is TierVehicle tier){
   string kind=Kind(tier);if(game.cityTraffic)game.cityTraffic.Claim(tier);if(game.tierFleet)game.tierFleet.ClaimForAgent(tier);if(game.vespaFleet)game.vespaFleet.ClaimForAgent(tier);r.ride=tier;r.rideKind=kind;var p=tier.transform.position;float heading=tier.transform.eulerAngles.y*Mathf.Deg2Rad;
   if(tier is CarVehicle car){game.RegisterAgentCar(car);r.car=new CarState{x=p.x,z=-p.z,altitude=p.y,heading=heading};r.foot.RideCar(car);}else{r.scooter=new ScooterState{x=p.x,z=-p.z,altitude=p.y,heading=heading};if(kind=="tier")r.foot.Ride(tier);else r.foot.RideVespa(tier);}
  }else return false;
  r.last=c.transform.position;r.stuckAt=Time.time;r.claimed=c;var seat=c.GetComponent<AgentVehicleOccupant>();if(!seat)seat=c.gameObject.AddComponent<AgentVehicleOccupant>();seat.agentId=r.config.id;r.corners=new Vector3[0];r.foot.painter?.Flush();return true;
 }
 void HaltVehicle(Resident r){
  if(r.car!=null)r.car.vx=r.car.vz=r.car.speed=r.car.throttle=0;
  if(r.scooter!=null)r.scooter.speed=r.scooter.throttle=r.scooter.nitroPower=0;
  if(r.boat&&game.marine)game.marine.AgentBrake(r.boat);
  if(r.rideKind=="plane"&&game.aircraft!=null){game.aircraft.throttle=0;game.aircraft.speed=0;}
 }
 void ReleaseVehicle(Resident r){
  HaltVehicle(r);if(r.claimed){var seat=r.claimed.GetComponent<AgentVehicleOccupant>();if(seat)seat.agentId="";}
  if(r.boat&&game.marine)game.marine.AgentReleaseBoat(r.boat);
  if(r.ride&&r.rideKind=="tier"&&game.tierFleet)game.tierFleet.ReturnFromAgent(r.ride);
  if(r.ride&&r.rideKind=="scooter"&&game.vespaFleet)game.vespaFleet.ReturnFromAgent(r.ride);
  r.claimed=null;r.ride=null;r.boat=null;r.rideKind="human";
 }
 bool ExitVehicle(Resident r){
  if(!r.claimed)return true;var root=r.claimed.transform;var contacts=new Collider[48];
  foreach(float side in new[]{1f,-1f})foreach(float extra in new[]{1f,2f,3.5f}){
   float width=r.ride is CarVehicle car?car.bodyExtents.x:r.boat?game.marine.AgentWidth(r.boat)*.5f:.6f;
   var p=root.position+root.right*side*(width+extra);if(!game.world.HasGround(p.x,-p.z)||!game.world.Contains(p.x,-p.z))continue;bool water=game.world.IsWater(p.x,-p.z);if(water&&r.rideKind!="boat")continue;
   p.y=water?MarineWater.Level(game.world,p.x,-p.z)+.1f:game.world.GroundHeight(p.x,-p.z,root.position.y)+.08f;if(!water&&Mathf.Abs(p.y-root.position.y)>3)continue;
   int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.43f,p+Vector3.up*1.4f,.26f,contacts,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);bool blocked=false;for(int i=0;i<n;i++){var c=contacts[i];if(SceneryCollision.IsSelf(c,root)||SceneryCollision.IsSelf(c,r.foot.transform)||SceneryCollision.IsSea(c))continue;blocked=true;break;}if(blocked)continue;
   float heading=root.eulerAngles.y*Mathf.Deg2Rad;ReleaseVehicle(r);r.foot.Spawn(p.x,-p.z,p.y,heading);r.foot.swimming=water;return true;
  }return false;
 }
 void DriveVehicle(Resident r,Order o,float dt){
  float turn=o.turn;float throttle=o.action=="wait"||o.action=="brake"?0:o.action=="reverse"?-1:1;bool boost=o.action=="nitro",drift=o.action=="drift";
  var p=r.claimed.transform.position;
  if(!string.IsNullOrEmpty(o.target)&&o.target!=VehicleId(r.claimed)&&r.known.TryGetValue(o.target,out var goal)){
   var delta=goal.Position-p;float distance=new Vector2(delta.x,delta.z).magnitude;if(distance<3){NextOrder(r);return;}float angle=Mathf.DeltaAngle(r.claimed.transform.eulerAngles.y,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);turn=Mathf.Clamp(angle/35,-1,1);if(Mathf.Abs(angle)>65)throttle=.25f;
  }
  float brake=o.action=="brake"||o.action=="wait"?1:throttle<0?1:0;
  // Local reflex: brake and steer away from a visible obstacle, no strategy call.
  if(throttle>0&&Physics.SphereCast(p+Vector3.up*.9f,r.rideKind=="car"?.65f:.25f,r.claimed.transform.forward,out var hit,Mathf.Max(3,(r.car?.speed??r.scooter?.speed??0)*.8f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&!hit.transform.IsChildOf(r.claimed.transform)&&!hit.transform.IsChildOf(r.foot.transform)&&hit.normal.y<.5f){brake=1;throttle=0;turn=Vector3.Dot(hit.normal,r.claimed.transform.right)>=0?1:-1;}
  if(r.ride is CarVehicle car){CarPhysics.Step(r.car,car,Mathf.Max(0,throttle),brake,turn,drift,boost,dt,game.world);car.transform.SetPositionAndRotation(new Vector3(r.car.x,r.car.altitude,-r.car.z),Quaternion.Euler(-r.car.pitch*Mathf.Rad2Deg,r.car.heading*Mathf.Rad2Deg,-r.car.roll*Mathf.Rad2Deg));car.Animate(r.car.speed,r.car.steering,dt);}
  else if(r.ride){if(r.rideKind=="tier")TierWheelie.Step(r.scooter,r.ride,o.action=="wheelie",Mathf.Max(0,throttle),brake,turn,drift,boost,dt,game.world);else VehicleModels.Scooter(r.scooter,Mathf.Max(0,throttle),brake,turn,drift,boost,dt,game.world,r.ride.Wheelbase,r.ride.rearContact.z);
   var s=r.scooter;r.ride.transform.SetPositionAndRotation(new Vector3(s.x,r.rideKind=="tier"?TierWheelie.VisualAltitude(s,r.ride):s.altitude,-s.z),Quaternion.Euler(-(s.pitch+(r.rideKind=="tier"?s.wheelieAngle:0))*Mathf.Rad2Deg,s.heading*Mathf.Rad2Deg,-s.lean*Mathf.Rad2Deg));}
  else if(r.boat)game.marine.AgentDrive(r.boat,throttle,turn,dt,boost);
  else if(r.rideKind=="plane"){var s=game.aircraft;s.engineOn=throttle>0;s.throttle=Mathf.Max(0,throttle);float pull=o.action=="takeoff"?.65f:o.action=="land"?(s.altitude-game.world.GroundHeight(s.x,s.z)>12?-.2f:.08f):0;if(o.action=="land"){s.throttle=.15f;s.gearTarget=1;s.flapsTarget=1;}AircraftPhysics.Step(s,turn,pull,brake>0||o.action=="land"&&s.onGround,dt,game.world.GroundHeight(s.x,s.z,s.altitude),game.world.IsWater(s.x,s.z),game.aircraftRig.restHeight);var next=new Vector3(s.x,s.altitude,-s.z);var orientation=Quaternion.Euler(-s.pitch*Mathf.Rad2Deg,s.heading*Mathf.Rad2Deg,-s.roll*Mathf.Rad2Deg);if(SceneryCollision.Box(p,next,game.aircraftRig.contactCenter,game.aircraftRig.contactSize*.45f,orientation,game.aircraftRig.transform,out _,false)){s.x=p.x;s.z=-p.z;s.altitude=p.y;s.crashed=true;}if(s.crashed){FailOrder(r,"Avion accidenté");return;}game.aircraftRig.transform.SetPositionAndRotation(new Vector3(s.x,s.altitude,-s.z),orientation);game.aircraftRig.Apply(s,true,dt);}
  var root=r.claimed.transform;r.foot.transform.SetPositionAndRotation(r.ride&&r.ride.deck?r.ride.deck.position:r.boat?game.marine.AgentPilot(r.boat):root.position+Vector3.up,root.rotation);r.foot.heading=root.eulerAngles.y*Mathf.Deg2Rad;
  if((root.position-r.last).sqrMagnitude>.5f){r.last=root.position;r.stuckAt=Time.time;}else if(throttle>0&&Time.time-r.stuckAt>10){FailOrder(r,"Conduite bloquée : nouvelle stratégie nécessaire");r.stuckAt=Time.time;}
 }
}
}
