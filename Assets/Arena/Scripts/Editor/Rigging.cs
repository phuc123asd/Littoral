using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace Championship.Editor {
public static partial class ArenaBuilder {
    static void Roof(Transform arena) {
        var frame=Node("03  •  Steelwork and services",arena).transform;
        var bay=Node("Dome   •   radial truss");
        var b=new Batch();
        V Top(float d)=>U*(40.48f-.00769f*d*d)+Z*d;
        V Low(float d)=>Top(d)-U*(2.52f-.024f*d);
        for(int j=0;j<16;j++){
            float d=3.5f+j*3;
            V a=Top(d),e=Top(d+3),c=Low(d),f=Low(d+3);
            b.Beam("Graphite",a,e,.33f,.37f);b.Beam("Rib",c,f,.24f,.23f);
            b.Beam("Rib",c,a,.16f);b.Beam("Rib",j%2==0?c:a,j%2==0?e:f,.139f);
            b.Box("Graphite",c,new V(.31f,.47f,.51f));
            for(int t=-1;t<=1;t+=2)b.Beam("Silver",c+Z*t*.155f-X*.18f,c+Z*t*.155f+X*.18f,.072f);
            var q=Quaternion.Euler(0,15,0);
            b.Beam(j%3==0?"Rib":"Graphite",a,q*a,.165f);
            if(j%3==0){b.Beam("Rib",c,q*c,.19f);b.Beam("Graphite",c,q*a,.127f);}
            if(j>=4 && j%2==0){b.Beam("Graphite",a,q*e,.079f);b.Beam("Graphite",e,q*a,.079f);}
        }
        for(int j=0;j<11;j++) {
            float a=(j+.5f)*15f/11f;
            for(int r=0;r<8;r++){
                var turn=Quaternion.Euler(0,a,0);
                b.Beam("Graphite",turn*Top(3.5f+r*6),turn*Top(9.5f+r*6),.074f,.10f);
            }
        }
        b.Beam("Graphite",Low(51.5f),Top(51.5f),.48f);
        b.Bake("Roof","Radial Warren frame",bay.transform,false);
        var part=Module(bay);
        for(int i=0;i<24;i++)Place(Link(part,frame),V.zero,i*15);
        var crown=new Batch();
        for(int i=0;i<24;i++){
            var a=Ray(i*PI/12);var c=Ray((i+1)*PI/12);
            foreach(float h in new[]{37.96f,40.38f})crown.Beam("Rib",a*3.5f+U*h,c*3.5f+U*h,.31f);
        }
        crown.Bake("Roof","Compression ring",frame,false);
        var bridge=Node("Warren bridge   •   six metre bay");b=new Batch();
        for(int i=-1;i<=1;i+=2){
            V side=Z*i*.56f;
            b.Beam("Rib",side-X*3,side+X*3,.2f,.22f);
            b.Beam("Graphite",side-X*3+U*2,side+X*3+U*2,.22f,.24f);
            for(int j=0;j<3;j++){
                V p=side+X*(j*2-3);
                b.Beam("Rib",p,p+U*2,.103f);
                b.Beam("Rib",p,p+U*2+X,.11f);b.Beam("Rib",p+U*2+X,p+X*2,.11f);
                b.Solid("Graphite",p,X*.32f,U*.38f,Z*.24f);
                b.Solid("Silver",p+Z*i*.13f,X*.17f,U*.18f,Z*.035f);
            }
        }
        for(int j=-3;j<3;j++)b.Beam("Graphite",Z*-.56f+X*j,Z*.56f+X*(j+1),.081f);
        b.Bake("Roof","Bridge webs",bridge.transform,false);
        var lattice=Module(bridge);
        b=new Batch();
        for(int i=-3;i<=3;i++){
            float z=i*9;
            int count=Abs(i)==3?5:6;
            for(int j=-count;j<count;j++)Place(Link(lattice,frame),new V(j*6+3,22,z));
            foreach(int sign in new[]{-1,1}){
                float end=sign*count*6;
                b.Beam("Rib",new V(end,22,z),new V(end,24,z),.25f);
                foreach(float v in new[]{12f,Abs(end)}){
                    float h=40.4f-.00769f*(v*v+z*z);
                    b.Pipe("Silver",new V(v*sign,24,z),new V(v*sign,h,z),.078f);
                    b.Box("Graphite",new V(v*sign,24,z),new V(.65f,.29f,1.47f));
                }
            }
        }
        for(int s=-1;s<=1;s+=2){
            float x=s*15;
            b.Box("Graphite",new V(x,21.86f,0),new V(1.43f,.22f,55));
            for(int j=-27;j<27;j+=3){
                V p=new V(x,22,j);
                foreach(int side in new[]{-1,1})Rail(b,p+X*.66f*side,p+X*.66f*side+Z*3,2,1.08f);
                for(int t=0;t<8;t++)b.Beam("Rib",p+X*.65f+Z*t*.375f,p-X*.65f+Z*t*.375f,.052f);
                // Sealed inspection lamps on the outboard flange. One shared services mesh.
                if(j%6==0){
                    V bracket=p+X*(s*.61f)+Z*1.5f-U*.24f;
                    b.Box("Graphite",bracket,new V(.19f,.15f,1.34f));
                    b.Box("Silver",bracket-U*.078f,new V(.21f,.045f,1.28f));
                    b.Box("Pearl",bracket-U*.119f,new V(.149f,.043f,1.18f));
                    foreach(int end in new[]{-1,1}){
                        V clamp=bracket+Z*(.61f*end);
                        b.Box("Black",clamp-U*.068f,new V(.217f,.156f,.077f));
                        b.Beam("Silver",clamp,clamp+U*.248f,.057f);
                    }
                }
                V conduit=p+X*(s*.40f)-U*.293f;
                b.Pipe("Graphite",conduit,conduit+Z*3,.039f,8);
                var from=new V(18.5f*s,21.23f,j);
                b.Pipe("Rib",from,from+Z*3,.55f,22);b.Pipe("Silver",from,from+Z*.072f,.583f,22);
                b.Beam("Graphite",from,from+U*1.02f,.106f);
                if(j%6==0)b.Box("Black",from-U*.51f+Z*.65f,new V(.74f,.18f,1));
            }
            for(int j=-3;j<=3;j++){
                var p=new V(s*10,19.67f,j*6);
                Prop("Truss",frame,p,90);
                foreach(int q in new[]{-1,1})b.Beam("Rib",p+Z*q*3,p+Z*q*3+U*2.36f,.092f);
                b.Box("Black",p-U*.12f,new V(.59f,.23f,6));
            }
        }
        b.Bake("Roof","Service decks and ventilation",frame,false);
        var lighting=Node("04  •  Match lighting",arena).transform;
        var array=Node("Floodlight   •   five cell bank");var lenses=new Batch();
        for(int i=-2;i<=2;i++){
            V c=X*i*1.11f;
            Prop("Lamp",array.transform,c-U*.31f);
            lenses.Box("Smoke",c+U*.425f,new V(.075f,.38f,.09f));
            lenses.Box("Black",c-Z*.23f,new V(.86f,.48f,.064f));
            for(int x=-3;x<=3;x++)for(int y=-1;y<=1;y++){
                var led=c+X*(x*.11f)+U*y*.125f-Z*.267f;
                lenses.Display("Pearl",led,X*.098f,U*.102f);
            }
        }
        lenses.Bake("Lighting","Optical cells",array.transform,false);var bank=Module(array);
        for(int s=-1;s<=1;s+=2)for(int j=-3;j<=3;j++){
            V p=new V(10*s,18.99f,j*6);
            var fixture=Link(bank,lighting);
            fixture.transform.localPosition=p;
            fixture.transform.localRotation=Quaternion.LookRotation((X*10*s+U*18.99f).normalized,U);
            PrefabUtility.RecordPrefabInstancePropertyModifications(fixture.transform);
            if(Abs(j)>2 || j%2!=0)continue;
            var spot=Node("Court wash "+s+"  "+j,lighting).AddComponent<Light>();
            spot.type=LightType.Spot;spot.range=39;spot.spotAngle=77;spot.innerSpotAngle=42;
            spot.transform.position=p-U*.48f;spot.transform.LookAt(new V(-s*1.5f,0,j*4.1f));
            spot.color=Hex("fffaf4");spot.intensity=225;
            if(j==0){spot.shadows=LightShadows.Soft;spot.shadowStrength=.62f;spot.shadowBias=.026f;spot.shadowNormalBias=.27f;}
        }
        for(int i=0;i<12;i++){
            V n=Ray(i*PI/6);
            var light=Node("Gallery wash "+i,lighting).AddComponent<Light>();
            light.transform.position=n*24+U*21;light.transform.LookAt(n*38+U*10);
            light.type=LightType.Spot;light.spotAngle=99;light.innerSpotAngle=47;light.range=35;
            light.color=Hex("d9eaff");light.intensity=96;
        }
        var key=Node("Diffuse roof key",lighting).AddComponent<Light>();
        key.type=LightType.Directional;key.transform.rotation=Quaternion.Euler(63,-37,0);key.intensity=.93f;
        key.shadows=LightShadows.Soft;key.shadowStrength=.79f;key.shadowBias=.055f;
        RenderSettings.sun=key;RenderSettings.fog=false;RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Hex("95afcc");
        RenderSettings.ambientEquatorColor=Hex("788fae");RenderSettings.ambientGroundColor=Hex("526380");
    }
}
}
