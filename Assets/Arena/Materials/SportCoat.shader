Shader "Championship/Court clearcoat" {
Properties { _BumpMap("Emboss", 2D)="bump"{} }
SubShader {
Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
Pass {
    ZWrite Off Blend One OneMinusSrcAlpha
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
    float4 _ArenaBody[5];
    struct Interp { float4 position:SV_POSITION; float3 world:TEXCOORD0; };
    Interp vert(float3 position:POSITION) {
        Interp o; o.world=TransformObjectToWorld(position);
        o.position=TransformWorldToHClip(o.world);return o;
    }
    float patch(float2 q,float2 radii) { q/=radii;return exp2(-dot(q,q)); }
    half4 frag(Interp i):SV_Target {
        float2 p=i.world.xz;
        float2 grain=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,p*.36)).xy;
        float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
        float3 ref=reflect(-eye,normalize(float3(grain.x*.19,1,grain.y*.19)));
        float2 ceiling=p+ref.xz*18.99/max(.035,ref.y);
        float2 d=abs(ceiling);
        // Analytic reflection of the two suspended ranks of five-light banks.
        float2 gap=float2(d.x-10,d.y-6*clamp(round(d.y/6),0,3));
        float shine=patch(gap,float2(.74,2.7))*.13+patch(gap,float2(2.6,5.6))*.054;
        float2 rim=abs(p+ref.xz*6.6/max(.045,ref.y));
        float edge=length(rim/float2(26,31.6));
        shine+=.035*exp2(-pow(abs(edge-1)*12,2));
        float2 strike=p+ref.xz*3.8/max(.035,ref.y);
        float r=length(strike/float2(14.65,20.1));
        shine+=.068*exp2(-pow(abs(r-1)*3.7,2))*saturate(1-eye.y*1.3);
        float occlusion=.18*smoothstep(.68,1,length(p/float2(14.65,20.1)));
        [unroll] for(int j=0;j<5;j++){
            float4 o=_ArenaBody[j];
            float2 delta=p-o.xz;
            float w=j==4?.19:.45;
            occlusion+=o.w*(.36*patch(delta,w*float2(.93,1.29))+.19*patch(delta,w*float2(1.8,2.4)));
        }
        occlusion+=.39*patch(float2(abs(p.x)-5.5,p.y),float2(.31,.32));
        occlusion+=.38*patch(float2(p.x+10.43,abs(p.y)-5.32),float2(.48,2.04));
        occlusion+=.39*patch(float2(p.x+10.37,abs(p.y)-2.64),float2(.45,.45));
        float a=saturate(occlusion+.023+grain.x*.1);
        return half4(shine*float3(.82,.96,1)*(1-a),a);
    }
    ENDHLSL
}
}
}
