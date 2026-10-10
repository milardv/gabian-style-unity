using System;using UnityEngine;using UnityEngine.Rendering;
namespace GabianStyle {
[Serializable] public class DeliveryTarget {public string key,address;public float ground;}
[Serializable] public class DeliveryTargets {public DeliveryTarget[] targets;}
// One camera-facing mesh, independent of terrain streaming and unaffected by distance fog.
public class DeliveryBeacon:MonoBehaviour {
 MarseilleWorld world;Camera view;Mesh mesh;float x,z,ground;
 public void Initialize(MarseilleWorld terrain,Camera camera,Material material){
  world=terrain;view=camera;mesh=new Mesh{name="Rayon de livraison"};
  mesh.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0)};
  mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)};mesh.triangles=new[]{0,2,1,1,2,3};mesh.RecalculateBounds();
  gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;gameObject.SetActive(false);
 }
 public void Show(float targetX,float targetZ,float height){x=targetX;z=targetZ;ground=height;gameObject.SetActive(true);Pose();}
 public void Hide(){gameObject.SetActive(false);}
 void LateUpdate(){Pose();}
 void Pose(){
  if(world.HasGround(x,z))ground=world.Height(x,z);
  transform.position=new Vector3(x,ground+.2f,-z);
  Vector3 direction=view.transform.position-transform.position;direction.y=0;
  if(direction.sqrMagnitude>0.01f)transform.rotation=Quaternion.LookRotation(direction);
  // Keep a readable core at several kilometres without a screen-space overlay.
  float width=Mathf.Clamp(direction.magnitude*.004f,8,55);
  transform.localScale=new Vector3(width,2600,1);
 }
 void OnDestroy(){if(mesh)Destroy(mesh);}
}
}
