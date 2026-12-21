using UnityEngine;
namespace GabianStyle {
public sealed partial class TransporterBridge {
 float ferryElapsed,ferryStart;
 void StartCrossing(float target){ferryTarget=target;ferryStart=gondola.localPosition.z;ferryElapsed=0;ferryMoving=true;}
 public bool OnGondola(FootController person){if(!person||!gondola)return false;var p=gondola.InverseTransformPoint(person.transform.position);return Mathf.Abs(p.x)<5.8f&&Mathf.Abs(p.z)<4.95f&&Mathf.Abs(p.y-Quay)<.45f&&!person.airborne;}
 public void ReleasePassenger(){if(liftRider){liftRider.transportLocked=false;liftRider=null;}}
 public void Step(float dt,bool playing){if(!ready||!playing)return;if(liftRider&&((liftRider==game.foot&&game.vehicle!="human")||!liftRider.gameObject.activeInHierarchy))ReleasePassenger();
  liftDoor=Mathf.MoveTowards(liftDoor,liftDoorTarget,dt*1.5f);liftDoorLeft.localPosition=new Vector3(-.65f-liftDoor*1.2f,0,-1.25f);liftDoorRight.localPosition=new Vector3(.65f+liftDoor*1.2f,0,-1.25f);
  if(liftMoving&&liftDoor<.01f){float old=lift.localPosition.y;var p=lift.localPosition;p.y=Mathf.MoveTowards(old,liftTarget,dt*2);lift.localPosition=p;if(liftRider)MovePassenger(liftRider,transform.up*(p.y-old));if(Mathf.Abs(p.y-liftTarget)<.001f){liftMoving=false;liftDoorTarget=1;}}
  if(liftRider&&!liftMoving&&liftDoor>.95f){ReleasePassenger();game.notice="Ascenseur arrivé · marche pour sortir";}
  bool carry=game.vehicle=="human"&&OnGondola(game.foot);var previous=gondola.position;ferryDoor=Mathf.MoveTowards(ferryDoor,ferryMoving?0:1,dt);ferryGateNorth.localRotation=Quaternion.Euler(-80*ferryDoor,0,0);ferryGateSouth.localRotation=Quaternion.Euler(80*ferryDoor,0,0);
  if(ferryMoving&&ferryDoor<.01f){var p=gondola.localPosition;ferryElapsed+=dt;p.z=Mathf.Lerp(ferryStart,ferryTarget,Mathf.SmoothStep(0,1,Mathf.Clamp01(ferryElapsed/CrossingSeconds)));gondola.localPosition=p;if(Mathf.Abs(p.z-ferryTarget)<.001f){ferryMoving=false;ferryWait=12;}}
  else if(!ferryMoving&&ferryDoor>.95f){ferryWait-=dt;if(ferryWait<=0&&game.mistral<90){StartCrossing(gondola.localPosition.z<Span*.5f?Span:0);}}
  if(carry)MovePassenger(game.foot,gondola.position-previous);if(game.agents)game.agents.CarryGondola(this,gondola.position-previous);lastGondola=gondola.position;
 }
 static void MovePassenger(FootController person,Vector3 delta){if(delta.sqrMagnitude<.0000001f)return;bool enabled=person.body.enabled;person.body.enabled=false;person.transform.position+=delta;person.body.enabled=enabled;}
 public string Prompt=>game.vehicle=="human"?PromptFor(game.foot):"";
 public string PromptFor(FootController person){if(!ready||!game.started||game.paused||game.sectorLoading||!person)return "";if(liftRider)return "";var p=transform.InverseTransformPoint(person.transform.position);if(Mathf.Abs(p.x+8)<3&&Mathf.Abs(p.z)<4&&(Mathf.Abs(p.y-Quay)<2||Mathf.Abs(p.y-Deck)<2)){float floor=Mathf.Abs(p.y-Deck)<2?Deck:Quay;if(liftMoving)return "Ascenseur en mouvement";if(Mathf.Abs(lift.localPosition.y-floor)>.1f)return "Appeler l’ascenseur · E";return floor==Quay?"Monter à la passerelle · E":"Descendre au quai · E";}
  if(OnGondola(person))return ferryMoving?"":"Traverser en nacelle · E";if(Mathf.Abs(p.x)<6.5f&&Mathf.Abs(p.y-Quay)<2&&(Mathf.Abs(p.z+6)<3||Mathf.Abs(p.z-Span-6)<3))return ferryMoving?"Nacelle en traversée":"Monter dans la nacelle · E";return "";}
 public bool Interact()=>game.vehicle=="human"&&Interact(game.foot);
 public bool Interact(FootController person){if(string.IsNullOrEmpty(PromptFor(person))||liftRider&&liftRider!=person)return false;var p=transform.InverseTransformPoint(person.transform.position);if(Mathf.Abs(p.x+8)<3&&Mathf.Abs(p.z)<4){if(liftMoving){game.notice="L’ascenseur arrive";return true;}float floor=Mathf.Abs(p.y-Deck)<2?Deck:Quay;if(Mathf.Abs(lift.localPosition.y-floor)>.1f){liftTarget=floor;liftMoving=true;liftDoorTarget=0;game.notice="Ascenseur appelé";return true;}
   var target=lift.TransformPoint(new Vector3(0,.06f,0));person.Spawn(target.x,-target.z,target.y,transform.eulerAngles.y*Mathf.Deg2Rad+Mathf.PI);liftRider=person;liftRider.transportLocked=true;liftTarget=floor==Quay?Deck:Quay;liftDoorTarget=0;liftMoving=true;game.notice=floor==Quay?"Ascenseur · montée vers les passerelles":"Ascenseur · descente vers le quai";return true;}
  if(ferryMoving){game.notice="Attends l’accostage de la nacelle";return true;}if(!OnGondola(person)){bool north=p.z<Span*.5f;if(Mathf.Abs(gondola.localPosition.z-(north?0:Span))>1){StartCrossing(north?0:Span);game.notice="La nacelle vient te chercher";return true;}var target=gondola.TransformPoint(new Vector3(Mathf.Clamp(p.x,-3.5f,3.5f),Quay+.06f,north?-3.5f:3.5f));person.Spawn(target.x,-target.z,target.y,transform.eulerAngles.y*Mathf.Deg2Rad+(north?0:Mathf.PI));ferryWait=8;game.notice="À bord · E pour partir, ou attends le départ";return true;}
  StartCrossing(gondola.localPosition.z<Span*.5f?Span:0);game.notice="Traversée du Vieux-Port en nacelle";return true;
 }
}
}
