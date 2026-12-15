// 체크포인트(침대)처럼 "여기를 누르세요"를 알려야 하는 오브젝트에 쓰는 은은한 발광 외곽선.
// 방식: Inverted Hull — 메쉬를 법선 방향으로 살짝 부풀려 뒷면만 그림.
//  - 각진 모델에서 모서리가 끊기지 않도록, 같은 위치 정점들의 법선을 평균낸 "부드러운 법선"을 UV3(TEXCOORD3)에 넣어 사용
//  - 카메라와의 거리에 비례해 두께를 키워 화면에서 일정한 두께로 보이게
//  - 알파를 sin 파형으로 천천히 올렸다 내려 숨 쉬듯 빛나게 (Additive 블렌딩)
// CheckpointOutline.cs 가 Resources.Load 로 불러 씁니다.
Shader "Serenity/GlowOutline"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.8, 0.5, 0.75)
        _Width ("Width (화면 비율)", Range(0, 0.01)) = 0.0025
        _Intensity ("Intensity", Range(0, 3)) = 1.1
        _PulseSpeed ("Pulse Speed (회/초)", Range(0, 3)) = 0.6
        _PulseMin ("Pulse Min", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }

        Pass
        {
            Name "GlowOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width;
                half _Intensity;
                half _PulseSpeed;
                half _PulseMin;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float3 smoothNormal : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                // 부드러운 법선이 없으면(읽기 불가 메쉬) 원래 법선 사용
                float3 n = dot(v.smoothNormal, v.smoothNormal) > 0.0001 ? v.smoothNormal : v.normalOS;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(n));
                float dist = distance(GetCameraPositionWS(), positionWS);
                positionWS += normalWS * (_Width * dist);
                o.positionCS = TransformWorldToHClip(positionWS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half wave = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed * 6.2831853);
                half alpha = _Color.a * lerp(_PulseMin, 1.0, wave);
                return half4(_Color.rgb * _Intensity, alpha);
            }
            ENDHLSL
        }
    }
}
