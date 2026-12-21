using System;using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
public class AircraftRig:MonoBehaviour {
 public float restHeight=2.3f;public Vector3 cockpit;public Vector3 contactSize,contactCenter;
 readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
 float canopy,propAngle;
 public void Initialize(){foreach(var t in GetComponentsInChildren<Transform>()){parts[t.name]=t;rest[t]=t.localRotation;}}
 void Angle(string name,Vector3 angles){if(parts.TryGetValue(name,out var t))t.localRotation=rest[t]*Quaternion.Euler(angles);}
 public void Apply(AircraftState s,bool piloted,float dt){if(parts.Count==0)Initialize();canopy=Mathf.MoveTowards(canopy,!piloted&&s.onGround?1:0,dt*.7f);
  propAngle=Mathf.Repeat(propAngle+s.rpm*6*dt,360);Angle("heliceG_pivot",new Vector3(0,0,propAngle));Angle("heliceD_pivot",new Vector3(0,0,-propAngle));if(s.onGround)foreach(var n in new[]{"roueG","roueD","roueA"})if(parts.TryGetValue(n,out var wheel))wheel.Rotate(transform.right,s.speed/.4f*Mathf.Rad2Deg*dt,Space.World);
  foreach(var n in new[]{"voletG1","voletG2","voletD1","voletD2"})Angle(n+"_pivot",new Vector3(-40*s.flaps,0,0));
  foreach(var n in new[]{"aileronG_pivot","aileronD_pivot"})if(parts.TryGetValue(n,out var a))Angle(n,new Vector3(Mathf.Sign(a.localPosition.x)*s.roll*Mathf.Rad2Deg*.5f,0,0));Angle("profondeur_pivot",new Vector3(s.pitch*Mathf.Rad2Deg*1.5f,0,0));
  Angle("directionG_pivot",new Vector3(0,-s.roll*Mathf.Rad2Deg*.3f,0));Angle("directionD_pivot",new Vector3(0,-s.roll*Mathf.Rad2Deg*.3f,0));
  Angle("TrainG",new Vector3((1-s.gear)*90,0,0));Angle("TrainD",new Vector3((1-s.gear)*90,0,0));Angle("TrainA",new Vector3(-(1-s.gear)*90,0,0));
  foreach(var n in new[]{"TrainG","TrainD","TrainA"})if(parts.TryGetValue(n,out var t))t.gameObject.SetActive(s.gear>.02f);
  foreach(var n in new[]{"porteGI","porteGE","porteDI","porteDE","porteA"})Angle(n,new Vector3(0,0,Mathf.Sin(s.gear*Mathf.PI)*70));
  Angle("Verriere",new Vector3(-55*canopy,0,0));
 }
}
}
