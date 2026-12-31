// Cam, hayalet önizleme ve toz katmanı.
Shader "RigRepair/Transparent"
{
    Properties
    {
        [MainColor] _BaseColor("Renk", Color) = (1,1,1,.3)
        [MainTexture] _BaseMap("Doku", 2D) = "white" {}
        _Fresnel("Kenar parlaması", Float) = 0
        _VertexTint("Köşe rengini kullan", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off Cull [_Cull] Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; float _Fresnel; float _VertexTint; float _Cull;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 col : COLOR; };
            V Vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.col = v.col; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                c.rgb *= lerp(half3(1,1,1), i.col.rgb, _VertexTint);
                half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws);
                half f = pow(1 - saturate(abs(dot(n, v))), 3) * _Fresnel;
                Light l = GetMainLight();
                half glint = pow(saturate(dot(reflect(-v, n), l.direction)), 60) * _Fresnel;
                c.rgb = c.rgb * (0.55 + 0.45 * SampleSH(n)) + f * 0.6 + glint;
                c.a = saturate(c.a + f * 0.35 + glint);
                return c;
            }
            ENDHLSL
        }
    }
}
