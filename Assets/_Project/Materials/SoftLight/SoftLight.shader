Shader "Custom/2D/Soft Light Texture"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        _BlendTex ("Soft Light Texture", 2D) = "gray" {}
        _Opacity ("Layer Opacity", Range(0,1)) = 1
        [Toggle] _StickToSprite ("Stick Texture To Sprite", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_SKINNED_VERTEX_INPUTS
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float2 blendUV    : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BlendTex);
            SAMPLER(sampler_BlendTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BlendTex_ST;
                float _Opacity, _StickToSprite;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                UNITY_SKINNED_VERTEX_COMPUTE(v);

                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                float2 coord = _StickToSprite > 0.5 ? v.uv : TransformObjectToWorld(v.positionOS).xy;
                o.blendUV = coord * _BlendTex_ST.xy + _BlendTex_ST.zw;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            // Photoshop blends in sRGB space
            float3 ToBlendSpace(float3 c)
            {
            #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToSRGB(c);
            #endif
                return saturate(c);
            }

            float3 PhotoshopSoftLight(float3 base, float3 blend)
            {
                float3 darken  = 2 * base * blend + base * base * (1 - 2 * blend);
                float3 lighten = 2 * base * (1 - blend) + sqrt(base) * (2 * blend - 1);
                return lerp(darken, lighten, step(0.5, blend));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;

                float3 base = ToBlendSpace(tex.rgb);
                float4 blendTex = SAMPLE_TEXTURE2D(_BlendTex, sampler_BlendTex, i.blendUV);
                float3 blend = ToBlendSpace(blendTex.rgb);
                float3 result = lerp(base, PhotoshopSoftLight(base, blend), _Opacity * blendTex.a);
            #ifndef UNITY_COLORSPACE_GAMMA
                result = SRGBToLinear(result);
            #endif
                return half4(result, tex.a);
            }
            ENDHLSL
        }
    }
}
