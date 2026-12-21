using UnityEngine;
namespace GabianStyle {
// Independent gate controller: both directions, all player modes, same-level traffic.
public sealed class AutomaticTunnelGate : MonoBehaviour {
 public float width=12;
 public Transform left,right;public Renderer signal;public BoxCollider blocker;public Material red,green;
 public float OpenFraction {get;private set;}
 float hold;
 public bool Detects(Vector3 position,float speed){var p=transform.InverseTransformPoint(position);return Mathf.Abs(p.x)<width*.5f+1&&p.y>-.75f&&p.y<5&&Mathf.Abs(p.z)<Mathf.Max(22,Mathf.Abs(speed)*2+8);}
 public void Advance(bool occupied,float dt){
  hold=occupied?4:Mathf.Max(0,hold-dt);OpenFraction=Mathf.MoveTowards(OpenFraction,hold>0?1:0,dt*1.5f);
  // Clear physics immediately on detection. Re-enable only once visibly closed;
  // a slow/stopped vehicle keeps the sensor occupied and can never be trapped.
  if(blocker)blocker.enabled=hold<=0&&OpenFraction<.001f;
  float length=width*.5f*(1-OpenFraction);
  Pose(left,-1,length);Pose(right,1,length);
  if(signal)signal.sharedMaterial=hold>0?green:red;
 }
 void Pose(Transform arm,int side,float length){if(!arm)return;arm.gameObject.SetActive(length>.01f);arm.localPosition=new Vector3(side*(width*.5f-length*.5f),1.05f,0);arm.localScale=new Vector3(Mathf.Max(.001f,length),.18f,.18f);}
}
}
