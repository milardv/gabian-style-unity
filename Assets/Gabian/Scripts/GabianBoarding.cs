using UnityEngine;
namespace GabianStyle {
public partial class GabianGame {
 public MarineFleet marine;public ShipDeck aboard;Matrix4x4 previousShip;float previousYaw;
 void SyncFootState(){var p=foot.transform.position;state.x=p.x;state.z=-p.z;state.altitude=p.y;state.heading=foot.heading;state.speed=foot.speed;}
 void SpawnOnShip(ShipDeck deck){DetachShip();aboard=deck;var p=deck.Nearest(new Vector3(state.x,state.altitude,-state.z));deck.EnableFloor(true);Physics.SyncTransforms();foot.gameObject.SetActive(true);foot.Spawn(p.x,-p.z,p.y,deck.transform.eulerAngles.y*Mathf.Deg2Rad);foot.shipDeck=deck;foot.body.enabled=false;vehicle="human";world.SetFootPhysics(false);lookYaw=lookPitch=0;touchTurn=touchClimb=0;nitro=boost=glide=drifting=spray=wheelie=false;state=new FlightState();accumulator=0;SyncFootState();previousShip=deck.transform.localToWorldMatrix;previousYaw=deck.transform.eulerAngles.y;notice="À bord du "+deck.label+" · marche / cours / saute · E pour reprendre le vol";}
 void CarryOnShip(){if(!aboard)return;if(vehicle!="human"){DetachShip();return;}var ship=aboard.transform;var local=previousShip.inverse.MultiplyPoint3x4(foot.transform.position);var next=ship.TransformPoint(local);foot.body.enabled=false;foot.transform.position=next;foot.heading+=Mathf.DeltaAngle(previousYaw,ship.eulerAngles.y)*Mathf.Deg2Rad;foot.transform.rotation=Quaternion.Euler(0,foot.heading*Mathf.Rad2Deg,0);previousShip=ship.localToWorldMatrix;previousYaw=ship.eulerAngles.y;Physics.SyncTransforms();SyncFootState();}
 void DetachShip(){if(aboard)aboard.EnableFloor(false);aboard=null;if(foot)foot.shipDeck=null;}
 void LeaveShip(){if(!aboard)return;var p=foot.transform.position;float heading=foot.heading;DetachShip();vehicle="bird";foot.body.enabled=false;foot.gameObject.SetActive(false);world.SetFootPhysics(false);state=new FlightState{x=p.x,z=-p.z,altitude=p.y+55,heading=heading,speed=14};touchTurn=touchClimb=0;nitro=boost=glide=drifting=spray=wheelie=false;accumulator=0;notice="Le gabian reprend son envol !";}
}
}
