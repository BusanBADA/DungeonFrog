// 인트로 컷 1~3의 낡은 영화 효과. 세피아, 노이즈, 긁힌 자국, 깜빡임, 비네팅, 지지직거림을 그림에 입힌다.
// 값은 Assets/Materials/UI_INTRO_FILM 재질에서 바꾼다. IntroCutscene이 _FrameRect, _FilmTime, _Tear를 넣는다.
Shader "UI/IntroFilm"
{
    Properties
    {
        [PerRendererData] _MainTex ("그림", 2D) = "white" {}
        _SepiaDark ("세피아 어두운 색", Color) = (0.09, 0.045, 0.01, 1)
        _SepiaLight ("세피아 밝은 색", Color) = (1, 0.82, 0.48, 1)
        _Sepia ("세피아 세기", Range(0, 1)) = 0.92
        _Contrast ("대비", Range(0.5, 2)) = 1.15
        _Brightness ("밝기", Range(0.5, 3)) = 1.2
        _Grain ("노이즈 세기", Range(0, 1)) = 0.2
        _GrainSize ("노이즈 줄 수 (클수록 고움)", Range(100, 1080)) = 420
        _Scratch ("긁힌 자국과 먼지", Range(0, 1)) = 0.35
        _Flicker ("깜빡임", Range(0, 0.3)) = 0.06
        _Vignette ("비네팅 세기", Range(0, 1)) = 0.55
        [HideInInspector] _FrameRect ("Frame Rect", Vector) = (0, 0, 1, 1)
        [HideInInspector] _FilmTime ("Film Time", Float) = 0
        [HideInInspector] _Tear ("Tear", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _SepiaDark, _SepiaLight, _FrameRect;
            float _Sepia, _Contrast, _Brightness, _Grain, _GrainSize, _Scratch, _Flicker, _Vignette, _FilmTime, _Tear;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 필름처럼 1초에 24번만 바뀐다.
                float tick = floor(fmod(_FilmTime, 600) * 24);
                float2 frame = (i.uv - _FrameRect.xy) / _FrameRect.zw;

                // 지지직거리는 순간에는 가로줄 묶음마다 다르게 밀린다.
                float band = floor(frame.y * 26 + hash(float2(tick, 3)) * 9);
                float push = hash(float2(band, tick)) - 0.5;
                push *= step(0.55, hash(float2(band, tick + 57))) * 2;
                float2 uv = i.uv + float2(push * _Tear * _FrameRect.z, 0);

                float3 color = tex2D(_MainTex, uv).rgb;

                // 눈에 보이는 밝기로 바꿔 계산해야 어두운 곳에도 노이즈와 색이 고르게 입혀진다.
                #ifndef UNITY_COLORSPACE_GAMMA
                color = LinearToGammaSpace(color);
                #endif

                float gray = dot(color, float3(0.299, 0.587, 0.114));
                gray = saturate((gray * _Brightness - 0.5) * _Contrast + 0.5);

                float2 cell = floor(frame * float2(_GrainSize * 2.39, _GrainSize));
                gray += (hash(cell + tick * float2(17, 31)) - 0.5) * _Grain;

                // 세로로 길게 긁힌 자국 두 줄과 먼지
                float slow = floor(tick / 5);
                for (int n = 0; n < 2; n++)
                {
                    float x = hash(float2(slow, n * 7 + 1)) + (hash(float2(tick, n)) - 0.5) * 0.003;
                    float seen = step(0.45, hash(float2(slow, n * 7 + 2)));
                    float lineShape = 1 - smoothstep(0.0004, 0.0012, abs(frame.x - x));
                    gray += lineShape * seen * _Scratch * 0.6 * hash(float2(floor(frame.y * 40), slow));
                }

                float2 dustCell = floor(frame * float2(43, 18));
                float2 dustPoint = frac(frame * float2(43, 18)) - 0.5;
                float dust = step(0.997, hash(dustCell + tick * float2(5, 11)));
                float dustSize = 0.08 + 0.2 * hash(dustCell + tick);
                gray += dust * (1 - smoothstep(dustSize * 0.6, dustSize, length(dustPoint))) *
                    _Scratch * (hash(dustCell - tick) > 0.5 ? 1 : -1);

                gray *= 1 + (hash(float2(tick, 91)) - 0.5) * 2 * _Flicker;
                gray = saturate(gray);

                float3 dark = _SepiaDark.rgb;
                float3 light = _SepiaLight.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                dark = LinearToGammaSpace(dark);
                light = LinearToGammaSpace(light);
                #endif
                float3 sepia = lerp(dark, light, gray);
                color = lerp(gray.xxx, sepia, _Sepia);

                float2 away = (frame - 0.5) * float2(1.25, 1.05);
                color *= 1 - _Vignette * smoothstep(0.12, 0.62, dot(away, away) * 1.6);

                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif

                return fixed4(color, 1) * i.color;
            }
            ENDCG
        }
    }
}
