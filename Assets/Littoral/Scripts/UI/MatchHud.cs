using UnityEngine;
namespace Littoral {
public class MatchHud:MonoBehaviour {
    public Match m;
    public Font display,body;
    public Texture2D emblem,fade;
    static readonly Color ink=new Color(.029f,.085f,.138f,.96f),ice=new Color(.76f,.85f,.89f),lime=new Color(.84f,1,.22f),warm=new Color(1,.38f,.19f),aqua=new Color(.1f,.81f,.87f);
    static readonly Color white=Color.white;
    static readonly string[] levels={"Easy","Normal","Hard","Very hard"};
    float w,h,scale;
    GUIStyle title,text;
    bool help;
    void Panel(float x,float y,float width,float height,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);GUI.color=white;
    }
    void Label(string s,float x,float y,float width,float height,int size,Color c,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft){
        var style=bold?title:text;style.fontSize=size;style.normal.textColor=c;style.alignment=align;
        GUI.Label(new Rect(x,y,width,height),s,style);
    }
    bool Button(string s,float x,float y,float width,float height,bool bright=false){
        var r=new Rect(x,y,width,height);bool over=r.Contains(Event.current.mousePosition);
        Panel(x,y,width,height,bright?(over?white:lime):over?new Color(.13f,.27f,.34f):new Color(.12f,.22f,.29f,.89f));
        Label(s,x+14,y-1,width-27,height,bright?25:21,bright?ink:white,true,TextAnchor.MiddleCenter);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    int Option(string field,string value,int index,int n,float x,float y){
        var r=new Rect(x,y,368,43);
        if(r.Contains(Event.current.mousePosition))Panel(x,y,368,43,new Color(.28f,.53f,.62f,.27f));
        Label(field,x,y,140,42,18,ice);
        Label(value,x+110,y,225,42,21,white,false,TextAnchor.MiddleRight);
        Label("›",x+347,y-2,20,42,29,lime,true);
        Panel(x,y+42,368,1,new Color(.65f,.9f,1,.22f));
        if(GUI.Button(r,GUIContent.none,GUIStyle.none))return(index+1)%n;
        return index;
    }
    void OnGUI(){
        if(m==null||m.score==null)return;
        scale=Mathf.Min(Screen.width/1136f,Screen.height/720f);
        w=Screen.width/scale;h=Screen.height/scale;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        title??=new GUIStyle{font=display};text??=new GUIStyle{font=body};
        if(m.phase==Phase.Menu){Menu();return;}
        if(m.phase==Phase.Finished){Finish();return;}
        if(m.paused){PausePanel();return;}
        var s=m.score;
        float x=30,y=26;
        Panel(x,y,264,26,ink);Label("SET  "+s.setNo+"      /      TO  "+s.Target,x+13,y,136,26,15,ice);Label("SETS    PTS",x+159,y,103,26,15,ice);
        for(int i=0;i<2;i++){
            float yy=y+27+i*39;
            Panel(x,yy,264,38,ink);Panel(x,yy,5,38,(i^m.teamChoice)==0?aqua:warm);
            Label(m.Team(i),x+14,yy-1,110,38,24,white,true);
            if(i==s.serving)Panel(x+125,yy+16,7,7,lime);
            Label(s.sets[i].ToString(),x+153,yy,39,38,22,ice,false,TextAnchor.MiddleCenter);
            Panel(x+202,yy,62,38,i==s.serving?lime:white);Label(s.points[i].ToString(),x+202,yy-2,62,38,29,ink,true,TextAnchor.MiddleCenter);
        }
        Panel(w-251,y,221,54,ink);
        Label(m.Player(0)+"  /  "+m.Player(1),w-238,y+3,190,23,17,m.teamChoice==0?aqua:warm);
        Label(m.Player(2)+"  /  "+m.Player(3),w-238,y+26,190,23,17,m.teamChoice==0?warm:aqua);
        if(s.SetPoint(0)||s.SetPoint(1)){
            Panel(x,y+105,264,27,lime);Label(s.MatchPoint(0)||s.MatchPoint(1)?"MATCH POINT":"SET POINT",x+13,y+105,243,26,18,ink,true);
        }
        if(m.phase==Phase.Result){
            Panel(w/2-160,h*.28f,320,56,ink);Label(m.verdict.ToUpperInvariant(),w/2-160,h*.28f-2,320,56,31,lime,true,TextAnchor.MiddleCenter);
        }else{
            if(!m.demo){
                var player=m.players[m.control];
                var v=m.view.lens.WorldToScreenPoint(player.Pos+Vector3.up*2.17f);
                var screenBall=m.view.lens.WorldToScreenPoint(m.ball.transform.position);
                if(v.z>0 && (Mathf.Abs(v.x-screenBall.x)>62*scale || Mathf.Abs(v.y-screenBall.y)>40*scale)){
                    float px=v.x/scale,py=h-v.y/scale;
                    Panel(px-39,py-12,78,24,lime);Label(m.Player(m.control).ToUpperInvariant(),px-39,py-13,78,24,17,ink,true,TextAnchor.MiddleCenter);
                }
                if(m.phase==Phase.Service&&s.serving==0||m.phase==Phase.Rally)Marker(m.Aim,lime,14);
                if(m.phase==Phase.Rally&&m.drop.z*s.side>0 && m.plans[0].receiver>=0){
                    var receiver=m.players[m.plans[0].receiver];
                    Marker(receiver.goal,receiver.id==m.control?white:aqua,19);
                }
            }
            string guide=m.demo?"SPECTATING     /     "+levels[m.difficulty].ToUpperInvariant()+" AI":m.phase==Phase.Service?(s.serving==0?"AIM WITH MOUSE     /     HOLD AND RELEASE ATTACK TO SERVE":"RECEIVE     /     HOLD "+m.settings.pass.ToString().ToUpperInvariant()+" FOR A FOREARM PASS"):m.Player(m.control).ToUpperInvariant()+"     /     "+m.players[m.control].role.ToString().ToUpperInvariant()+"      •      "+m.settings.swap.ToString().ToUpperInvariant()+"   SWITCH";
            Panel(30,h-65,478,38,ink);Label(guide,44,h-66,458,38,17,white);
            if(!m.demo && m.phase==Phase.Service && s.serving==0){
                Panel(30,h-29,478,5,ink);Panel(30,h-29,478*m.power,5,lime);
            }
        }
        Panel(w-259,h-65,229,38,ink);Label(m.settings.wide+"   CAMERA       "+m.settings.pause+"   PAUSE",w-249,h-66,210,38,16,ice,false,TextAnchor.MiddleCenter);
    }
    void Marker(Vector3 p,Color color,float span){
        var screen=m.view.lens.WorldToScreenPoint(p);if(screen.z<0)return;
        float x=screen.x/scale,y=h-screen.y/scale;
        Panel(x-span-1,y-2,span*2+2,5,ink);Panel(x-2,y-span*.55f,5,span*1.1f,ink);
        Panel(x-span,y-1,span*2,3,color);Panel(x-1,y-span*.5f,3,span,color);
    }
    void Menu(){
        GUI.DrawTexture(new Rect(0,0,w*.75f,h),fade);
        float x=65,y=h*.5f-303;
        GUI.DrawTexture(new Rect(x,y+3,46,46),emblem);
        Label(m.Indoor?"INDOOR   /   VOLLEYBALL":"BEACH   /   VOLLEYBALL",x+60,y+2,330,44,21,lime,true);
        Label("LITTORAL",x-6,y+33,520,112,105,white,true);
        if(help){Guide(x,y+172);if(Button("BACK",x,y+536,368,49,true))help=false;return;}
        Label("EXHIBITION     /     2 v 2",x,y+155,380,32,20,lime,true);
        m.teamChoice=Option("Your team",m.Team(0),m.teamChoice,2,x,y+199);
        m.starter=Option("First player",m.Player(m.starter),m.starter,2,x,y+242);
        m.difficulty=Option("Opponents",levels[m.difficulty],m.difficulty,4,x,y+285);
        m.rules=Option("Format",m.rules==0?"Best of "+(2*m.settings.setsToWin-1)+"   /   "+m.settings.points+" points":m.rules==1?"One set   /   7 points":"One set   /   3 points",m.rules,3,x,y+328);
        m.firstServe=Option("First serve",m.Team(m.firstServe),m.firstServe,2,x,y+371);
        if(Button("PLAY MATCH",x,y+449,368,56,true))m.Begin(false);
        if(Button("WATCH AI",x,y+514,180,46))m.Begin(true);
        if(Button("CONTROLS",x+188,y+514,180,46))help=true;
        if(GUI.Button(new Rect(x,y+576,100,34),GUIContent.none,GUIStyle.none))Application.Quit();
        Label("QUIT",x,y+575,100,34,17,ice);
        Label(m.Indoor?"ARENA     /     COURT  01":"SOL COAST     /     COURT  01",w-304,h-62,265,34,18,white,true,TextAnchor.MiddleRight);
    }
    void Guide(float x,float y){
        var s=m.settings;
        string Btn(int i)=>i==0?"LMB":i==1?"RMB":"MMB";
        string[] lines={s.forward+" "+s.left+" "+s.back+" "+s.right+"     Move       "+s.run+"     Sprint",s.jump+"     Jump       "+s.swap+"     Switch player",Btn(s.attackButton)+"     Hold and release to serve",Btn(s.attackButton)+"     Hold to jump and spike",Btn(s.setButton)+"     Overhead set       "+s.pass+"     Forearm pass",s.defend+"     Block near net or dive in the backcourt","Mouse     Aim       Wheel     Zoom",s.wide+"     Wide camera       "+s.pause+"     Pause","Move onto the white cross to receive.","Hold a shot early to time the contact."};
        for(int i=0;i<lines.Length;i++)Label(lines[i],x,y+32*i,435,32,19,i>=8?lime:white);
    }
    void PausePanel(){
        float x=w/2-184,y=h/2-280;Panel(0,0,w,h,new Color(0,.03f,.08f,.45f));Panel(x-35,y-23,438,606,ink);
        Label("TIME OUT",x,y,368,68,49,white,true);Guide(x,y+78);
        if(Button("RESUME",x,y+424,368,52,true))m.Pause(false);
        if(Button("RESTART",x,y+486,180,46))m.Begin(m.demo);
        if(Button("MAIN MENU",x+188,y+486,180,46))m.Menu();
    }
    void Finish(){
        float x=w/2-226,y=h/2-245;
        Panel(x-36,y-33,524,558,ink);Label("FULL TIME",x,y,450,30,18,lime,true);
        var s=m.score;Label(m.Team(s.winner)+" WINS",x,y+22,456,74,59,white,true);
        Label(m.Team(0)+"        "+m.Team(1),x,y+111,449,30,21,lime,true,TextAnchor.MiddleRight);
        int[][] stats={s.sets,s.total,s.attacks,s.kills,s.aces,s.blocks,s.errors};
        string[] labels={"Sets won","Total points","Attacks","Kills","Aces","Blocks","Errors"};
        for(int i=0;i<stats.Length;i++){
            float yy=y+148+i*37;Panel(x,yy,452,1,new Color(1,1,1,.17f));Label(labels[i],x,yy,200,37,20,ice);
            for(int j=0;j<2;j++)Label(stats[i][j].ToString(),x+302+j*79,yy,71,37,22,white,true,TextAnchor.MiddleCenter);
        }
        if(Button("REMATCH",x,y+432,220,53,true))m.Begin(m.demo);
        if(Button("MAIN MENU",x+230,y+432,222,53))m.Menu();
    }
}
}
