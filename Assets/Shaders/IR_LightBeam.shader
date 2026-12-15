// Fake volumetric light cone for URP: additive, soft at the silhouette edges,
// fading out with distance from the object's origin (the narrow top of the cone).
Shader "Noir/LightBeam"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.8, 0.55, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0.35
        _EdgePower ("Edge Softness", Range(0.5, 8)) = 2.5
        _Length ("Beam Length", Float) = 1.05
        _FadePower ("Length Fade", Range(0.2, 4)) = 1.2
        _DepthFade ("Soft Intersection", Range(0.01, 2)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Beam"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgePower;
                float _Length;
                half _FadePower;
                half _DepthFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.screenPos = ComputeScreenPos(p.positionCS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float facing = abs(dot(normalize(i.normalWS), V));
                float edge = pow(saturate(facing), _EdgePower);

                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                float along = saturate(distance(i.positionWS, originWS) / max(_Length, 0.001));
                float lengthFade = pow(1.0 - along, _FadePower);

                float2 uv = i.screenPos.xy / i.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float fragDepth = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float soft = saturate((sceneDepth - fragDepth) / _DepthFade);

                float a = edge * lengthFade * soft * _Intensity;
                return half4(_Color.rgb * a, 1);
            }
            ENDHLSL
        }
    }
}
