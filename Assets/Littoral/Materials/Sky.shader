Shader "Littoral/Sky" {
 SubShader { Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Vary {float4 pos:SV_POSITION;float3 d:TEXCOORD0;};
 Vary vert(float4 p:POSITION){Vary o;o.pos=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.54);}
 float n(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 half4 frag(Vary v):SV_Target{
 float3 d=normalize(v.d);float h=saturate(d.y);
 half3 c=lerp(half3(.65,.855,.95),half3(.035,.31,.69),pow(h,.52));
 float2 uv=d.xz/(h+.03)*1.83+_Time.y*.003;
 float f=n(uv)*.52+n(uv*2.13)*.26+n(uv*4.33)*.15+n(uv*9.44)*.07;
 float clouds=smoothstep(.51,.74,f)*smoothstep(.01,.14,h);
 c=lerp(c,half3(1,.982,.934),clouds*.86);
 float sun=saturate(dot(d,normalize(float3(-.42,.41,.81))));
 return half4(c+half3(1,.85,.64)*(.39*pow(sun,22)+1.4*pow(sun,1400)),1);
 }
 ENDHLSL
 }
 }
}
