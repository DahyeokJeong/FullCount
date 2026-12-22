Shader "FullCount/Matte Toon" {
	Properties {
		_BaseMap ("Base Map", 2D) = "white" {}
		_BaseColor ("Base Color", Vector) = (1,1,1,1)
		_ToonShadow ("Shadow Tone", Range(0, 1)) = 0.72
		_ToonThreshold ("Light Threshold", Range(-1, 1)) = 0.26
		_ToonRim ("Silhouette Width", Range(0, 0.5)) = 0
		_InkWidth ("Black Outline Width", Range(0, 0.2)) = 0
		_InkMinPixels ("Minimum Outline Pixels", Range(0, 3)) = 0
		[Toggle(_CHARACTER_INK)] _CharacterInk ("Character Detail Ink", Float) = 0
		[HideInInspector] _TeamTint ("Team tint", Color) = (0,0,0,0)
        [HideInInspector] _WhiteShirt ("White shirt", Float) = 0
        [Enum(Original,0,Navy To Red,1,Red To Navy,2)] _UniformPalette ("Uniform Palette", Float) = 0
		[Normal] _BumpMap ("Character Detail Normals", 2D) = "bump" {}
		_PocketEdge ("Pocket Lip Depth", Range(0, 0.2)) = 0
		[Toggle] _FieldPrint ("Infield Print", Float) = 0
		[NoScaleOffset] _PocketRimMap ("Pocket Rim Mask", 2D) = "black" {}
		_TrackClay ("Track Clay", Vector) = (0.728,0.56,0.416,1)
		[HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
		[HideInInspector] _Cull ("Cull", Float) = 2
	}
	SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
 Pass {

 Cull [_Cull]
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST, _BaseColor, _TeamTint;
 float _ToonShadow,_ToonThreshold,_ToonRim,_UniformPalette,_WhiteShirt;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1;float3 view:TEXCOORD2;float z:TEXCOORD3;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
 V o;o.z=p.z;o.pos=TransformObjectToHClip(p);o.uv=TRANSFORM_TEX(uv,_BaseMap);
 o.normal=TransformObjectToWorldNormal(n);o.view=GetWorldSpaceViewDir(TransformObjectToWorld(p));return o;}
 half4 frag(V i):SV_Target{
 half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;
 bool navy=c.b>c.r*1.24 && c.b>c.g*1.1;
 bool red=c.r>c.g*1.85 && c.r>c.b*1.7 && c.g<.41;
 if(_WhiteShirt>.5 && i.z>.25 && i.z<.55 && (navy || red))
    c.rgb=half3(.87,.90,.94)*(.85+.24*max(c.b,c.r));
 else if(_TeamTint.a>.5 && (navy || red))
    c.rgb=_TeamTint.rgb * min(1.12, .48 + (navy ? c.b*1.75 : c.r*.68));
 else if(_UniformPalette>.5 && _UniformPalette<1.5 && navy)
    c.rgb=half3(1,.19,.22)*min(.9,.33+c.b*1.6);
 else if(_UniformPalette>1.5 && red)
    c.rgb=half3(.047,.071,.149)+half3(.10,.14,.32)*c.r;
 half3 n=normalize(i.normal); Light sun=GetMainLight();
 half d=dot(n,sun.direction);
 c.rgb*=lerp(_ToonShadow,1,smoothstep(_ToonThreshold-.025,_ToonThreshold+.025,d));
 c.rgb+=_ToonRim*pow(1-saturate(dot(n,normalize(i.view))),4);return c;}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
}
}

