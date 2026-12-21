using UnityEngine;using UnityEngine.Rendering.Universal;
namespace GabianStyle {
// Trade pixels for frame time before decoration is removed. A step that does not
// buy frame rate is undone: the bottleneck is then the CPU, not the fill rate.
public sealed class AdaptiveResolutionModel {
 public const float Min=.7f,Max=1,Down=.1f,Up=.05f;
 public float Scale{get;private set;}=1;
 float low,high,raiseAfter=8,sinceRaise=999,trial=-1,trialFps,blocked;
 public float Sample(float fps,float seconds){
  if(fps<=0||float.IsNaN(fps)||float.IsInfinity(fps)||seconds<=0)return Scale;
  sinceRaise+=seconds;blocked=Mathf.Max(0,blocked-seconds);
  if(trial>=0){trial+=seconds;if(trial<3)return Scale;trial=-1;if(fps<trialFps*1.1f){Scale=Mathf.Min(Max,Scale+Down);blocked=60;low=high=0;return Scale;}}
  if(fps<45){high=0;low+=seconds;if(low>=2&&blocked<=0&&Scale>Min+.001f){if(sinceRaise<15)raiseAfter=Mathf.Min(120,raiseAfter*2);Scale=Mathf.Max(Min,Scale-Down);trial=0;trialFps=fps;low=0;}}
  else if(fps>57){low=0;high+=seconds;if(high>=raiseAfter&&Scale<Max-.001f){Scale=Mathf.Min(Max,Scale+Up);sinceRaise=0;high=0;}}
  else ResetTimers();
  return Scale;
 }
 public void ResetTimers(){low=high=0;}
}
public sealed class AdaptiveResolution:MonoBehaviour {
 public GabianGame game;
 readonly AdaptiveResolutionModel model=new AdaptiveResolutionModel();UniversalRenderPipelineAsset pipeline;float authored=1,elapsed;
 void Start(){pipeline=UniversalRenderPipeline.asset;if(pipeline)authored=pipeline.renderScale;else enabled=false;}
 void Update(){if(!game.started||game.paused||game.sectorLoading||!game.world.Ready){elapsed=0;model.ResetTimers();return;}elapsed+=Time.unscaledDeltaTime;if(elapsed<1)return;float scale=authored*model.Sample(game.fps,elapsed);elapsed=0;if(Mathf.Abs(pipeline.renderScale-scale)>.001f)pipeline.renderScale=scale;}
 void OnDestroy(){if(pipeline)pipeline.renderScale=authored;}
}
}
