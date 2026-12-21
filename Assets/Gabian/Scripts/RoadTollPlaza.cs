using System;
using System.Collections.Generic;
using UnityEngine;
namespace GabianStyle {
[Serializable] public sealed class RoadTollData { public RoadTollPoint[] gates; }
[Serializable] public sealed class RoadTollPoint { public string id,name;public float x,z,y,heading,width; }
public sealed class RoadTollPlaza : MonoBehaviour {
 public GabianGame game;
 RoadTollPoint[] data;float refresh;Material concrete,white,red,green;
 readonly Dictionary<string,AutomaticTunnelGate> gates=new Dictionary<string,AutomaticTunnelGate>();
 Material Paint(Color color,float mode=1){var m=new Material(Resources.Load<Shader>("RoadInfrastructure"));m.SetColor("_BaseColor",color);m.SetFloat("_Tunnel",mode);return m;}
 void Start(){var text=Resources.Load<TextAsset>("RoadTolls");data=text?JsonUtility.FromJson<RoadTollData>(text.text).gates:Array.Empty<RoadTollPoint>();concrete=Paint(new Color(.55f,.59f,.65f));white=Paint(Color.white,5);red=Paint(new Color(1,.08f,.12f),2);green=Paint(new Color(.05f,1,.55f),2);}
 static Transform Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material){
  var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.transform.SetParent(parent,false);box.transform.localPosition=position;box.transform.localScale=scale;box.GetComponent<Renderer>().sharedMaterial=material;
  // The only solid part is the closed barrier. Side housings are outside the carriageway.
  box.GetComponent<Collider>().enabled=false;Destroy(box.GetComponent<Collider>());return box.transform;
 }
 AutomaticTunnelGate Build(RoadTollPoint p){
  var root=new GameObject(p.name+" — passage automatique");root.transform.SetParent(transform,false);root.transform.SetPositionAndRotation(new Vector3(p.x,p.y,-p.z),Quaternion.Euler(0,p.heading*Mathf.Rad2Deg,0));
  float half=p.width*.5f;var gate=root.AddComponent<AutomaticTunnelGate>();gate.width=p.width;
  // Two telescopic arms remain below the roof; no centre island or overhead gantry.
  for(int side=-1;side<=1;side+=2)Box("Borne latérale",root.transform,new Vector3(side*(half-.2f),.65f,0),new Vector3(.35f,1.3f,.65f),concrete);
  gate.left=Box("Barrière gauche",root.transform,Vector3.zero,Vector3.one,white);
  gate.right=Box("Barrière droite",root.transform,Vector3.zero,Vector3.one,white);
  gate.signal=Box("Feu de passage",root.transform,new Vector3(-half+.25f,2,-.2f),new Vector3(.2f,.4f,.2f),red).GetComponent<Renderer>();gate.red=red;gate.green=green;
  gate.blocker=root.AddComponent<BoxCollider>();gate.blocker.center=new Vector3(0,1.05f,0);gate.blocker.size=new Vector3(p.width,.18f,.18f);
  root.AddComponent<FlightObstacle>().label="le péage";
  for(int side=-1;side<=1;side+=2){var sign=new GameObject("Péage automatique").AddComponent<TextMesh>();sign.transform.SetParent(root.transform,false);sign.transform.localPosition=new Vector3(0,4.3f,side*.25f);sign.transform.localRotation=Quaternion.Euler(0,side<0?180:0,0);sign.text="PÉAGE · ACCÈS LIBRE\nOUVERTURE AUTOMATIQUE";sign.font=game.font;sign.fontSize=48;sign.characterSize=.055f;sign.anchor=TextAnchor.MiddleCenter;sign.alignment=TextAlignment.Center;sign.color=new Color(.2f,1,.9f);if(game.font)sign.GetComponent<Renderer>().sharedMaterial=game.font.material;}
  gate.Advance(false,0);return gate;
 }
 void Update(){
  if(data==null||!game||!game.world||!game.world.Ready)return;
  refresh-=Time.deltaTime;if(refresh<=0){refresh=1;foreach(var p in data){float dx=p.x-game.state.x,dz=p.z-game.state.z;bool wanted=dx*dx+dz*dz<800*800&&game.world.HasGround(p.x,p.z)&&game.world.InTunnel(p.x,p.z,p.y);
   if(wanted&&!gates.ContainsKey(p.id))gates.Add(p.id,Build(p));else if(!wanted&&gates.TryGetValue(p.id,out var previous)){previous.gameObject.SetActive(false);Destroy(previous.gameObject);gates.Remove(p.id);}
  }}
  if(!game.started||game.paused||game.sectorLoading)return;
  var player=new Vector3(game.state.x,game.state.altitude,-game.state.z);
  foreach(var gate in gates.Values){bool detected=gate.Detects(player,game.state.speed);
   if(!detected&&game.cityTraffic)foreach(var actor in game.cityTraffic.Actors)if(actor&&gate.Detects(actor.transform.position,actor.speed)){detected=true;break;}
   gate.Advance(detected,Time.deltaTime);
  }
 }
 void OnDestroy(){foreach(var m in new[]{concrete,white,red,green})if(m)Destroy(m);}
}
}
