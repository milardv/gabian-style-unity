using System.Collections;using UnityEngine;using UnityEngine.InputSystem;
namespace GabianStyle {
public partial class GabianGame {
 public AircraftState aircraft;public AircraftRig aircraftRig;bool planeBrake;readonly Collider[] aircraftContacts=new Collider[64];readonly RaycastHit[] aircraftSweep=new RaycastHit[64];
 bool PlaneNearby=>vehicle=="human"&&aircraftRig&&!AgentVehicleOccupant.IsOccupied(aircraftRig)&&aircraft!=null&&aircraft.onGround&&!aircraft.crashed&&foot&&(aircraftRig.GetComponent<Collider>().ClosestPoint(foot.transform.position)-foot.transform.position).sqrMagnitude<16;
 // East grass straight at Borély, registered against the AMP orthophoto and IGN ground.
 public static readonly Vector2 AircraftDeparture=new Vector2(928.56f,4481.85f);
 public const float AircraftDepartureHeading=-.353198f;
 public void SelectAircraft(){if(sectorLoading)return;if(AgentVehicleOccupant.IsOccupied(aircraftRig)){notice="Cet avion est piloté par un habitant";return;}StartCoroutine(PrepareAircraftDeparture());}
 IEnumerator PrepareAircraftDeparture(){
  if(!aircraftRig){var prefab=Resources.Load<GameObject>("AvionSaintExupery");if(!prefab){notice="Le modèle de l’avion manque";yield break;}aircraftRig=Instantiate(prefab).GetComponent<AircraftRig>();aircraftRig.Initialize();}
  if(transporter)transporter.ReleasePassenger();if(vehicle=="boat")marine.ReleaseBoat();if(aboard)DetachShip();ParkCar();ParkVespa();if(tierFleet.active)tierFleet.ParkForTransition();world.SetFootPhysics(false);
  aircraftRig.gameObject.SetActive(false);sectorLoading=true;sector="borely";vehicle="bird";touchTurn=touchClimb=0;nitro=boost=glide=spray=drifting=wheelie=false;accumulator=0;
  state=new FlightState{x=AircraftDeparture.x,z=AircraftDeparture.y,altitude=30,heading=AircraftDepartureHeading};notice="L’avion se prépare à Borély…";
  yield return world.PrepareAt(state.x,state.z);
  sectorLoading=false;if(!world.HasGround(state.x,state.z)||world.IsWater(state.x,state.z)){notice="Le terrain de Borély n’a pas pu se charger";yield break;}
  aircraft=new AircraftState{x=AircraftDeparture.x,z=AircraftDeparture.y,heading=AircraftDepartureHeading,altitude=world.GroundHeight(state.x,state.z)+aircraftRig.restHeight,speed=0,throttle=0,onGround=true,gear=1,gearTarget=1,flaps=.5f,flapsTarget=.5f};
  vehicle="plane";aircraftRig.gameObject.SetActive(true);state.collided=false;planeBrake=false;lookYaw=lookPitch=0;firstPerson=true;paused=false;SyncAircraft();PoseAircraft(0);FollowAircraftCamera(0);
  notice="Borély · avion à l’arrêt · gaz à fond, puis cabre vers 175 km/h";
 }
 void SyncAircraft(){state.x=aircraft.x;state.z=aircraft.z;state.altitude=aircraft.altitude;state.heading=aircraft.heading;state.speed=aircraft.speed;state.pitch=aircraft.pitch;state.roll=aircraft.roll;state.gamma=Mathf.Atan2(aircraft.verticalSpeed,Mathf.Max(1,aircraft.speed));state.nitro=false;state.time=aircraft.time;state.collided=aircraft.crashed;}
 void StepAircraft(FlightInput input,float dt){var k=multiplayerInputBlocked||nativeInputBlocked?null:Keyboard.current;if(k!=null){if(k.equalsKey.isPressed||k.numpadPlusKey.isPressed)aircraft.throttle=Mathf.Min(1,aircraft.throttle+dt*.25f);if(k.minusKey.isPressed||k.numpadMinusKey.isPressed)aircraft.throttle=Mathf.Max(0,aircraft.throttle-dt*.25f);}
  float ground=world.GroundHeight(aircraft.x,aircraft.z);bool water=world.IsWater(aircraft.x,aircraft.z);var before=new Vector3(aircraft.x,aircraft.altitude,-aircraft.z);
  AircraftPhysics.Step(aircraft,input.turn,input.climb,planeBrake||k!=null&&k.spaceKey.isPressed,dt,ground,water,aircraftRig.restHeight);
  if(!world.Contains(aircraft.x,aircraft.z)||!world.HasGround(aircraft.x,aircraft.z)&&!world.IsWater(aircraft.x,aircraft.z)){aircraft.x=before.x;aircraft.z=-before.z;notice="Le prochain quartier arrive…";}
  var next=new Vector3(aircraft.x,aircraft.altitude,-aircraft.z);var orientation=Quaternion.Euler(-aircraft.pitch*Mathf.Rad2Deg,aircraft.heading*Mathf.Rad2Deg,-aircraft.roll*Mathf.Rad2Deg);
  int count=Physics.OverlapBoxNonAlloc(next+orientation*aircraftRig.contactCenter,aircraftRig.contactSize*.45f,aircraftContacts,orientation,~0,QueryTriggerInteraction.Ignore);
  for(int i=0;i<count;i++){var hit=aircraftContacts[i];if(hit.transform.IsChildOf(aircraftRig.transform)||foot&&hit.transform.IsChildOf(foot.transform))continue;var closest=hit.ClosestPoint(next);if(closest.y<next.y-aircraftRig.restHeight+.5f)continue;aircraft.crashed=true;break;}
  var delta=next-before;if(delta.sqrMagnitude>.0001f){int sweeps=Physics.BoxCastNonAlloc(before+orientation*aircraftRig.contactCenter,aircraftRig.contactSize*.45f,delta.normalized,aircraftSweep,orientation,delta.magnitude,~0,QueryTriggerInteraction.Ignore);for(int i=0;i<sweeps;i++){var hit=aircraftSweep[i];if(hit.collider.transform.IsChildOf(aircraftRig.transform)||foot&&hit.collider.transform.IsChildOf(foot.transform))continue;if(hit.point.y<next.y-aircraftRig.restHeight+.5f)continue;aircraft.crashed=true;aircraft.x=before.x;aircraft.z=-before.z;aircraft.altitude=before.y;break;}}
  if(aircraft.onGround){float noseX=aircraft.x+Mathf.Sin(aircraft.heading)*5,noseZ=aircraft.z-Mathf.Cos(aircraft.heading)*5;if(Mathf.Abs(world.GroundHeight(noseX,noseZ)-ground)>1.3f)aircraft.crashed=true;}
  if(aircraft.crashed){aircraft.speed=0;aircraft.throttle=0;notice=water?"L’avion ne peut pas amerrir · R pour repartir":"Atterrissage manqué ou obstacle · R pour repartir";}else if(aircraft.stalled)notice="Décrochage · rends la main et augmente les gaz";
  SyncAircraft();
 }
 void PoseAircraft(float dt){if(!aircraftRig||aircraft==null)return;aircraftRig.transform.SetPositionAndRotation(new Vector3(aircraft.x,aircraft.altitude,-aircraft.z),Quaternion.Euler(-aircraft.pitch*Mathf.Rad2Deg,aircraft.heading*Mathf.Rad2Deg,-aircraft.roll*Mathf.Rad2Deg));aircraftRig.Apply(aircraft,vehicle=="plane",paused?0:dt);}
 void FollowAircraftCamera(float dt){var root=aircraftRig.transform;var pivot=root.TransformPoint(aircraftRig.cockpit);if(firstPerson){flightCamera.transform.SetPositionAndRotation(pivot,root.rotation*Quaternion.Euler(lookPitch,lookYaw,0));}else{var desired=root.position-root.forward*20+Vector3.up*8;flightCamera.transform.position=desired;flightCamera.transform.rotation=Quaternion.LookRotation(root.position+root.forward*10-flightCamera.transform.position,Vector3.up);}flightCamera.fieldOfView=firstPerson?75:65;}
 public void SetAircraftPower(string value){if(vehicle!="plane"||paused||sectorLoading)return;if(float.TryParse(value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var n)&&!float.IsNaN(n)&&!float.IsInfinity(n))aircraft.throttle=Mathf.Clamp01(n/100);}
 public void ToggleAircraftGear(string unused){if(vehicle!="plane"||paused||sectorLoading)return;if(!AircraftPhysics.SetGear(aircraft,aircraft.gearTarget<.5f))notice=aircraft.onGround?"Garde le train sorti au sol":"Ralentis sous 280 km/h avant de sortir le train";}
 public void CycleAircraftFlaps(string unused){if(vehicle!="plane"||paused||sectorLoading)return;float target=aircraft.flapsTarget<.1f?.33f:aircraft.flapsTarget<.9f?1:0;if(!AircraftPhysics.SetFlaps(aircraft,target))notice="Ralentis sous 240 km/h avant de sortir les volets";}
 void LeaveAircraft(){if(!aircraftRig||aircraft==null)return;if(!aircraft.onGround&&aircraft.altitude-world.GroundHeight(aircraft.x,aircraft.z)>3){EjectAircraft();return;}float heading=aircraft.heading;if(FreeExit(aircraftRig.transform,aircraftRig.contactSize.x*.5f,false,out var point)){aircraft.engineOn=false;aircraft.throttle=0;aircraft.speed=0;StandAfterExit(point,heading);notice="À pied · l’avion reste ici · E pour remonter";}else EjectAircraft();}

 void BoardAircraft(){if(!PlaneNearby)return;foot.swimming=false;aircraft.engineOn=true;vehicle="plane";world.SetFootPhysics(false);foot.painter.Flush();state.collided=false;planeBrake=false;touchTurn=touchClimb=0;lookPitch=lookYaw=0;SyncAircraft();notice="Avion Saint-Exupéry · ajoute les gaz, puis cabre vers 180 km/h";}
}
}
