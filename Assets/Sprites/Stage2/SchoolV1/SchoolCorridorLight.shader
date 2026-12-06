Shader "CookAndRun/School Corridor Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Corridor", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment CorridorFragment
            #include "UnitySprites.cginc"

            float4 _MainTex_TexelSize;

            // UV 기준으로 다섯 문과 네 게시판을 보호한다. 픽셀 좌표는 복도 원화 2172×724 기준이다.
            float UncoveredWall(float2 uv)
            {
                float2 pixel = float2(uv.x, 1 - uv.y) * float2(2172, 724);
                float doorDistance = abs(frac((pixel.x - 171) / 458 + .5) - .5) * 458;
                float boardDistance = abs(frac((pixel.x - 401) / 458 + .5) - .5) * 458;
                float door = (1 - smoothstep(80, 94, doorDistance)) *
                    smoothstep(108, 119, pixel.y) * (1 - smoothstep(575, 595, pixel.y));
                float board = (1 - smoothstep(66, 78, boardDistance)) *
                    smoothstep(227, 239, pixel.y) * (1 - smoothstep(366, 382, pixel.y));
                return 1 - max(door, board);
            }

            fixed4 CorridorFragment(v2f input) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(input.texcoord);
                float y = (1 - input.texcoord.y) * 724;
                float wall = (1 - smoothstep(342, 388, y)) * UncoveredWall(input.texcoord);
                float floorReflection = smoothstep(572, 598, y) * (1 - smoothstep(683, 720, y));
                float amount = max(wall, floorReflection * .5);
                if (amount > 0)
                {
                    // 조명 경계만 주변 색과 섞고 강한 햇빛의 명암을 눌러, 스크롤 중 반짝임을 줄인다.
                    float2 dx = float2(_MainTex_TexelSize.x * 2.5, 0);
                    float2 dy = float2(0, _MainTex_TexelSize.y * 2.5);
                    float3 diffuse = (SampleSpriteTexture(input.texcoord - dx).rgb +
                        SampleSpriteTexture(input.texcoord + dx).rgb +
                        SampleSpriteTexture(input.texcoord - dy).rgb +
                        SampleSpriteTexture(input.texcoord + dy).rgb) * .25;
                    float3 lit = lerp(source.rgb, diffuse, amount * .65);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    lit = LinearToGammaSpace(lit);
                    #endif
                    float glare = saturate((lit.g - .67) / .30);
                    lit -= .11 * amount * glare;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    lit = GammaToLinearSpace(lit);
                    #endif
                    source.rgb = lit;
                }
                source *= input.color;
                source.rgb *= source.a;
                return source;
            }
            ENDCG
        }
    }
}
