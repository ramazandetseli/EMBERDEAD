Shader "EMBERDEAD/VolFog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #pragma target 3.5

        float _Density, _GroundDensity, _GroundHeight, _Scatter;
        int _Steps;
        half4 _Ambient;
        float4 _VLPos[14], _VLCol[14], _VLDir[14], _VLDust[6];
        int _VLCount, _VLDustCount;
        TEXTURE2D(_FogTex);

        float Hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        float3 WorldAt(float2 uv, out float raw)
        {
            raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
        }
        ENDHLSL

        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float raw;
                float3 world = WorldAt(i.texcoord, raw);
                float3 eye = GetCameraPositionWS();
                float3 d = world - eye;
                float far = min(length(d), 85.0);
                d = normalize(d);
                float2 px = i.positionCS.xy + 5.588238 * fmod(floor(_Time.y * 60.0), 64.0);
                float jitter = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
                int n = max(_Steps, 8);
                float3 light = 0;
                float trans = 1, last = 0;
                Light sun = GetMainLight();
                float sunPhase = 0.35 + 0.9 * pow(saturate(dot(d, sun.direction)), 6);
                [loop] for (int s = 0; s < n; s++)
                {
                    float u = (s + jitter) / n;
                    float t = far * u * u;
                    float stepLen = max(t - last, 1e-3);
                    last = t;
                    float3 p = eye + d * t;
                    float wisp = Noise(p * float3(0.16, 0.3, 0.16) + float3(_Time.y * 0.16, 0, _Time.y * 0.07));
                    wisp = 0.35 + 1.3 * wisp * wisp * 2.0;
                    float base = p.z > 170 ? 5.0 * saturate((p.z - 170) / 35.0) : 0;
                    float dens = (_Density + _GroundDensity * exp(-max(0, p.y - base) / _GroundHeight)) * wisp;
                    float3 tint = 1;
                    [loop] for (int k = 0; k < _VLDustCount; k++)
                    {
                        float q = 1 - saturate(distance(p, _VLDust[k].xyz) / max(_VLDust[k].w, 0.01));
                        dens += q * 1.1;
                        tint *= lerp(1, 0.12, saturate(q * 4));
                    }
                    float ext = exp(-dens * stepLen);
                    float3 inl = _Ambient.rgb * 6.0;
                    inl += sun.color * sunPhase * MainLightRealtimeShadow(TransformWorldToShadowCoord(p)) * 0.8;
                    [loop] for (int l = 0; l < _VLCount; l++)
                    {
                        float3 to = _VLPos[l].xyz - p;
                        float dist = max(length(to), 0.25);
                        float3 dir = to / dist;
                        float fade = saturate(1 - pow(dist / _VLPos[l].w, 4));
                        float cone = _VLCol[l].w > -1.5 ? smoothstep(_VLCol[l].w, max(_VLDir[l].w, _VLCol[l].w + 0.02), dot(-dir, _VLDir[l].xyz)) : 1;
                        float phase = 0.55 + 0.9 * pow(saturate(dot(d, dir)), 4);
                        inl += _VLCol[l].rgb * (cone * fade * fade * phase / (dist * dist + 0.6)) * _Scatter;
                    }
                    light += trans * (1 - ext) * inl * tint;
                    trans *= ext;
                }
                return half4(light, trans);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float2 px = 2.0 / _ScreenParams.xy;
                float z = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                half4 sum = 0;
                float wsum = 1e-4;
                [unroll] for (int a = -1; a <= 1; a++)
                [unroll] for (int b = -1; b <= 1; b++)
                {
                    float2 q = uv + float2(a, b) * px;
                    float zz = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams);
                    float w = 1.0 / (0.02 + abs(zz - z) / max(z, 0.1));
                    sum += SAMPLE_TEXTURE2D_LOD(_FogTex, sampler_LinearClamp, q, 0) * w;
                    wsum += w;
                }
                half4 fog = sum / wsum;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                c.rgb = c.rgb * fog.a + fog.rgb;
                return c;
            }
            ENDHLSL
        }
    }
}
