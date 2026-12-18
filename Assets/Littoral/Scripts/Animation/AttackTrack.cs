using UnityEngine;

namespace Littoral {
// Right-handed Phase 3 route in player-local metres. Gameplay supplies the actual
// court translation and jump, so the pose removes their authored equivalents.
internal static class AttackTrack {
    public const float Lift=1.40f, Land=2.17f, Hit=1.78f, Start=1.59f, End=2.11f, Duration=3.2f;
    public const float JumpLead=Hit-Lift;
    static float S(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static float Ease(float a,float b,float c,float d,float t)=>S(a,b,t)*(1-S(c,d,t));
    static AnimationCurve Track(params float[] p){
        var keys=new Keyframe[p.Length/3];
        for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(p[i*3],p[i*3+1],p[i*3+2],p[i*3+2]);
        return new AnimationCurve(keys);
    }
    // Hermite tangents are velocities. Contact slopes match the flight parabola.
    static readonly AnimationCurve z=Track(0,-2.64f,0,.16f,-2.625f,.2f,.42f,-2.415f,1.63f,
        .66f,-1.92f,2.75f,.84f,-1.34f,3.65f,1,-.718f,3.55f,1.18f,-.238f,1.53f,
        1.29f,-.131f,.75f,Lift,-.054f,.72f,Land,.5004f,.72f,2.34f,.56f,0,2.50f,.533f,-.31f,
        2.79f,.258f,-1.45f,3.09f,-.028f,-.36f,Duration,-.054f,0);
    static readonly AnimationCurve y=Track(0,.875f,0,.19f,.829f,-.05f,.32f,.90f,.14f,.455f,.848f,0,.575f,.918f,0,
        .727f,.833f,0,.866f,.895f,0,1f,.797f,-.67f,1.21f,.725f,0,1.32f,.786f,1.38f,Lift,.967f,4.10f,
        Land,.967f,-4.10f,2.31f,.714f,0,2.53f,.865f,.24f,2.69f,.903f,0,2.81f,.84f,0,2.98f,.888f,0,3.17f,.845f,0,Duration,.845f,0);
    static readonly AnimationCurve x=Track(0,0,0,.28f,-.055f,0,.54f,.045f,0,.79f,-.045f,0,1.05f,.053f,0,1.30f,.004f,-.018f,
        Lift,0,0,Land,0,0,2.38f,-.025f,0,2.60f,-.06f,0,2.93f,.072f,0,Duration,.005f,0);
    public static Vector3 Pelvis(float t){
        float alt=t>Lift&&t<Land?.967f+5.4f*(t-Lift)*(Land-t):y.Evaluate(t);
        return new Vector3(x.Evaluate(t),alt,z.Evaluate(t));
    }
    public static float Travel(float t)=>z.Evaluate(t);
    // Spread extension and flexion across the support boundary. A small pelvis offset
    // decays into the airborne arc, preserving the authored hand apex and strike time.
    static float Transfer(float t){
        float d=Mathf.Min(t-Lift,Land-t);
        if(d>=0)return -.026f*(1-S(0,.235f,d));
        // The first landing impulse builds sooner than the final upward extension.
        float u=Mathf.Clamp01(1+d/(t< Lift?.042f:.038f));
        return -.026f*u*u*u+.009f*Ease(-.095f,-.044f,-.034f,0,d);
    }
    public static Vector3 Offset(float t){
        var p=Pelvis(t);
        if(t>Lift&&t<Land)p.y-=5.4f*(t-Lift)*(Land-t);
        return new Vector3(p.x,p.y+Transfer(t),0);
    }
    public static float SampleTime(float t){
        int i=t<Start?0:t<End?1:2;
        // Ease the hand after contact so the ball clears the fingertips as it departs.
        // Preserve the time of the marked pose. The slow-down is repaid within the follow-through.
        float dt=t-Hit;
        float handTime=t;
        if(i==1){
            if(dt>=0)handTime-=.33f*dt*(1-S(.006f,.094f,dt));
            else handTime-=.095f*dt*Ease(-.15f,-.079f,-.012f,0,dt);
        }
        return handTime-(i==0?0:i==1?Start:End);
    }
}
}
