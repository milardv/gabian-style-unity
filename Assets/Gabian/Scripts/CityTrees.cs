using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
namespace GabianStyle {
[Serializable]public class TreePoint {public float x,z,height,yaw;public int variant;public string Key=>x+":"+z;}
[Serializable]public class TreeData {public TreePoint[] trees;}
public class CityTrees:MonoBehaviour {
 public GabianGame game;public GameObject[] prefabs;readonly Dictionary<string,GameObject> visible=new Dictionary<string,GameObject>();float at;
 void Update(){if(!game.world.Ready||prefabs==null||prefabs.Length<2)return;at+=Time.deltaTime;if(at<1)return;at=0;var center=new Vector2(game.state.x,game.state.z);int limit=Application.isMobilePlatform?350:900;float radius=Application.isMobilePlatform?650:1000;var wanted=game.world.TreeCandidates.Where(t=>(new Vector2(t.x,t.z)-center).sqrMagnitude<radius*radius).OrderBy(t=>(new Vector2(t.x,t.z)-center).sqrMagnitude).Take(limit).ToArray();var keys=new HashSet<string>(wanted.Select(t=>t.Key));foreach(var key in visible.Keys.Where(k=>!keys.Contains(k)).ToArray()){Destroy(visible[key]);visible.Remove(key);}int created=0;foreach(var t in wanted){if(visible.TryGetValue(t.Key,out var existing)){var pos=existing.transform.position;pos.y=game.world.Height(t.x,t.z);existing.transform.position=pos;existing.GetComponent<Collider>().enabled=game.vehicle=="human";continue;}if(created++>=40)break;if(!game.world.HasGround(t.x,t.z)||game.world.IsWater(t.x,t.z))continue;var tree=Instantiate(prefabs[t.variant%2],transform);tree.transform.SetPositionAndRotation(new Vector3(t.x,game.world.Height(t.x,t.z),-t.z),Quaternion.Euler(0,t.yaw,0));tree.transform.localScale=Vector3.one*t.height;FlightCollision.AddMeshes(tree,"un arbre");tree.GetComponent<Collider>().enabled=game.vehicle=="human";visible[t.Key]=tree;}}
}
}
