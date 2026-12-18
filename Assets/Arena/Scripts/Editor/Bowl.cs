using UnityEngine;
using UnityEditor;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Championship.Editor {
public static partial class ArenaBuilder {
    const int Rows=36, Split=15;
    const float Pitch=.79f;
    // Sectors are chords of two concentric ellipses, with identical opposite sections.
    static float Run(int r)=>r*Pitch+(r>=Split?2.5f:0);
    static float Rise(int r)=>1.48f+.302f*r+.0022f*r*r+(r>=Split?1.05f:0);
    static V Corner(float a,float run,float y)=>new V((14.65f+run)*Sin(a),y,(20.1f+run)*Cos(a));
    static void Rail(Batch b,V a,V z,int posts,float h=.97f){
        for(int j=0;j<=posts;j++){
            V p=V.Lerp(a,z,j/(float)posts);
            b.Beam("Silver",p,p+U*h,.047f);
            b.Box("Smoke",p+.04f*U,new V(.105f,.08f,.105f));
        }
        b.Pipe("Silver",a+h*U,z+h*U,.036f,8);
        b.Beam("Rib",a+h*.52f*U,z+h*.52f*U,.03f);
    }
    static void Seat(Batch b,V p,V x,V z,string color,bool coarse){
        V P(float w,float y,float d)=>p+x*w+U*y+z*d;
        if(coarse){
            b.Quad(color,P(-.222f,.44f,-.19f),P(-.222f,.44f,.18f),P(.222f,.44f,.18f),P(.222f,.44f,-.19f));
            b.Quad(color,P(-.222f,.43f,.165f),P(-.202f,.862f,.255f),P(.202f,.862f,.255f),P(.222f,.43f,.165f));
            b.Quad("Ink",P(.222f,.43f,.17f),P(.202f,.862f,.26f),P(-.202f,.862f,.26f),P(-.222f,.43f,.17f));
            return;
        }
        // Rolled front edge, dished pan, lumbar curve and tapered, radiused crown.
        Vector3[] profile={new(.205f,.385f,-.207f),new(.229f,.44f,-.218f),new(.231f,.455f,-.17f),
          new(.228f,.417f,.092f),new(.221f,.482f,.151f),new(.223f,.772f,.213f),
          new(.206f,.856f,.232f),new(.178f,.882f,.231f),new(.178f,.88f,.266f),
          new(.214f,.83f,.276f),new(.232f,.408f,.207f),new(.216f,.369f,.12f)};
        V Point(int i,int side){V v=profile[i];return P(v.x*side,v.y+(side==0&&i>=2&&i<=4?-.019f:0),v.z+(side==0&&i>=4&&i<=9?.035f:0));}
        for(int i=0;i<profile.Length;i++){
            int j=(i+1)%profile.Length;
            for(int s=-1;s<=0;s++)b.Quad(color,Point(i,s),Point(j,s),Point(j,s+1),Point(i,s+1));
        }
        foreach(int s in new[]{-1,1}){
            void Patch(int a,int c,int d,int e){if(s<0)b.Quad(color,Point(a,s),Point(e,s),Point(d,s),Point(c,s));else b.Quad(color,Point(a,s),Point(c,s),Point(d,s),Point(e,s));}
            Patch(0,1,2,11);Patch(11,2,3,10);Patch(10,3,4,5);Patch(10,5,6,9);Patch(9,6,7,8);
        }
        b.Solid("Smoke",P(0,.193f,.074f),x*.088f,U*.38f,z*.105f);
        b.Quad("Graphite",P(-.094f,.009f,-.035f),P(-.094f,.009f,.20f),P(.094f,.009f,.20f),P(.094f,.009f,-.035f));
        b.Quad("Rib",P(-.039f,.807f,.23f),P(-.039f,.838f,.235f),P(.039f,.838f,.235f),P(.039f,.807f,.23f));
    }
    static void Bowl(Transform arena) {
        var bowl=Node("02  •  Spectator bowl",arena).transform;int count=0;
        var single=Node("Folded shell");var prototype=new Batch();
        Seat(prototype,V.zero,X,Z,"Royal",false);prototype.Bake("Seating","Moulded seat",single.transform);Module(single);
        for(int k=0;k<12;k++){
            float a=k*PI/12,l=a-PI/24,r=a+PI/24;
            var stand=Node("Grandstand "+(k+1).ToString("00"));
            var deck=new Batch();var near=new Batch();var far=new Batch();
            bool tunnel=k%3==0;
            V At(float d,float h,float t)=>V.Lerp(Corner(l,d,h),Corner(r,d,h),t);
            for(int j=0;j<Rows;j++){
                float run=Run(j),y=Rise(j),step=j==0?y:y-Rise(j-1),back=run+Pitch;
                V left=At(run,y,0),right=At(run,y,1),outerL=At(back,y,0),outerR=At(back,y,1);
                bool opening=tunnel && (j<8 || (j>=Split && j<Split+7));
                float gap=opening?1.43f:0;
                void Slab(float from,float to) {
                    var p=V.Lerp(left,right,from);var q=V.Lerp(left,right,to);
                    V po=V.Lerp(outerL,outerR,from),qo=V.Lerp(outerL,outerR,to);
                    deck.Quad("Concrete",p,po,qo,q);
                    if(j!=Split-1) {
                        V a=V.Lerp(p,po,.37f),b=V.Lerp(q,qo,.37f);
                        deck.Quad("Underseat",a+U*.003f,po+U*.003f,qo+U*.003f,b+U*.003f);
                    }
                    deck.Quad(j==0?"Ash":"Concrete",p-step*U,p,q,q-step*U);
                    if(j==0){
                        var dir=V.Cross((q-p).normalized,U);
                        deck.Beam("Rib",p-dir*.026f,q-dir*.026f,.107f);
                        deck.Beam("Ink",p-U*1.34f-dir*.028f,q-U*1.34f-dir*.028f,.15f,.27f);
                        deck.Beam("Ice",p-U*.19f-dir*.023f,q-U*.19f-dir*.023f,.028f);
                    }
                }
                if(opening){
                    float f=gap/V.Distance(left,right);
                    Slab(0,.5f-f);Slab(.5f+f,1);
                    float baseY=j<Split?0:Rise(Split-1);
                    for(int side=-1;side<=1;side+=2) {
                        float t=.5f+side*f;
                        V edge=V.Lerp(left,right,t),end=V.Lerp(outerL,outerR,t);
                        V sideAxis=(right-left).normalized;
                        // Retaining cheeks close the gap above the portal lintel.
                        if(y>baseY+2.5f) {
                            float high=y-baseY-2.5f;
                            deck.Solid("Ash",(edge+end)*.5f-U*high*.5f,sideAxis*.108f,U*high,end-edge);
                            deck.Beam("Silver",edge+U*.04f,end+U*.04f,.075f);
                        }
                    }
                    if(j==7||j==Split+6) {
                        V center=(outerL+outerR)*.5f;
                        float height=y-baseY-2.42f;
                        deck.Solid("Ash",center-U*height*.5f,(right-left).normalized*3.16f,U*height,Ray(a)*.27f);
                        Rail(deck,center-(right-left).normalized*1.44f,center+(right-left).normalized*1.44f,2,.82f);
                    }
                }else Slab(0,1);
                V x=(right-left).normalized,z=V.Cross(x,U);
                V mid=At(run+.415f,y,.5f);
                float width=V.Distance(left,right);
                int seats=FloorToInt((width-1.14f)/.505f);
                bool club=(k==6 && j==Split);
                if(!club && j!=Split-1){
                    for(int i=0;i<seats;i++){
                        float off=(i-(seats-1)*.5f)*.505f;
                        if(opening&&Abs(off)<gap+.22f)continue;
                        V p=mid+x*off;
                        string color=(j%11==3||j%11==4)?"Cobalt":(j+k)%7==0?"Marine":((i*11+j*7+k)%19==0?"Sky":"Royal");
                        Seat(near,p,x,z,color,false);Seat(far,p,x,z,color,true);count+=2;
                    }
                }
                if(j==Split){
                    // Split the upper concourse riser into a short stair at each aisle.
                    for(int h=0;h<7;h++){
                        float rise=step*(h+1)/8;
                        var tread=left-Ray(l)*(7-h)*.29f-U*(step-rise*.5f);
                        deck.Solid("Concrete",tread,Tangent(l)*1.09f,U*rise,Ray(l)*.30f);
                        deck.Solid("Pearl",tread+U*(rise*.5f-.02f)-Ray(l)*.154f,Tangent(l)*.90f,U*.022f,Ray(l)*.015f);
                    }
                }
                if(j!=0 && j!=Split){
                    V center=left+.20f*Ray(l)-U*step*.25f;
                    deck.Solid("Concrete",center,Tangent(l)*1.12f,U*(step*.5f+.005f),Ray(l)*.4f);
                    deck.Solid("Pearl",center-Ray(l)*.194f+U*(step*.25f-.026f),Tangent(l)*.84f,U*.019f,Ray(l)*.019f);
                    if(j%4!=0 && j<Rows-1 && j!=Split-1){
                        V b=left+.21f*Ray(l),e=b+Pitch*Ray(l)+U*(Rise(j+1)-y);
                        deck.Beam("Silver",b,b+U*.89f,.045f);deck.Beam("Silver",b+U*.89f,e+U*.89f,.05f);
                        if(j%4==3||j==Split-2||j==Rows-2)deck.Beam("Silver",e,e+U*.89f,.045f);
                    }
                }
                if(j==0||j==Split){
                    if(j==Split){
                        float wy=Rise(Split-1);
                        deck.Quad("Ash",At(run-2.5f,wy,0),At(run,wy,0),At(run,wy,1),At(run-2.5f,wy,1));
                        V start=At(run-3.21f,wy+.34f,0),end=At(run-3.21f,wy+.34f,1);
                        V along=(end-start).normalized;
                        start+=along*.56f;end-=along*.56f;
                        V c=(start+end)*.5f;
                        deck.Solid("Smoke",c+U*.248f,end-start,U*1.16f,z*.17f);
                        deck.Display("Ribbon"+(k%4),c+U*.31f-z*.104f,(end-start)*.993f,U*.878f);
                        deck.Beam("Silver",start+U*.87f,end+U*.87f,.065f);
                    }
                    if(tunnel){
                        V basePt=At(run,y-step,.5f);float ht=2.51f;
                        for(int s=-1;s<=1;s+=2){
                            V side=basePt+x*s*1.44f;
                            deck.Solid("Ash",side+z*3.26f+U*ht*.5f,x*.15f,U*ht,z*6.54f);
                            deck.Beam("Silver",side,side+U*ht,.098f);
                            deck.Beam("Ice",side-z*.07f,side-z*.07f+U*ht,.032f);
                            Rail(deck,side+U*ht,side+U*ht+z*4.8f,4,.78f);
                        }
                        deck.Solid("Concrete",basePt+U*ht+z*3.21f,x*3.09f,U*.2f,z*6.5f);
                        deck.Solid("Black",basePt+U*1.78f+z*5.48f,x*2.86f,U*3.6f,z*.08f);
                        deck.Solid("Ash",basePt-U*.05f+z*2.8f,x*2.9f,U*.10f,z*5.7f);
                        deck.Display("Gate"+(k/3+(j==0?0:4)),basePt+U*(ht-.11f)-z*.065f,x*1.75f,U*.425f);
                    }
                    for(int s=-1;s<=1;s+=2){
                        V c=(left+right)*.5f;
                        float half=width*.5f-.61f;
                        if(half>gap+.08f)Rail(deck,c+x*s*gap,c+x*s*half,Max(1,CeilToInt((half-gap)/1.5f)),.85f);
                    }
                }
                if(j==Rows-1){
                    Rail(deck,outerL,outerR,9);
                    deck.Quad("Ash",outerL,Corner(l,back,y)+Ray(l)*(51.55f-outerL.magnitude*.95f),Corner(r,back,y)+Ray(r)*(51.55f-outerR.magnitude*.95f),outerR);
                }
            }
            string id=(k+1).ToString("00");
            deck.Bake("Architecture","Rake "+id,stand.transform,false);
            var fine=near.Bake("Seating","Seats "+id,stand.transform,false);
            var coarse=far.Bake("Seating","Distance "+id,stand.transform,false);
            var lod=Node("Seat detail",stand.transform).AddComponent<LODGroup>();
            fine.transform.SetParent(lod.transform);coarse.transform.SetParent(lod.transform);
            lod.SetLODs(new[]{new LOD(.94f,new[]{fine}),new LOD(.001f,new[]{coarse})});
            lod.RecalculateBounds();
            var module=Module(stand);
            foreach(int angle in new[]{0,180})Place(Link(module,bowl),V.zero,angle);
        }
        Debug.Log("ARENA standard seats "+count);
    }
}
}
