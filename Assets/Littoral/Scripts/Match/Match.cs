using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
namespace Littoral {
public enum Phase { Menu, Service, Toss, Rally, Result, Finished }
public class Match:MonoBehaviour {
    public MatchSettings settings;
    public Championship.CompetitionNet indoorNet;
    public bool Indoor => indoorNet != null;
    public float TapeHeight => Indoor ? indoorNet.Height : Court.Net;
    public bool InBounds(Vector3 p) => Indoor ? Mathf.Abs(p.x)<=4.5f && Mathf.Abs(p.z)<=9f : Court.Inside(p);
    public Athlete[] players;
    public VolleyBall ball;
    public Material[] kits;
    public CameraRig view;
    public MatchAudio sounds;
    [HideInInspector] public Phase phase;
    [HideInInspector] public bool demo,paused,testing,wide;
    [HideInInspector] public int control,difficulty=1,firstServe,starter,teamChoice,rules;
    [HideInInspector] public float timer,power=.52f,yaw,pitch,zoom;
    [HideInInspector] public int touches,last=-1,serial,contacts,crossings,maxRally,pointHits;
    [HideInInspector] public int[] actions=new int[10];
    [HideInInspector] public Move lastMove;
    [HideInInspector] public string verdict="";
    [HideInInspector] public Vector3 drop;
    [System.NonSerialized] public Score score;
    [System.NonSerialized] public TeamPlan[] plans;
    Vector3 move;
    bool charging,launched,requestJump,requestServe;
    Move pending;
    float buffer,elapsed,previousZ,lockout,attackCharge;
    float oldStep;
    public bool Live=>phase==Phase.Toss||phase==Phase.Rally;
    public bool Human(int id)=>!demo && id==control;
    public string Team(int t)=>(t^teamChoice)==0?"AZURE":"SOL";
    static readonly string[] Names={"Kai","Nico","Leo","Rui"};
    public string Player(int id)=>Names[id^(teamChoice*2)];
    public Vector3 Aim=>new Vector3(Mathf.Clamp(yaw*.17f,-4.45f,4.45f)*-score.side,Court.Radius,Mathf.Clamp(5.85f+pitch*.17f,1.2f,Indoor?9.45f:8.45f)*-score.side);
    public Vector3 SetLane(int receiver)=>new Vector3((receiver%2==0?1:-1)*1.35f,0,2.55f*players[receiver].end);
    public Vector3 HitLane(int attacker)=>new Vector3((attacker%2==0?-1:1)*1.65f,0,1.04f*players[attacker].end);
    void Start(){
        if(!Indoor && !Application.isBatchMode)gameObject.AddComponent<BeachAtmosphere>();
        oldStep=Time.fixedDeltaTime;Time.fixedDeltaTime=Court.Step;
        foreach(var p in players)p.Bind();
        ball.Landed=Ground;
        ball.NetHit=()=>{if(Live){serial++;sounds?.Play(2);}};
        Begin(false);Menu();
    }
    void OnDestroy(){if(oldStep>0)Time.fixedDeltaTime=oldStep;Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    public void Menu(){
        Pause(false);phase=Phase.Menu;timer=0;
        ResetPoint();phase=Phase.Menu;view.Snap();
        SetCursor();
    }
    public void Begin(bool cpu){
        demo=cpu;paused=false;Time.timeScale=1;
        score=new Score(rules==0?settings.points:rules==1?7:3,rules==0?settings.decider:7,rules==0?settings.setsToWin:1,firstServe,starter);
        plans=new[]{new TeamPlan(0),new TeamPlan(1)};
        control=starter;serial=contacts=crossings=maxRally=0;actions=new int[10];
        for(int i=0;i<4;i++)players[i].rig.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial=kits[i^(teamChoice*2)];
        ResetPoint();SetCursor();view.Snap();
    }
    public void Pause(bool state){paused=state;Time.timeScale=state?0:1;SetCursor();}
    void SetCursor(){
        bool free=paused||phase==Phase.Menu||phase==Phase.Finished||demo||testing;
        Cursor.lockState=free?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=free;
    }
    void ResetPoint(){
        phase=Phase.Service; timer=elapsed=lockout=0;charging=launched=requestServe=requestJump=false;attackCharge=0;
        power=.55f;pending=lastMove=Move.None;last=-1;touches=pointHits=0;serial++;yaw=pitch=0;move=Vector3.zero;
        if(score.serving==0)control=score.Server;
        for(int i=0;i<4;i++){
            int side=score.End(i/2);bool server=i==score.Server;
            players[i].Place(new Vector3((i%2==0?-1:1)*1.85f,0,(server?(Indoor?9.7f:8.7f):score.serving==i/2?2.95f:4.65f)*side),side);
            players[i].role=server?Role.Server:Role.Defender;
        }
        Hold();drop=ball.Position;
    }
    void Hold(){
        var p=players[score.Server];ball.Hold(p.Pos+Vector3.up*1.34f+p.Front*.29f+p.transform.right*.18f);
    }
    static ButtonControl MouseButton(Mouse m,int b)=>b==0?m.leftButton:b==1?m.rightButton:m.middleButton;
    void Update(){
        if(testing||phase==Phase.Menu||phase==Phase.Finished)return;
        Keyboard k=Keyboard.current;Mouse m=Mouse.current;if(k==null||m==null)return;
        if(k[settings.pause].wasPressedThisFrame)Pause(!paused);
        if(paused)return;
        if(k[settings.wide].wasPressedThisFrame)wide=!wide;
        zoom=Mathf.Clamp(zoom-m.scroll.ReadValue().y*.006f,-2,4);
        if(demo)return;
        if(k[settings.swap].wasPressedThisFrame && phase!=Phase.Toss && !(phase==Phase.Service && score.serving==0)){control^=1;pending=Move.None;}
        Vector2 look=m.delta.ReadValue()*settings.aimSensitivity*5;
        yaw=Mathf.Clamp(yaw+look.x,-27,27);pitch=Mathf.Clamp(pitch+look.y,-25,17);
        int KeyAxis(Key a,Key b)=>(k[a].isPressed?1:0)-(k[b].isPressed?1:0);
        move=Vector3.ClampMagnitude(new Vector3(KeyAxis(settings.right,settings.left),0,KeyAxis(settings.forward,settings.back)),1)*-score.side*(k[settings.run].isPressed?settings.sprint:settings.jog);
        var attack=MouseButton(m,settings.attackButton);
        if(phase==Phase.Service && score.serving==0){
            if(attack.wasPressedThisFrame){charging=true;power=.22f;}
            if(charging)power=Mathf.Min(1,power+Time.deltaTime*.87f);
            if(charging && attack.wasReleasedThisFrame){requestServe=true;charging=false;}
        }
        if(phase!=Phase.Rally)return;
        if(k[settings.jump].wasPressedThisFrame)requestJump=true;
        if(attack.wasPressedThisFrame)attackCharge=0;
        if(attack.isPressed)attackCharge=Mathf.Clamp01(attackCharge+Time.deltaTime*1.65f);
        var user=players[control];
        Move chosen=k[settings.pass].isPressed?Move.Pass:MouseButton(m,settings.setButton).isPressed?Move.Set:
            attack.isPressed?Move.Spike:k[settings.defend].isPressed?(Mathf.Abs(user.Pos.z)<1.4f?Move.Block:Move.Dive):Move.None;
        if(chosen!=Move.None){pending=chosen;buffer=.35f;}
    }
    void FixedUpdate(){if(!testing)Tick(Court.Step);}
    public void Tick(float dt){
        if(paused||phase==Phase.Finished)return;
        timer+=dt;
        if(phase==Phase.Menu){
            foreach(var p in players)p.Step(Vector3.zero,ball.Position,settings,dt,p.id==score.Server);
            Hold();return;
        }
        ball.Step();
        if(phase==Phase.Result){
            foreach(var p in players)p.Step(Vector3.zero,ball.Position,settings,dt);
            if(timer>1.65f){ResetPoint();view.Snap();}return;
        }
        lockout-=dt;elapsed+=dt;
        var server=players[score.Server];
        if(phase==Phase.Service){
            Hold();
            if(requestServe||(!Human(server.id)&&timer>1.1f)){
                requestServe=false;phase=Phase.Toss;timer=0;server.Play(Move.Serve);
                ball.Launch(Vector3.up*3.95f,Vector3.zero);
            }
        }else if(phase==Phase.Rally){
            if(previousZ*ball.Position.z<0){
                if(Mathf.Abs(ball.Position.x)>(Indoor?4.5f:4f)-Court.Radius || ball.Position.y<TapeHeight-1f){Point(1-last/2,"Outside antenna");return;}
                crossings++;
            }
            previousZ=ball.Position.z;
            drop=Court.Flat(ball.Predict(Court.Radius,out _));
            foreach(var plan in plans)plan.Think(this,dt);
            if(!demo)HumanAction(dt);
        }
        for(int i=0;i<4;i++){
            var p=players[i];bool service=phase!=Phase.Rally && p==server;
            Vector3 desired=Human(i)?move:Vector3.ClampMagnitude(Court.Flat(p.goal-p.Pos)*6f,settings.sprint);
            if(service && phase==Phase.Toss)desired=Vector3.zero;
            if(Human(i) && phase==Phase.Rally && plans[0].receiver==i && (buffer>0 || p.striking)){
                Vector3 step=Court.Flat(p.goal-p.Pos);
                if(step.magnitude<1.05f && (move.sqrMagnitude<.01f || Vector3.Dot(move,step)>0))
                    desired=Vector3.ClampMagnitude(step*8,settings.jog);
            }
            if(phase==Phase.Rally){
                Vector3 away=Court.Flat(p.Pos-players[i^1].Pos);
                if(away.magnitude<.87f && p.id!=plans[p.Team].receiver)desired+=away.normalized*(.87f-away.magnitude)*7;
            }
            if(phase==Phase.Rally)PrepareShot(p,ref desired);
            p.Step(desired,ball.Position,settings,dt,service);
        }
        if(phase==Phase.Service){Hold();return;}
        if(lockout<=0)foreach(var p in players)if(TryContact(p))break;
        if(Live && (ball.Position.y<-.24f||Mathf.Abs(ball.Position.x)>19||Mathf.Abs(ball.Position.z)>21||elapsed>180)){
            Point(1-(last<0?score.serving:last/2),"Out");
        }
    }
    // Select a pre-roll from the same prediction used for shot choice. Keep human
    // movement authoritative. The approach is a fixed right-handed stride pattern.
    void PrepareShot(Athlete p,ref Vector3 desired){
        var plan=plans[p.Team];
        bool human=Human(p.id);
        Move wish=human?(buffer>0?pending:Move.None):plan.receiver==p.id?plan.intent:Move.None;
        float eta=plan.eta;
        Vector3 at=plan.intercept;
        if(human&&RallyMotion.Owns(wish)&&(plan.receiver!=p.id||plan.intent!=wish))
            at=ball.Predict(RallyMotion.Height(wish),out eta);
        if(!human&&plan.receiver==(p.id^1)&&plan.intent==Move.Set&&p.role==Role.Attacker){
            wish=Move.Spike;eta+=1.36f;
        }
        if(last==p.id && lastMove!=Move.Block && wish!=Move.Spike)wish=Move.None;
        if(human&&wish==Move.Spike&&last==p.id)wish=Move.None;
        if(human&&wish!=Move.None&&Vector3.Distance(Court.Flat(p.Pos),Court.Flat(at))>4.2f)wish=Move.None;
        p.Form.Prepare(ball,wish,eta);
        if((!human||move.sqrMagnitude<.01f)&&p.action!=Move.Dive){
            if(wish==Move.Spike&&eta<=1.38f&&plan.receiver==p.id){
                var route=RallyMotion.Route(p,at,eta);
                var delta=route-Court.Flat(p.Pos);
                if(!human||delta.magnitude<1.15f){
                    var next=RallyMotion.Route(p,at,eta-Court.Step);
                    desired=Vector3.ClampMagnitude((next-route)/Court.Step+delta*7,settings.sprint);
                }
            }
            if(p.Form.Sequence==Move.Spike&&p.Form.TimeInSequence>=AttackTrack.Lift&&p.Form.TimeInSequence<2.50f){
                desired=p.Grounded?Vector3.zero:p.Front*.72f;
            }
            // Transfer the small defensive step back to the gameplay root only
            // while idle. A movement input or the next shot takes priority.
            if(human&&wish==Move.None&&p.Form.Sequence==Move.Spike&&p.Grounded){
                float t=p.Form.TimeInSequence;
                if(t>=2.50f&&t<AttackTrack.Duration)
                    desired=p.Front*((AttackTrack.Travel(t+Court.Step)-AttackTrack.Travel(t))/Court.Step);
            }
            if(p.action==Move.Pass)desired=Vector3.zero;
        }
    }
    void HumanAction(float dt){
        var p=players[control];
        if(requestJump){p.Jump(settings.jumpSpeed);requestJump=false;}
        buffer-=dt;
        if(pending==Move.None||buffer<0||!p.CanPlay||last==control && lastMove!=Move.Block)return;
        // A block can return before the hitter lands. Do not restart the same
        // swing from the follow-through. A defensive input remains available.
        if(pending==Move.Spike&&p.Form.Sequence==Move.Spike&&p.Form.TimeInSequence>=AttackTrack.Hit&&p.Form.TimeInSequence<2.50f)return;
        float y=pending==Move.Spike?RallyMotion.SpikeHeight:pending==Move.Set?2.02f:pending==Move.Block?2.68f:pending==Move.Dive?.61f:RallyMotion.PassHeight;
        var at=ball.Predict(y,out float eta);
        if(Vector3.Distance(Court.Flat(p.Pos),Court.Flat(at))>2.5f)return;
        if(pending==Move.Spike && p.Grounded && eta<=AttackTrack.JumpLead+Court.Step*.5f && eta>.2f)p.Jump(settings.jumpSpeed);
        if(eta>Court.Lead(pending)+(RallyMotion.Owns(pending)?.005f:.025f) && pending!=Move.Block)return;
        if(pending==Move.Block)p.Jump(settings.jumpSpeed);
        p.Play(pending);pending=Move.None;
    }
#if UNITY_EDITOR
    public long ContactTicks {get;private set;}
    public int ContactAttempts {get;private set;}
#endif
    bool TryContact(Athlete p){
        if(!p.striking||!p.Window)return false;
#if UNITY_EDITOR
        long start=System.Diagnostics.Stopwatch.GetTimestamp();
        bool accepted=ResolveContact(p);
        ContactTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
        ContactAttempts++;
        return accepted;
#else
        return ResolveContact(p);
#endif
    }
    bool ResolveContact(Athlete p){
        Move kind=p.action;int team=p.Team;
        if(RallyMotion.Owns(kind)&&!p.Form.ContactReady)return false;
        if(phase==Phase.Toss && p.id!=score.Server)return false;
        if(kind==Move.Block && (Mathf.Abs(ball.Position.z)>.32f || ball.Position.y<TapeHeight+.04f || last/2==team))return false;
        if(ball.Position.z*p.end<-.12f || (kind==Move.Block && lastMove==Move.Serve))return false;
        float separation=Vector3.Distance(ball.Position,p.ContactPoint(ball.Position));
        if(separation>(kind==Move.Block?.315f:.265f))return false;
        p.Consume();
        if(last==p.id && lastMove!=Move.Block){Point(1-team,"Double contact");return true;}
        touches=last>=0 && last/2==team?touches+1:1;
        if(touches>3){Point(1-team,"Four touches");return true;}
        Vector3 goal,spin=Vector3.zero;float duration;
        bool human=Human(p.id);
        if(kind==Move.Serve){
            goal=human?Aim:new Vector3(Random.Range(-3.1f,3.1f),Court.Radius,-p.end*Random.Range(4.3f,7.5f));
            duration=Mathf.Lerp(1.93f,1.28f,human?power:Random.Range(.35f,.84f));
            spin=p.transform.right*9;phase=Phase.Rally;launched=true;elapsed=0;
        } else if(kind==Move.Block){
            var v=ball.Speed;v.z=-p.end*Mathf.Max(2,Mathf.Abs(v.z)*.45f);v.x*=.57f;v.y=Mathf.Clamp(-v.y*.38f-1.5f,-3,1);
            Hit(p,v,-ball.body.angularVelocity*.4f);return true;
        } else if(kind==Move.Spike||touches>=3){
            goal=human?Aim:plans[team].Attack(this,p.end);goal.y=Court.Radius;
            duration=kind==Move.Spike?Mathf.Clamp(Vector3.Distance(ball.Position,goal)/Mathf.Lerp(11,18,human?attackCharge:.71f),.49f,.94f):1.34f;
            if(!human && kind==Move.Spike && Random.value<.24f)duration=Random.Range(.86f,1.09f);
            spin=p.transform.right*(kind==Move.Spike?27:6);score.attacks[team]++;
        }else{
            bool set=kind==Move.Set || touches==2;
            goal=set?HitLane(p.id^1):SetLane(p.id);
            if(Human(p.id^1))goal=Vector3.Lerp(goal,Court.Flat(players[p.id^1].Pos)+players[p.id^1].Front*(set?.26f:.32f),set?.55f:.84f);
            if(human)goal.x+=Aim.x*.29f;
            goal.y=set?2.82f:2.02f;duration=set?1.38f:1.48f;
            spin=p.transform.right*-4;
        }
        Hit(p,VolleyBall.Solve(ball.Position,goal,duration,spin),spin);return true;
    }
    void Hit(Athlete p,Vector3 velocity,Vector3 spin){
        if(Human(p.id)&&RallyMotion.Owns(p.action)&&pending==p.action){pending=Move.None;buffer=0;}
        last=p.id;lastMove=p.action;actions[(int)lastMove]++;serial++;contacts++;maxRally=Mathf.Max(maxRally,++pointHits);
        lockout=.115f;previousZ=ball.Position.z;
        ball.Launch(velocity,spin);sounds?.Play(lastMove==Move.Spike||lastMove==Move.Serve?1:0);
    }
    void Ground(Vector3 pos){
        if(!Live)return;
        int t=last<0?score.serving:last/2;
        bool inside=InBounds(pos);int winner=inside?(pos.z*score.side>0?1:0):1-t;
        if(!launched)winner=1-score.serving;
        string why=!inside?"Out":winner!=t?"Side out":lastMove==Move.Serve?"Ace":lastMove==Move.Block?"Stuff block":lastMove==Move.Spike?"Kill":"In";
        Point(winner,why);
    }
    void Point(int team,string reason){
        if(!Live)return;
        int t=last<0?score.serving:last/2;
        if(t!=team)score.errors[t]++;
        else if(lastMove==Move.Serve)score.aces[team]++;
        else if(lastMove==Move.Block)score.blocks[team]++;
        else if(lastMove==Move.Spike)score.kills[team]++;
        bool set=score.Award(team);
        verdict=Team(team)+"   /   "+(set?"Set won":reason);
        phase=score.winner>=0?Phase.Finished:Phase.Result;timer=0;SetCursor();sounds?.Play(3);
    }
}
}
