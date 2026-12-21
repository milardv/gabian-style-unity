using System;using System.Collections;using System.Collections.Generic;using System.IO;using System.Linq;using UnityEngine;
namespace GabianStyle {
public partial class MarseilleWorld {
 public bool NativePreview;public int NativeCacheHits,NativeLoads;public double LastTravelMilliseconds;
 public bool NativeReady=>nativeReady;public int NativeCachedSectors=>nativeCache.Count;
 bool nativeReady,nativeStarting,nativeBusy,nativeQuitting;AssetBundle horizonBundle,nativeSharedBundle;string NativeDirectory=>Path.Combine(Application.isEditor?Path.GetFullPath(Application.dataPath+"/../Builds/NativeTerrain"):Application.streamingAssetsPath,"NativeTerrain");
 bool NativeAvailable=>(Application.platform==RuntimePlatform.LinuxPlayer||NativePreview)&&File.Exists(Path.Combine(NativeDirectory,"horizon"));
 sealed class CachedNative {public AssetBundle bundle;public Chunk chunk;public float touched;}
 readonly Dictionary<string,Chunk> horizon=new Dictionary<string,Chunk>();readonly Dictionary<string,CachedNative> nativeCache=new Dictionary<string,CachedNative>();readonly HashSet<string> nativeWanted=new HashSet<string>();
 readonly Dictionary<long,string> nativeGrid=new Dictionary<long,string>();float nativeOriginX,nativeOriginZ,nativeCell;long NativeKey(float x,float z)=>((long)Mathf.FloorToInt((x-nativeOriginX)/nativeCell)<<32)|(uint)Mathf.FloorToInt((z-nativeOriginZ)/nativeCell);
 Vector3 nativeLastPosition;float nativeAt;const int DetailCount=8;int CacheCount=>SystemInfo.systemMemorySize>=16000?40:SystemInfo.systemMemorySize>=8000?24:12;
 Chunk InstantiateNative(NativeTerrainSector data){var c=new Chunk{sector=data.sector,size=data.size,ground=data.ground,surface=data.surface,detailed=data.detailed,native=true,trees=data.trees??new TreePoint[0],waterPixels=data.waterPixels,waterSize=data.waterSize,root=Instantiate(data.prefab,transform)};foreach(var filter in c.root.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh&&filter.sharedMesh.isReadable)filter.sharedMesh.UploadMeshData(true);c.root.name=data.sector.id+(data.detailed?" · détaillé":" · horizon");return c;}
 IEnumerator InitializeNative(){
  var sharedRequest=AssetBundle.LoadFromFileAsync(Path.Combine(NativeDirectory,"shared"));yield return sharedRequest;nativeSharedBundle=sharedRequest.assetBundle;if(!nativeSharedBundle){Error="Les matériaux Linux sont manquants";yield break;}
  var request=AssetBundle.LoadFromFileAsync(Path.Combine(NativeDirectory,"horizon"));yield return request;horizonBundle=request.assetBundle;
  if(!horizonBundle){Error="Le décor Linux n’a pas pu être ouvert";yield break;}
  var assets=horizonBundle.LoadAllAssetsAsync<NativeTerrainSector>();yield return assets;int i=0;
  foreach(var asset in assets.allAssets){var data=asset as NativeTerrainSector;if(!data)continue;var c=InstantiateNative(data);horizon[c.sector.id]=c;chunks[c.sector.id]=c;Progress=(float)++i/manifest.tiles.Length*.7f;if(i%6==0)yield return null;}
  nativeOriginX=manifest.tiles.Min(t=>t.w);nativeOriginZ=manifest.tiles.Min(t=>t.n);nativeCell=manifest.tiles[0].e-manifest.tiles[0].w;foreach(var t in manifest.tiles)nativeGrid[NativeKey((t.w+t.e)/2,(t.n+t.s)/2)]=t.id;nativeReady=true;Debug.Log("Terrain natif prêt : "+horizon.Count+" secteurs lointains");nativeLastPosition=Viewer?Viewer.position:Vector3.zero;Loaded=chunks.Count;Physics.SyncTransforms();
  yield return PrepareNativeAt(nativeLastPosition.x,-nativeLastPosition.z);Progress=1;Ready=true;
 }
 void UpdateNative(){if(!Viewer||!Ready)return;nativeAt+=Time.unscaledDeltaTime;if(nativeAt<.5f||nativeBusy)return;float elapsed=nativeAt;nativeAt=0;var position=Viewer.position;var velocity=(position-nativeLastPosition)/Mathf.Max(.1f,elapsed);nativeLastPosition=position;StartCoroutine(RefreshNative(position,position+Vector3.ClampMagnitude(velocity*6,1500)));}
 IEnumerator PrepareNativeAt(float x,float z){var clock=System.Diagnostics.Stopwatch.StartNew();while(nativeBusy)yield return null;yield return RefreshNative(new Vector3(x,0,-z),new Vector3(x,0,-z));LastTravelMilliseconds=clock.Elapsed.TotalMilliseconds;}
 readonly System.Collections.Generic.HashSet<string> nativeMissingLogged=new System.Collections.Generic.HashSet<string>();
 IEnumerator RefreshNative(Vector3 position,Vector3 ahead){
  if(nativeBusy)yield break;nativeBusy=true;
  try{
   var wanted=manifest.tiles.OrderBy(s=>Distance(s,position)).Take(DetailCount).ToArray();var predicted=manifest.tiles.OrderBy(s=>Distance(s,ahead)).Take(4).ToArray();nativeWanted.Clear();foreach(var s in wanted)nativeWanted.Add(s.id);
   foreach(var s in wanted.Concat(predicted).GroupBy(s=>s.id).Select(g=>g.First())){if(nativeCache.TryGetValue(s.id,out var cached)){cached.touched=Time.unscaledTime;NativeCacheHits++;continue;}yield return LoadNativeDetail(s);}
   foreach(var kv in nativeCache){bool active=nativeWanted.Contains(kv.Key);var near=kv.Value.chunk;horizon.TryGetValue(kv.Key,out var far);if(near==null||!near.root||far==null||!far.root){if(nativeMissingLogged.Add(kv.Key))Debug.LogWarning("Secteur natif incomplet "+kv.Key+" : détail="+(near!=null&&near.root)+" lointain="+(far!=null&&far.root));if(near!=null&&near.root)near.root.SetActive(true);continue;}near.root.SetActive(active);far.root.SetActive(!active);chunks[kv.Key]=active?near:far;}
   while(nativeCache.Count>CacheCount){var candidate=nativeCache.Where(c=>!nativeWanted.Contains(c.Key)).OrderBy(c=>c.Value.touched).FirstOrDefault();if(candidate.Value==null)break;Destroy(candidate.Value.chunk.root);candidate.Value.bundle.Unload(true);nativeCache.Remove(candidate.Key);}
   Physics.SyncTransforms();Loaded=chunks.Count;
  }finally{nativeBusy=false;}
 }
 IEnumerator LoadNativeDetail(Sector sector){
  var path=Path.Combine(NativeDirectory,sector.id);if(!File.Exists(path)){Error="Quartier Linux manquant : "+sector.id;yield break;}
  var request=AssetBundle.LoadFromFileAsync(path);yield return request;var bundle=request.assetBundle;if(!bundle){Error="Quartier Linux illisible : "+sector.id;yield break;}
  var assets=bundle.LoadAllAssetsAsync<NativeTerrainSector>();yield return assets;var data=assets.allAssets.OfType<NativeTerrainSector>().FirstOrDefault();if(!data){bundle.Unload(true);yield break;}
  var c=InstantiateNative(data);c.root.SetActive(false);nativeCache[sector.id]=new CachedNative{bundle=bundle,chunk=c,touched=Time.unscaledTime};NativeLoads++;
 }
 void OnApplicationQuit(){nativeQuitting=true;}
 void ReleaseNative(){if(nativeQuitting)return;foreach(var entry in nativeCache.Values){if(entry.chunk.root)Destroy(entry.chunk.root);if(entry.bundle)entry.bundle.Unload(true);}nativeCache.Clear();if(horizonBundle)horizonBundle.Unload(true);horizonBundle=null;if(nativeSharedBundle)nativeSharedBundle.Unload(true);nativeSharedBundle=null;}
}
}
