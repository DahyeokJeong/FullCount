Shader "FullCount/Stadium Sky" {
	Properties {
		_UpperColor ("Upper Sky", Vector) = (0.659,0.737,0.761,1)
		_HorizonColor ("Horizon", Vector) = (0.792,0.824,0.788,1)
	}
	SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
 Pass {

 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 half4 _HorizonColor,_UpperColor;
 struct V { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 V vert(float3 p:POSITION){V o;o.pos=TransformObjectToHClip(p);o.dir=p;return o;}
 half4 frag(V i):SV_Target{return lerp(_HorizonColor,_UpperColor,smoothstep(0,.75,normalize(i.dir).y));}
 ENDHLSL
 }
}
}
