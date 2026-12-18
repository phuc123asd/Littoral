Shader "Littoral/Sea" {
 Properties { _Deep("Deep",Color)=(0.025,0.43,0.61,1) _Shelf("Shelf",Color)=(0.15,0.83,0.79,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Input {float4 p:POSITION;};
 struct Vary {float4 p:SV_POSITION;float3 w:TEXCOORD0;};
 CBUFFER_START(UnityPerMaterial)
 half4 _Deep,_Shelf;
 CBUFFER_END
 Vary vert(Input v){Vary o;o.w=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(o.w);return o;}
 half4 frag(Vary v):SV_Target{
 float2 p=v.w.xz;
 float t=_Time.y;
 float d=max(abs(p.x)-22,abs(p.y)-23);
 float wave=sin(p.y*3+p.x*0.23+sin(p.x*.9)+t)+.6*sin(dot(p,float2(.45,6.1))-1.4*t);
 float shimmer=pow(saturate(wave*.67),9)*.25;
 float foam=smoothstep(.79,1,sin(d*2.1+sin(p.x*.64)*.6+wave*.4+t))*saturate(1-d*.21);
 half3 c=lerp(_Shelf.rgb,_Deep.rgb,saturate(.025*d+.13*wave));
 c+=shimmer+foam*.49;
 return half4(lerp(c,half3(.55,.82,.89),saturate((length(p)-58)/146)),1);
 }
 ENDHLSL
 }
 }
}
