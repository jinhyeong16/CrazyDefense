// 스프라이트에 _Flash 만큼 흰색을 섞는다. 피격 번쩍임용
Shader "Game/SpriteFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _Flash ("Flash", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
        float4 _Color; float _Flash;
        CBUFFER_END
        struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
        struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
        V vert(A a) { V v; v.p = TransformObjectToHClip(a.p.xyz); v.c = a.c * _Color; v.uv = a.uv; return v; }
        float4 frag(V v) : SV_Target
        {
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.uv) * v.c;
            t.rgb = lerp(t.rgb, float3(1, 1, 1), _Flash);
            return t;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}
