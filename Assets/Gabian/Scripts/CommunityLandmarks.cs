using UnityEngine;
namespace GabianStyle {
public class CommunityLandmarks:MonoBehaviour {
 public GameObject chapelPrefab,bridgePrefab;public MarseilleWorld world;public Transform viewer;GameObject chapel,bridge;
 public static readonly Vector2 Chapel=new Vector2(-152.0583f,-449.4763f),Bridge=new Vector2(-1564.0867f,1235.5848f);
 void Start(){if(chapelPrefab){chapel=Instantiate(chapelPrefab);FlightCollision.AddMeshes(chapel,"la chapelle");}if(bridgePrefab){bridge=Instantiate(bridgePrefab);FlightCollision.AddMeshes(bridge,"le pont");}}
 void Update(){Place(chapel,Chapel,10);Place(bridge,Bridge,112);}
 void Place(GameObject model,Vector2 pos,float yaw){if(!model)return;bool visible=world.HasGround(pos.x,pos.y)&&Vector2.Distance(new Vector2(viewer.position.x,-viewer.position.z),pos)<2500;model.SetActive(visible);if(visible){model.transform.position=new Vector3(pos.x,world.Height(pos.x,pos.y),-pos.y);model.transform.rotation=Quaternion.Euler(0,yaw,0);if(model==bridge)model.transform.localScale=new Vector3(1,Mathf.Clamp((world.Height(pos.x,pos.y,true)-world.Height(pos.x,pos.y))/9.25f,1,2.5f),1);}}
 public static bool Replaced(Vector3 worldPoint){return Mathf.Abs(worldPoint.x-Chapel.x)<16&&Mathf.Abs(-worldPoint.z-Chapel.y)<21;}
 void OnDestroy(){if(chapel)Destroy(chapel);if(bridge)Destroy(bridge);}
}
}
