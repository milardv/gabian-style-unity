using System.Collections;
using UnityEngine;
namespace GabianStyle {
public partial class GabianGame {
 public TransporterBridge transporter;
 void InitializeTransporter(){transporter=new GameObject("Pont transbordeur de Marseille — restitution 1907").AddComponent<TransporterBridge>();transporter.Initialize(this);}
 public void VisitTransporter(string unused){if(sectorLoading||!world.Ready)return;StartCoroutine(TransporterVisit());}
 IEnumerator TransporterVisit(){transporter.ReleasePassenger();if(aboard)DetachShip();if(vehicle=="boat")marine.ReleaseBoat();if(vehicle=="car")ParkCar();if(vehicle=="scooter")ParkVespa();if(tierFleet.active)tierFleet.ParkForTransition();if(aircraft!=null)aircraft.engineOn=false;sectorLoading=true;sector="port";touchTurn=touchClimb=0;nitro=boost=glide=drifting=spray=wheelie=false;vehicle="bird";var landing=transporter.transform.TransformPoint(new Vector3(-8,TransporterBridge.Quay+.06f,-3));state=new FlightState{x=landing.x,z=-landing.z,altitude=80,heading=TransporterBridge.Bearing.eulerAngles.y*Mathf.Deg2Rad};yield return world.PrepareAt(landing.x,-landing.z);sectorLoading=false;if(!world.HasGround(landing.x,-landing.z)){notice="Le Vieux-Port n’a pas pu se charger";yield break;}foot.gameObject.SetActive(true);foot.Spawn(landing.x,-landing.z,landing.y,state.heading);vehicle="human";world.SetFootPhysics(true);paused=false;started=true;state.collided=false;lookYaw=lookPitch=0;firstPerson=false;accumulator=0;SyncFootState();notice="Pont transbordeur · E / bouton pour l’ascenseur ou la nacelle";}
 public void InteractTransporter(string unused){if(transporter&&transporter.Interact())SyncFootState();}
}
}
