using UnityEngine;
namespace Littoral {
[RequireComponent(typeof(Rigidbody),typeof(SphereCollider))]
public class VolleyBall:MonoBehaviour {
    public Rigidbody body;
    public Vector3 Position=>body.position;
    public Vector3 Speed=>body.linearVelocity;
    public System.Action<Vector3> Landed;
    public System.Action NetHit;
    public int netHits, sandHits;
    public void Hold(Vector3 p){
        if(!body.isKinematic){body.linearVelocity=body.angularVelocity=Vector3.zero;body.isKinematic=true;}
        body.position=p;
    }
    public void Launch(Vector3 v,Vector3 spin){
        body.isKinematic=false;
        body.linearVelocity=v; body.angularVelocity=spin;
        body.maxAngularVelocity=65;
    }
    // Drag on a 270 g, 21 cm ball plus a bounded Magnus term. Gravity comes from PhysX.
    static Vector3 Air(Vector3 v,Vector3 spin)=>-.016f*v.magnitude*v+.005f*Vector3.Cross(spin,v);
    public void Step(){
        if(!body.isKinematic) body.AddForce(Air(Speed,body.angularVelocity),ForceMode.Acceleration);
    }
    public static void Integrate(ref Vector3 p,ref Vector3 v,Vector3 spin,float dt){
        v+=(Physics.gravity+Air(v,spin))*dt; p+=v*dt;
    }
    public static Vector3 Solve(Vector3 from,Vector3 to,float time,Vector3 spin){
        int n=Mathf.Max(1,Mathf.RoundToInt(time/Court.Step));
        time=n*Court.Step;
        Vector3 velocity=(to-from)/time-.5f*Physics.gravity*(time+Court.Step);
        for(int k=0;k<4;k++){
            Vector3 p=from,v=velocity;
            for(int i=0;i<n;i++) Integrate(ref p,ref v,spin,Court.Step);
            velocity+=(to-p)/time*1.12f;
        }
        return velocity;
    }
    public Vector3 Predict(float height,out float seconds){
        Vector3 p=Position,v=Speed,spin=body.angularVelocity;
        for(int i=1;i<=420;i++){
            Vector3 prev=p;
            Integrate(ref p,ref v,spin,Court.Step);
            if(p.y<=height && v.y<0){
                float fraction=Mathf.InverseLerp(prev.y,p.y,height);
                seconds=(i-1+fraction)*Court.Step;
                return Vector3.Lerp(prev,p,fraction);
            }
        }
        seconds=4.2f; return p;
    }
    void OnCollisionEnter(Collision c){
        if(c.collider.name=="Sand"){
            sandHits++; Landed?.Invoke(c.GetContact(0).point);
        } else {netHits++; NetHit?.Invoke();}
    }
}
}
