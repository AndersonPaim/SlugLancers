Shader "Custom/2D/Sprite Halftone"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        _InkColor ("Ink Color", Color) = (0.08, 0.05, 0.1, 1)
        _PaperColor ("Paper Color", Color) = (0.95, 0.92, 0.85, 1)
        _ColorBlend ("Use Sprite Colors", Range(0,1)) = 1
        _InkOpacity ("Dot Opacity", Range(0,1)) = 1
        _BlackOpacity ("Black Opacity", Range(0,1)) = 1
        _BlackRange ("Black Range", Range(0.01,1)) = 0.25
        _DotSize ("Dot Cell Size (pixels)", Range(2,64)) = 8
        _Angle ("Grid Angle", Range(0,90)) = 45
        _Strength ("Effect Strength", Range(0,1)) = 1
        [Toggle] _StickToSprite ("Stick Dots To Sprite", Float) = 0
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
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float4 _InkColor, _PaperColor;
                float _ColorBlend, _InkOpacity, _BlackOpacity, _BlackRange, _DotSize, _Angle, _Strength, _StickToSprite;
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
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;

                // Grid coordinates: screen pixels, or sprite texels
                float2 coord = _StickToSprite > 0.5 ? i.uv * _MainTex_TexelSize.zw : i.positionCS.xy;

                float s, c;
                sincos(radians(_Angle), s, c);
                float2 p = float2(c * coord.x - s * coord.y, s * coord.x + c * coord.y) / _DotSize;

                // Darker pixels make bigger dots (measured in perceptual space)
                float brightness = LinearToSRGB(saturate(dot(tex.rgb, float3(0.2126, 0.7152, 0.0722)))).x;
                float radius = sqrt(saturate(1 - brightness)) * 0.7071;

                float dist = length(frac(p) - 0.5);
                float aa = max(length(fwidth(p)) * 0.7071, 0.0001);
                float ink = saturate((radius - dist) / aa + 0.5) * saturate(radius / aa);

                float3 inkColor = lerp(_InkColor.rgb, tex.rgb * 0.45, _ColorBlend);
                float3 paperColor = lerp(_PaperColor.rgb, tex.rgb, _ColorBlend);
                float3 halftone = lerp(paperColor, inkColor, ink * _InkOpacity);

                // Fade out the dark parts of the artwork
                float notBlack = smoothstep(0, _BlackRange, brightness);
                float alpha = tex.a * lerp(_BlackOpacity, 1, notBlack);

                return half4(lerp(tex.rgb, halftone, _Strength), alpha);
            }
            ENDHLSL
        }
    }
}
