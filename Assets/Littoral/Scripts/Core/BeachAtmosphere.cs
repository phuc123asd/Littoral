using UnityEngine;
namespace Littoral {
public sealed class BeachAtmosphere:MonoBehaviour {
    Match match;
    Vector3[] footprints=new Vector3[4];
    float[] distance=new float[4];
    int points;
    void Start(){match=GetComponent<Match>();}
    void Update(){
        var sounds=match.sounds;
        if(!sounds)return;
        sounds.SyncWaves();
        if(match.score==null||match.paused)return;
        int current=match.score.total[0]+match.score.total[1];
        if(current>points)sounds.PlayEffect(sounds.cheeringTiming,sounds.cheeringClip,sounds.cheering);
        points=current;
        for(int i=0;i<4;i++){
            var p=match.players[i];
            float travel=Vector3.Distance(footprints[i],p.Pos);footprints[i]=p.Pos;
            if(!p.Grounded||travel>.75f)continue;
            distance[i]+=travel;
            if(distance[i]<.98f)continue;
            distance[i]=0;
            bool player=i==match.control;
            var clip=player ? sounds.playerStepsClip : sounds.aiStepsClip;
            sounds.PlayEffect(player ? sounds.playerStepsTiming : sounds.aiStepsTiming,
                clip,player ? sounds.playerSteps : sounds.aiSteps);
        }
    }
}
}
