// Renk, parlaklık, metal ve ışıma köşe verisinden gelir; böylece binlerce küçük parça tek materyalle çizilir.
Shader "RigRepair/Lit"
{
    Properties
    {
        [MainColor] _BaseColor("Renk çarpanı", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Doku", 2D) = "white" {}
        _EmissionBoost("Işıma çarpanı", Float) = 1
        _Smoothness("Ek parlaklık", Range(-1,1)) = 0
        _WorldUV("Dünya koordinatlı doku (1/metre)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _EmissionBoost;
            float _Smoothness;
            float _WorldUV;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 mat : TEXCOORD1; float4 col : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 mat : TEXCOORD3; half4 col : COLOR; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = _WorldUV > 0 ? o.ws.xz * _WorldUV : TRANSFORM_TEX(v.uv, _BaseMap);
                o.mat = v.mat; o.col = v.col;
                return o;
            }

            half3 Shade(Light l, half3 n, half3 v, half3 albedo, half3 spec, half smooth, half ao)
            {
                half nl = dot(n, l.direction);
                half wrap = saturate((nl + 0.25) / 1.25);
                half atten = l.shadowAttenuation * l.distanceAttenuation;
                half3 h = normalize(l.direction + v);
                half p = exp2(smooth * 9.0 + 1.5);
                half s = pow(saturate(dot(n, h)), p) * (p + 8) * 0.04 * saturate(nl * 4);
                return l.color * (albedo * wrap * wrap + spec * s) * atten * lerp(1, ao, 0.4);
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n) * (front ? 1 : -1);
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 base = i.col.rgb * tex.rgb * _BaseColor.rgb;
                half smooth = saturate(i.mat.x + _Smoothness), metal = i.mat.y;
                half3 albedo = base * (1 - metal * 0.75);
                half3 spec = lerp(half3(0.04, 0.04, 0.04), base, metal) * (0.35 + smooth);

                half ao = 1;
                float2 suv = GetNormalizedScreenSpaceUV(i.pos);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = SampleAmbientOcclusion(suv);
                #endif

                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws; inputData.normalWS = n; inputData.viewDirectionWS = v; inputData.normalizedScreenSpaceUV = suv;

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 sc = float4(suv, 0, 1);
                #else
                float4 sc = TransformWorldToShadowCoord(i.ws);
                #endif
                half3 c = Shade(GetMainLight(sc, i.ws, half4(1,1,1,1)), n, v, albedo, spec, smooth, ao);

                // Yarım küre ortam ışığı + sahte ufuk yansıması
                half3 amb = SampleSH(n);
                half3 r = reflect(-v, n);
                half fres = pow(1 - saturate(dot(n, v)), 4);
                half3 sky = lerp(half3(0.30, 0.27, 0.26), half3(0.95, 0.97, 1.0), smoothstep(-0.15, 0.75, r.y)) * dot(amb, half3(0.33, 0.33, 0.33));
                c += albedo * amb * ao;
                c += sky * lerp(spec, half3(1,1,1), fres * smooth * 0.6) * (smooth * smooth + metal * 0.6) * 1.6 * ao;
                c += fres * amb * 0.12;

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint di = 0; di < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); di++)
                    c += Shade(GetAdditionalLight(di, i.ws, half4(1,1,1,1)), n, v, albedo, spec, smooth, ao);
                #endif
                LIGHT_LOOP_BEGIN(count)
                    c += Shade(GetAdditionalLight(lightIndex, i.ws, half4(1,1,1,1)), n, v, albedo, spec, smooth, ao);
                LIGHT_LOOP_END
                #endif

                c += base * i.mat.z * _EmissionBoost;
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            float4 Vert(A v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.pos.xyz), n = TransformObjectToWorldNormal(v.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 d = normalize(_LightPosition - ws);
                #else
                float3 d = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, d));
                return ApplyShadowClamping(cs);
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos.xyz); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 Frag(V i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
