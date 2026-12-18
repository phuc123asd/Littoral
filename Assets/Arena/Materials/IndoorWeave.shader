Shader "Championship/Weave" {
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 Vary vert(float4 p:POSITION,float2 uv:TEXCOORD0){Vary o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv*float2(95,10);return o;}
 half4 frag(Vary i):SV_Target{
    float2 slope=max(fwidth(i.uv),.0001);
    float2 x=abs(frac(i.uv+.5)-.5);
    float2 coverage=saturate((.036-x)/slope+.5)*saturate(.075/slope+.38);
    coverage=lerp(coverage,.067,smoothstep(.32,.74,slope));
    return half4(.013,.028,.04,max(coverage.x,coverage.y)*.88);
 }
 ENDHLSL
 }
 }
}
