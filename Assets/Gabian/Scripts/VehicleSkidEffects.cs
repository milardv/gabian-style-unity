using UnityEngine;
namespace GabianStyle {
// One bounded mesh for tyre traces, one quiet source for the player's tyre squeal.
public sealed class VehicleSkidEffects:MonoBehaviour {
 public GabianGame game;public int MarkCount=>count;public bool SoundPlaying=>audioSource&&audioSource.isPlaying;
 const int Capacity=768;readonly Vector3[] vertices=new Vector3[Capacity*4];readonly Vector2[] uv=new Vector2[Capacity*4],stamps=new Vector2[Capacity*4];readonly Color[] colors=new Color[Capacity*4];readonly int[] triangles=new int[Capacity*6];readonly Vector3[] previous=new Vector3[2];readonly bool[] connected=new bool[2];
 Mesh mesh;Material material;AudioSource audioSource;AudioClip clip;int cursor,count;bool dirty;string vehicle="";
 void Awake()=>Initialize();
 public void Initialize(){if(mesh)return;var shader=Resources.Load<Shader>("SkidMarks");material=new Material(shader);mesh=new Mesh{name="Traces de pneus — capacité limitée"};mesh.MarkDynamic();var marks=new GameObject("Traces au sol",typeof(MeshFilter),typeof(MeshRenderer));marks.transform.SetParent(transform,false);marks.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=marks.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
  var sound=new GameObject("Petit bruit de dérapage",typeof(AudioSource));sound.transform.SetParent(transform,false);audioSource=sound.GetComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.loop=true;audioSource.spatialBlend=.5f;audioSource.minDistance=4;audioSource.maxDistance=45;audioSource.volume=0;
  const int rate=22050;var samples=new float[rate];var random=new System.Random(1987);float low=0;for(int i=0;i<samples.Length;i++){float t=(float)i/rate,n=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,n,.2f);samples[i]=((n-low)*.45f+Mathf.Sin(t*2*Mathf.PI*880+Mathf.Sin(t*2*Mathf.PI*7)*2)*.2f)*(.75f+.25f*Mathf.Sin(t*2*Mathf.PI*11));}clip=AudioClip.Create("Pneus — frottement synthétique",samples.Length,1,rate,false);clip.SetData(samples,0);audioSource.clip=clip;
 }
 void LateUpdate(){if(!game||!game.world)return;bool driving=game.started&&!game.paused&&!game.sectorLoading&&game.world.HasGround(game.state.x,game.state.z)&&!game.world.IsWater(game.state.x,game.state.z);float strength=0;var mode=game.vehicle;if(vehicle!=mode){EndTrail();vehicle=mode;}bool held=game.drifting||(!game.multiplayerInputBlocked&&!game.nativeInputBlocked&&UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.leftShiftKey.isPressed);
  if(driving&&mode=="car"&&game.mustang&&!game.car.airborne&&held&&Mathf.Abs(game.car.speed)>1.8f){strength=Mathf.Clamp01(Mathf.Abs(game.car.speed)/12);int wheel=0;foreach(var contact in game.mustang.wheelContacts)if(contact.z<0&&wheel<2)Track(wheel++,game.mustang.transform.TransformPoint(contact),.25f,strength,game.world);}
  else if(driving&&(mode=="scooter"||mode=="tier")&&!game.scooter.airborne&&!game.scooter.wheelieFallen&&game.scooter.drift>.15f&&game.scooter.speed>1.8f){strength=game.scooter.drift*Mathf.Clamp01(game.scooter.speed/9);var model=mode=="tier"?game.tierFleet.active:game.scooterArt.GetComponent<TierVehicle>();if(model)Track(0,model.transform.TransformPoint(model.rearContact),mode=="tier"?.075f:.12f,strength,game.world);}
  else EndTrail();
  audioSource.transform.position=new Vector3(game.state.x,game.state.altitude,-game.state.z);float target=driving?strength*.16f:0;audioSource.volume=Mathf.MoveTowards(audioSource.volume,target,Time.unscaledDeltaTime*(target>audioSource.volume?1.4f:2));audioSource.pitch=.9f+strength*.16f;if(target>0&&!audioSource.isPlaying)audioSource.Play();if(audioSource.volume<=.001f&&audioSource.isPlaying)audioSource.Stop();Flush();
 }
 public void EndTrail(){connected[0]=connected[1]=false;}
 public void Track(int wheel,Vector3 point,float width,float strength,MarseilleWorld world){if(wheel<0||wheel>=2)return;if(!world.HasGround(point.x,-point.z)||world.IsWater(point.x,-point.z)||!world.Contains(point.x,-point.z)){connected[wheel]=false;return;}point.y=world.GroundHeight(point.x,-point.z)+.025f;
  if(!connected[wheel]){previous[wheel]=point;connected[wheel]=true;return;}var from=previous[wheel];var delta=point-from;if(delta.sqrMagnitude<.08f*.08f)return;previous[wheel]=point;if(delta.sqrMagnitude>16||Mathf.Abs(delta.y)>.65f)return;var side=Vector3.Cross(Vector3.up,delta).normalized*width*.5f;int v=cursor*4,t=cursor*6;vertices[v]=Surface(from-side,world);vertices[v+1]=Surface(from+side,world);vertices[v+2]=Surface(point-side,world);vertices[v+3]=Surface(point+side,world);uv[v]=Vector2.zero;uv[v+1]=Vector2.right;uv[v+2]=Vector2.up;uv[v+3]=Vector2.one;for(int i=0;i<4;i++){stamps[v+i]=new Vector2(Time.time,0);colors[v+i]=new Color(1,1,1,Mathf.Lerp(.25f,.65f,strength));}triangles[t]=v;triangles[t+1]=v+2;triangles[t+2]=v+1;triangles[t+3]=v+1;triangles[t+4]=v+2;triangles[t+5]=v+3;cursor=(cursor+1)%Capacity;count=Mathf.Min(Capacity,count+1);dirty=true;
 }
 static Vector3 Surface(Vector3 p,MarseilleWorld world){p.y=world.GroundHeight(p.x,-p.z)+.025f;return p;}
 public void Flush(){if(!dirty)return;mesh.vertices=vertices;mesh.uv=uv;mesh.uv2=stamps;mesh.colors=colors;mesh.SetTriangles(triangles,0,count*6,0);mesh.RecalculateBounds();dirty=false;}
 void OnDestroy(){if(audioSource)audioSource.Stop();Release(mesh);Release(material);Release(clip);}
 static void Release(Object asset){if(!asset)return;if(Application.isPlaying)Destroy(asset);else DestroyImmediate(asset);}
}
}
