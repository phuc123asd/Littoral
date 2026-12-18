using UnityEngine;
namespace Littoral {
public sealed class TeamPlan {
    public int receiver;
    public Vector3 intercept;
    public float eta;
    public Move intent;
    int serial=-1;
    float wait;
    Vector3 miss;
    readonly int team;
    public TeamPlan(int id){team=id;}
    static Vector3 Spot(float x,float z,int end)=>new Vector3(x,0,z*end);
    public void Think(Match match,float dt){
        var p=match.players;var ball=match.ball;int a=team*2,b=a+1,end=p[a].end;
        int touches=match.last/2==team?match.touches:0;
        int level=team==0?2:match.difficulty;
        Vector3 land=match.drop;
        if(match.lastMove==Move.Spike && match.last/2!=team)land=Court.Flat(ball.Predict(1.19f,out _));
        bool ours=land.z*end>0 && (match.last/2!=team || touches<3);
        if(!ours){
            receiver=-1;serial=-1;
            float shift=Mathf.Clamp(land.x*.28f,-1,1);
            for(int i=a;i<=b;i++){
                p[i].role=Role.Defender;p[i].goal=Spot((i==a?-1.85f:1.85f)+shift,4.45f,end);
            }
            if(match.touches==2 && match.last/2!=team && level>0 && Mathf.Abs(land.z)<3){
                land=ball.Predict(2.82f,out _);
                int front=Mathf.Abs(p[a].Pos.x-land.x)<Mathf.Abs(p[b].Pos.x-land.x)?a:b;
                p[front].role=Role.Blocker;p[front].goal=Spot(land.x,.32f,end);
                p[front^1].goal=Spot(-land.x*.38f,5.3f,end);
                if(!match.Human(front) && Mathf.Abs(p[front].Pos.x-land.x)<.67f && ball.Speed.y<0 && ball.Position.y<3.87f && p[front].Grounded && p[front].CanPlay){
                    p[front].Jump(match.settings.jumpSpeed);p[front].Play(Move.Block);
                }
            }
            return;
        }
        if(serial!=match.serial){
            serial=match.serial;
            wait=new[]{.24f,.15f,.09f,.048f}[level];
            float error=new[]{.34f,.21f,.105f,.048f}[level];
            miss=new Vector3(Random.Range(-error,error),0,Random.Range(-error,error));
            receiver=touches>0?match.last^1:((Court.Flat(p[a].Pos)-land).sqrMagnitude<(Court.Flat(p[b].Pos)-land).sqrMagnitude?a:b);
            if(touches==0 && p[receiver].action==Move.Block)receiver^=1;
            if(match.lastMove==Move.Block && touches==1 && (p[match.last].Pos-land).sqrMagnitude<(p[receiver].Pos-land).sqrMagnitude)receiver=match.last;
        }
        wait-=dt;
        Athlete r=p[receiver],partner=p[receiver^1];
        intent=touches==0?Move.Pass:touches==1?Move.Set:Move.Spike;
        float y=touches==0?RallyMotion.PassHeight:touches==1?2.01f:RallyMotion.SpikeHeight;
        float forward=touches==0?RallyMotion.PassDepth:.29f;
        intercept=ball.Predict(y,out eta);
        Vector3 goal=Court.Flat(intercept)-r.Front*forward+miss;
        if(intent==Move.Spike)goal=RallyMotion.Route(r,intercept,eta)+miss;
        if(intent==Move.Pass && eta<.23f && Vector3.Distance(Court.Flat(r.Pos),goal)>1.23f){
            intent=Move.Dive;intercept=ball.Predict(.64f,out eta);goal=Court.Flat(intercept)-r.Front*.94f;
        }
        r.role=touches==0?Role.Receiver:touches==1?Role.Setter:Role.Attacker;
        partner.role=touches==0?Role.Setter:touches==1?Role.Attacker:Role.Defender;
        if(wait<=0)r.goal=goal;
        partner.goal=touches==0?match.SetLane(receiver):touches==1?RallyMotion.Route(partner,match.HitLane(receiver^1),1.38f):Spot(-Mathf.Sign(goal.x)*1.75f,3.6f,end);
        if(match.Human(receiver)||wait>0||ball.Speed.y>0||!r.CanPlay)return;
        float distance=Vector3.Distance(Court.Flat(r.Pos),goal);
        if(intent==Move.Spike && eta<=AttackTrack.JumpLead+Court.Step*.5f && distance<1.34f && r.Grounded)r.Jump(match.settings.jumpSpeed);
        if(eta<=Court.Lead(intent)+.005f && distance<(intent==Move.Dive?2.1f:1.18f)){
            if(intent==Move.Spike && r.Grounded)intent=Move.Set;
            r.Play(intent);
        }
    }
    public Vector3 Attack(Match m,int end){
        int a=(1-team)*2;int level=team==0?2:m.difficulty;
        Vector3 best=Spot(Random.Range(-2.8f,2.8f),Random.Range(4.2f,7.1f),-end);
        float high=-1;
        for(int j=0;j<=level*2;j++){
            Vector3 spot=Spot(Random.Range(-3.65f,3.65f),Random.Range(3.7f,7.52f),-end);
            float gap=Mathf.Min((m.players[a].Pos-spot).sqrMagnitude,(m.players[a+1].Pos-spot).sqrMagnitude);
            if(gap>high){best=spot;high=gap;}
        }
        return best+new Vector3(Random.Range(-1f,1f),0,Random.Range(-1f,1f))*(3-level)*.31f;
    }
}
}
