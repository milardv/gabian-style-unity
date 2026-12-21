using UnityEngine;
namespace GabianStyle {
// Adapt decorative density with a wide deadband; terrain, streets and vehicle physics
// keep their own streaming/simulation budgets.
public sealed class SceneryBudgetModel {
 public float Ratio{get;private set;}=.6f;
 float lowSeconds,highSeconds;
 public float Sample(float fps,float seconds){if(fps<=0||float.IsNaN(fps)||float.IsInfinity(fps)||seconds<=0)return Ratio;if(fps<32){highSeconds=0;lowSeconds+=seconds;if(lowSeconds>=3){Ratio=Mathf.Max(.35f,Ratio-.1f);lowSeconds=0;}}else if(fps>55){lowSeconds=0;highSeconds+=seconds;if(highSeconds>=15){Ratio=Mathf.Min(1,Ratio+.05f);highSeconds=0;}}else ResetTimers();return Ratio;}
 public void ResetTimers(){lowSeconds=highSeconds=0;}
}
public sealed class SceneryBudget:MonoBehaviour {
 public GabianGame game;
 readonly SceneryBudgetModel model=new SceneryBudgetModel();float elapsed;
 void Update(){if(!game.started||game.paused||game.sectorLoading||!game.world.Ready){elapsed=0;model.ResetTimers();return;}elapsed+=Time.unscaledDeltaTime;if(elapsed<1)return;game.sceneryScale=model.Sample(game.fps,elapsed);elapsed=0;}
}
}
