using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
// Original fictional scenes, anchored geographically. No real event or third-party team branding.
public class MarseilleLife:MonoBehaviour {
 public GabianGame game;readonly List<Transform> people=new List<Transform>();bool beach;float refresh;
 Vector3 Local(float lon,float lat){const double R=6378137;double scale=System.Math.Cos(43.29648*System.Math.PI/180),mx=R*5.36978*System.Math.PI/180,my=R*System.Math.Log(System.Math.Tan(System.Math.PI/4+43.29648*System.Math.PI/360));return new Vector3((float)((R*lon*System.Math.PI/180-mx)*scale),0,(float)((R*System.Math.Log(System.Math.Tan(System.Math.PI/4+lat*System.Math.PI/360))-my)*scale));}
 Transform Person(Vector3 p,Color color){var root=new GameObject("Habitant fictif").transform;root.SetParent(transform);root.position=p;foreach(var part in new[]{new Vector3(0,.85f,0),new Vector3(0,1.65f,0)}){var go=GameObject.CreatePrimitive(part.y>1?PrimitiveType.Sphere:PrimitiveType.Capsule);go.transform.SetParent(root,false);go.transform.localPosition=part;go.transform.localScale=part.y>1?Vector3.one*.32f:new Vector3(.42f,.55f,.32f);go.GetComponent<MeshRenderer>().sharedMaterial=part.y>1?game.white:GabianArt.MakeLit(color);Destroy(go.GetComponent<Collider>());}var body=root.gameObject.AddComponent<CapsuleCollider>();body.radius=.23f;body.height=1.8f;body.center=Vector3.up*.9f;var obstacle=root.gameObject.AddComponent<FlightObstacle>();obstacle.visual=root.GetComponentInChildren<Renderer>();obstacle.label="un passant";return root;}
 void Update(){if(game==null||game.world==null)return;refresh+=Time.deltaTime;if(refresh<2)return;refresh=0;
  var p=Local(5.3722f,43.2510f);if(!beach&&game.world.HasGround(p.x,-p.z)){beach=true;for(int i=0;i<16;i++){var at=p+new Vector3(Mathf.Sin(i*2.4f)*22,0,Mathf.Cos(i*2.4f)*17);at.y=game.world.Height(at.x,-at.z)+.15f;people.Add(Person(at,i%2==0?new Color(.83f,.26f,.12f):new Color(.09f,.3f,.65f)));}}

 }
}
}
