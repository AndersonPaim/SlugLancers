// Custom Inputs are X = Pan Offset, Y = unused, Z = Gravity
//
// Required Particle System vertex streams, in this order:
// Position, Normal, Color, UV, StableRandom.x, AgePercent, Custom1.xyz

Shader "Particles/Blood Effect URP"
{
    Properties
    {
        [Header(Color Controls)]
        [HDR] _BaseColor ("Base Color Mult", Color) = (1,1,1,1)
        _LightStr ("Lighting Strength", Float) = 0.85
        _AlphaMin ("Alpha Clip Min", Range(-0.01, 1.01)) = 0.1
        _AlphaSoft ("Alpha Clip Softness", Range(0,1)) = 0.022
        _EdgeDarken ("Edge Darkening", Float) = 1.0
        _ProcMask ("Procedural Mask Strength", Float) = 1.0

        [Header(Mask Controls)]
        _MainTex ("Mask Texture", 2D) = "white" {}
        _MaskStr ("Mask Strength", Float) = 0.7
        _Columns ("Flipbook Columns", Float) = 1
        _Rows ("Flipbook Rows", Float) = 1
        _ChannelMask ("Channel Mask", Vector) = (1,0,0,0)
        [Toggle] _FlipU ("Flip U Randomly", Float) = 0
        [Toggle] _FlipV ("Flip V Randomly", Float) = 0

        [Header(Noise Controls)]
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _NoiseAlphaStr ("Noise Strength", Float) = 0.8
        _ChannelMask2 ("Channel Mask", Vector) = (1,0,0,0)
        _Randomize ("Randomize Noise", Float) = 1.0

        [Header(Vertex Physics)]
        _FallOffset ("Gravity Offset", Range(-1,0)) = -1.0
        _FallRandomness ("Gravity Randomness", Float) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        LOD 100

        Pass
        {
            Name "Unlit2D"
            Tags { "LightMode" = "Universal2D" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);       SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);      SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _ChannelMask, _ChannelMask2;
                float4 _MainTex_ST, _NoiseTex_ST;
                float _LightStr, _AlphaMin, _AlphaSoft, _EdgeDarken, _ProcMask;
                float _MaskStr, _Columns, _Rows, _FlipU, _FlipV;
                float _NoiseAlphaStr, _Randomize;
                float _FallOffset, _FallRandomness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float4 texcoord0  : TEXCOORD0; // Z is Random, W is Lifetime
                float3 texcoord1  : TEXCOORD1; // Pan Offset, unused, Gravity
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float4 uv         : TEXCOORD0;
                float3 customData : TEXCOORD1; // X pan offset, Z stable random
                float3 vertLight  : TEXCOORD2;
                float3 normalWS   : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float t = v.texcoord0.w;
                float fall = t * t + (_FallOffset + (v.texcoord0.z - 0.5) * _FallRandomness) * t;
                fall *= v.texcoord1.z;

                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                // Screen-space gravity, same direction on every graphics API
                o.positionCS.y -= fall * _ProjectionParams.x;

                float2 uvFlip = round(frac(float2(v.texcoord0.z * 13, v.texcoord0.z * 8))) * 2 - 1;
                uvFlip = lerp(float2(1, 1), uvFlip, float2(_FlipU, _FlipV));

                o.uv.xy = TRANSFORM_TEX(v.texcoord0.xy * uvFlip, _MainTex);
                o.uv.zw = o.uv.xy * float2(_Columns, _Rows) + v.texcoord0.z * float2(3, 8) * _Randomize;

                o.color = v.color;
                o.color.a *= o.color.a;
                o.color.a += _AlphaMin;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.customData = float3(v.texcoord1.xy, v.texcoord0.z);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);

                // Ambient / probe lighting only, as in the original
                float3 shade = SampleSH(o.normalWS);
                shade = max(shade, (unity_AmbientSky.rgb + unity_AmbientGround.rgb + unity_AmbientEquator.rgb) * 0.15);
                o.vertLight = lerp(float3(1, 1, 1), shade, _LightStr);

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Mask
                float4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy * _MainTex_ST.xy);
                mask = saturate(lerp(1, mask, _MaskStr));

                // Edge mask so nothing spills off the quad
                float2 tempUV = frac(i.uv.xy * float2(_Columns, _Rows)) - 0.5;
                tempUV *= tempUV * 4;
                float edgeMask = saturate(tempUV.x + tempUV.y);
                edgeMask = lerp(1.0, 1 - edgeMask * edgeMask, _ProcMask);
                mask *= edgeMask;

                float4 col = max(0.001, i.color);
                col.a = saturate(dot(mask, _ChannelMask));

                // Noise
                float2 noiseUV = i.uv.zw * _NoiseTex_ST.xy + _NoiseTex_ST.zw * i.customData.x;
                float noise = dot(SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV), _ChannelMask2);
                noise = saturate(lerp(1, noise, _NoiseAlphaStr));

                // Alpha clip
                col.a *= noise;
                float preClipAlpha = col.a;
                float clippedAlpha = saturate((preClipAlpha * i.color.a - _AlphaMin) / max(_AlphaSoft, 0.0001));
                col.a = clippedAlpha;

                // Find edge
                float edge = 1 - saturate(preClipAlpha * clippedAlpha);
                edge = 1 - edge * edge;

                // Edge darken and edge alpha
                edge = saturate(lerp(0.71, edge * edge, _EdgeDarken));
                col.a *= saturate(lerp(1.25, _BaseColor.a, edge));

                col.rgb *= lerp(min(col.rgb * col.rgb * col.rgb * 0.3, 1.0), 0.71, edge);
                col.rgb *= max(0, i.vertLight * _BaseColor.rgb);

                col.rgb = MixFog(col.rgb, i.fogFactor);


                return col;
            }
            ENDHLSL
        }
    }

}