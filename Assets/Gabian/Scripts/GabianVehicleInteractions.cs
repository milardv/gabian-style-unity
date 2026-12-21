using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
public partial class GabianGame {
 readonly List<CarVehicle> ownedCars=new List<CarVehicle>();public IEnumerable<CarVehicle> OwnedCars=>ownedCars;
 readonly Collider[] exitContacts=new Collider[48];
 struct RideChoice {public string mode;public Component target;public float distance;}
 RideChoice NearestRide(){var best=new RideChoice{distance=4.5f};if(vehicle!="human"||!foot||foot.airborne)return best;var p=foot.transform.position;
  void Offer(string mode,Component target){if(!target||!target.gameObject.activeInHierarchy||AgentVehicleOccupant.IsOccupied(target))return;var collider=target.GetComponent<Collider>();var point=collider&&collider.enabled?collider.ClosestPoint(p):target.transform.position;if(Mathf.Abs(point.y-p.y)>3)return;float distance=Vector3.Distance(point,p);if(distance>=best.distance)return;var from=p+Vector3.up;var to=point+Vector3.up;if(Physics.Linecast(from,to,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&!hit.collider.transform.IsChildOf(target.transform)&&!hit.collider.transform.IsChildOf(foot.transform))return;best=new RideChoice{mode=mode,target=target,distance=distance};}
  foreach(var c in ownedCars)Offer("car",c);if(mustang)Offer("car",mustang);foreach(var v in tierFleet.ParkedVehicles)Offer("tier",v);foreach(var v in vespaFleet.ParkedVehicles)Offer("scooter",v);if(cityTraffic)foreach(var actor in cityTraffic.Actors)if(actor)Offer(actor.mode,actor.vehicle);if(PlaneNearby)Offer("plane",aircraftRig);if(marine){var boat=marine.NearbyBoat(p);if(boat)Offer("boat",boat);}return best;
 }
 string InteractionPrompt(){if(vehicle=="plane")return aircraft!=null&&!aircraft.onGround?"S’éjecter · E":"Sortir de l’avion · E";if(vehicle=="parachute")return chuteDeployed?"Parachute · ← / → diriger":"Ouvrir le parachute · E / Espace";if(vehicle=="car"||vehicle=="tier"||vehicle=="scooter"||vehicle=="boat"||vehicle=="sailboat")return "Sortir du véhicule · E";var ride=NearestRide();return ride.target?"Prendre "+(ride.mode=="car"?"la voiture":ride.mode=="scooter"?"la Vespa":ride.mode=="tier"?"la TIER":ride.mode=="boat"?"le bateau":"l’avion")+" · E":"";}
 bool TryEnterNearestRide(){var choice=NearestRide();if(!choice.target)return false;var tier=choice.target as TierVehicle;if(tier&&cityTraffic)cityTraffic.Claim(tier);
  if(choice.mode=="car"){var next=choice.target as CarVehicle;if(!next)return false;if(!ownedCars.Contains(next))ownedCars.Add(next);mustang=next;SelectCar();return true;}
  if(choice.mode=="tier"||choice.mode=="scooter"){var fleet=choice.mode=="tier"?tierFleet:vespaFleet;fleet.Adopt(tier);if(choice.mode=="tier"){InteractTier("");return true;}if(!fleet.Mount())return false;if(scooterArt&&scooterArt!=tier.transform&&!fleet.IsParked(scooterArt.GetComponent<TierVehicle>()))Destroy(scooterArt.gameObject);scooterArt=tier.transform;var p=tier.transform.position;scooter=new ScooterState{x=p.x,z=-p.z,altitude=p.y,heading=tier.transform.eulerAngles.y*Mathf.Deg2Rad};vehicle="scooter";foot.RideVespa(tier);ResetRideInput();SyncRidingState(p,scooter.heading);world.SetFootPhysics(false);notice="Vespa · E pour sortir à tout moment";return true;}
  if(choice.mode=="plane"){BoardAircraft();return true;}if(choice.mode=="boat"){BoardBoat((HarborVessel)choice.target);return true;}return false;
 }
 void ResetRideInput(){touchTurn=touchClimb=0;lookYaw=lookPitch=0;nitro=boost=drifting=spray=wheelie=glide=planeBrake=false;touchTrim=touchTilt=0;accumulator=0;state.collided=false;}
 void SyncRidingState(Vector3 p,float heading){state=new FlightState{x=p.x,z=-p.z,altitude=p.y,heading=heading};}
 bool FreeExit(Transform root,float halfWidth,bool water,out Vector3 exit){foreach(float side in new[]{1f,-1f})foreach(float extra in new[]{.9f,1.5f,2.4f})foreach(float forward in new[]{0f,-1.8f,1.8f}){var p=root.position+root.right*side*(halfWidth+extra)+root.forward*forward;if(!world.Contains(p.x,-p.z)||!world.HasGround(p.x,-p.z))continue;bool wet=world.IsWater(p.x,-p.z);if(wet&&!water)continue;p.y=wet?MarineWater.Level(world,p.x,-p.z)+.1f:world.GroundHeight(p.x,-p.z,root.position.y)+.08f;if(!wet&&Mathf.Abs(p.y-root.position.y)>3)continue;bool blocked=false;int count=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.43f,p+Vector3.up*1.4f,.26f,exitContacts,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);for(int i=0;i<count;i++){var c=exitContacts[i];if(SceneryCollision.IsSelf(c,root)||SceneryCollision.IsSelf(c,foot.transform)||SceneryCollision.IsSea(c))continue;blocked=true;break;}if(blocked)continue;exit=p;return true;}exit=Vector3.zero;return false;}
 void StandAfterExit(Vector3 p,float heading){if(aboard)DetachShip();vehicle="human";foot.gameObject.SetActive(true);foot.Spawn(p.x,-p.z,p.y,heading);foot.swimming=world.IsWater(p.x,-p.z)&&!world.TryRoadLevel(p.x,-p.z,p.y,out _,out _);world.SetFootPhysics(true);SyncRidingState(p,heading);ResetRideInput();notice=foot.swimming?"À l’eau · flèches pour nager vers le quai":"À pied · approche d’un véhicule puis E pour le prendre";}
 bool ExitCurrentRide(){if(vehicle=="parachute"){DeployParachute();return true;}if(vehicle=="plane"){LeaveAircraft();return true;}Transform root=null;float half=.5f;bool water=false;string previous=vehicle;
  if(vehicle=="car"&&mustang){root=mustang.transform;half=mustang.bodyExtents.x;}
  else if(vehicle=="scooter"&&vespaFleet.active)root=vespaFleet.active.transform;
  else if(vehicle=="tier"&&tierFleet.active)root=tierFleet.active.transform;
  else if(vehicle=="boat"&&marine.ActiveBoat){root=marine.ActiveBoat.transform;half=marine.ActiveModel.width*.5f;water=true;}
  else if(vehicle=="sailboat"){root=boatArt;half=1.2f;water=true;}
  if(!root)return false;float heading=state.heading;bool found=FreeExit(root,half,water,out var point);var fallback=root.position+Vector3.up*3;
  if(previous=="car")ParkCar();if(previous=="scooter")ParkVespa();if(previous=="tier")tierFleet.ParkForTransition();if(previous=="boat")marine.ReleaseBoat();
  if(previous=="sailboat"){LeaveSailboatArt();sailState.vx=sailState.vz=sailState.speed=0;}
  if(found)StandAfterExit(point,heading);else BeginParachuteDrop(fallback,Vector3.zero,heading,false);return true;
 }
 // Leave the visible sailboat in place and make it boardable again through the fleet.
 void LeaveSailboatArt(){marine.AdoptSailboat(boatArt.gameObject,sailState);if(historicSloopPrefab){var replacement=Instantiate(historicSloopPrefab);boatArt=replacement.transform;historicSloop=replacement.GetComponent<HistoricSloop>();if(historicSloop)historicSloop.Initialize();}else{boatArt=VehicleArt.Boat(white,grey,black,out boom,out sailMesh);historicSloop=null;}boatArt.gameObject.SetActive(false);sailCollisionReady=false;}
}
}
