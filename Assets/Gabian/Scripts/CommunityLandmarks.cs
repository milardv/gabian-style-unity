using UnityEngine;
namespace GabianStyle {
public class CommunityLandmarks:MonoBehaviour {
 public GameObject chapelPrefab,bridgePrefab;public MarseilleWorld world;public Transform viewer;GameObject chapel,bridge,bonneMere;System.Collections.Generic.List<PhotoBuilding> photoBuildings;
 public static readonly Vector2 Chapel=new Vector2(-152.0583f,-449.4763f),Bridge=new Vector2(-1564.0867f,1235.5848f);
 public static readonly Vector2 BonneMereTower=new Vector2(101.292803f,1379.621085f);public const float BonneMereYaw=-49.226f;
 // The stylised model's forecourt (11.5 m above its foot) rests on the IGN esplanade
 // (141.4 m, DTM and BD TOPO roads) and the statue top stays at the BD TOPO bell-tower
 // altitude (210.7 m): (210.7-141.4)/(72.7-11.5). The church terrace lands near 154 m (MNS).
 public const float BonneMereFoot=128.4f,BonneMereHeightScale=1.1324f;static readonly Quaternion BonneMereInverse=Quaternion.Euler(0,-BonneMereYaw,0);
 void Start(){var monument=Resources.Load<GameObject>("BonneMere");if(monument){bonneMere=Instantiate(monument);bonneMere.transform.SetPositionAndRotation(new Vector3(BonneMereTower.x,BonneMereFoot,-BonneMereTower.y),Quaternion.Euler(0,BonneMereYaw,0));bonneMere.transform.localScale=new Vector3(1,BonneMereHeightScale,1);bonneMere.SetActive(false);}if(chapelPrefab){chapel=Instantiate(chapelPrefab);FlightCollision.AddMeshes(chapel,"la chapelle");}if(bridgePrefab){bridge=Instantiate(bridgePrefab);FlightCollision.AddMeshes(bridge,"le pont");}photoBuildings=PhotoBuildings.Spawn();var mobilier=gameObject.AddComponent<MobilierVieuxPort>();mobilier.world=world;mobilier.viewer=viewer;}
 void Update(){Place(chapel,Chapel,10);Place(bridge,Bridge,112);if(photoBuildings!=null)foreach(var building in photoBuildings){Place(building.gameObject,building.anchor,0);if(building.sol!=0&&building.gameObject.activeSelf){var p=building.transform.position;p.y=building.sol;building.transform.position=p;}}if(bonneMere){bool visible=world.HasGround(BonneMereTower.x,BonneMereTower.y)&&Vector2.Distance(new Vector2(viewer.position.x,-viewer.position.z),BonneMereTower)<3500;if(bonneMere.activeSelf!=visible)bonneMere.SetActive(visible);}}
 void Place(GameObject model,Vector2 pos,float yaw){if(!model)return;bool visible=world.HasGround(pos.x,pos.y)&&Vector2.Distance(new Vector2(viewer.position.x,-viewer.position.z),pos)<2500;model.SetActive(visible);if(visible){model.transform.position=new Vector3(pos.x,world.Height(pos.x,pos.y),-pos.y);model.transform.rotation=Quaternion.Euler(0,yaw,0);if(model==bridge)model.transform.localScale=new Vector3(1,Mathf.Clamp((world.Height(pos.x,pos.y,true)-world.Height(pos.x,pos.y))/9.25f,1,2.5f),1);}}
 public static bool Replaced(Vector3 worldPoint){if(PhotoBuildings.Replaced(worldPoint))return true;if(Mathf.Abs(worldPoint.x-Chapel.x)<16&&Mathf.Abs(-worldPoint.z-Chapel.y)<21)return true;if(Mathf.Abs(worldPoint.x-BonneMereTower.x)>80||Mathf.Abs(-worldPoint.z-BonneMereTower.y)>85)return false;var local=BonneMereInverse*(worldPoint-new Vector3(BonneMereTower.x,BonneMereFoot,-BonneMereTower.y));return local.x>-33&&local.x<36&&local.z>-50&&local.z<33;}
 void OnDestroy(){if(chapel)Destroy(chapel);if(bridge)Destroy(bridge);if(bonneMere)Destroy(bonneMere);if(photoBuildings!=null)foreach(var building in photoBuildings)if(building)Destroy(building.gameObject);}
}
}
