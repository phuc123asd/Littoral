using UnityEngine;
namespace Littoral {
public class CameraRig:MonoBehaviour {
    public Match match;
    public Camera lens;
    Vector3 drift;
    bool initial=true;
    public void LateUpdate(){
        var m=match;if(m.score==null||m.paused)return;
        bool menu=m.phase==Phase.Menu;
        int side=m.players[m.control].end;
        Vector3 player=m.players[m.control].Pos;
        Vector3 ball=m.ball.transform.position;
        float depth=Mathf.Clamp(player.z*side,1,9);
        Vector3 aim=new Vector3(player.x*.35f+ball.x*.22f,1.08f+Mathf.Clamp(ball.y-2,0,4)*.28f,side*(depth*.4f-.7f));
        float extra=m.wide?4:0;
        Vector3 pos=new Vector3(player.x*.75f+ball.x*.1f,4.2f+depth*.14f+extra*.7f+m.zoom*.26f,side*(depth+6.2f+m.zoom+extra));
        pos=aim+Quaternion.Euler(0,m.yaw*.39f,0)*(pos-aim);
        aim.y+=m.pitch*.034f;
        pos.z=side*Mathf.Max(7.2f,side*pos.z);
        if(menu){
            pos=new Vector3(6.8f+.7f*Mathf.Sin(m.timer*.15f),2.55f,-11.8f);
            aim=new Vector3(-1.4f,1.04f,-.6f);
        }
        if(!menu && Physics.SphereCast(aim,.24f,pos-aim,out var hit,(pos-aim).magnitude) && hit.collider.name=="Padded post")
            pos.y+=1.6f;
        float dt=Time.unscaledDeltaTime;
        float k=initial?1:1-Mathf.Exp(-7*dt);
        transform.position=initial?pos:Vector3.SmoothDamp(transform.position,pos,ref drift,.18f,100,dt);
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(aim-transform.position),k);
        lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,menu?43:m.wide?50:57,k);
        initial=false;
    }
    public void Snap(){initial=true;LateUpdate();}
}
}
