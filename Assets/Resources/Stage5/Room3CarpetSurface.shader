Shader "CookAndRun/Stage5 Room Carpet"
{
    Properties
    {
        [PerRendererData] _MainTex ("Room", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _ClipRect;
            fixed4 _Color;
            struct Vertex { float4 position:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varying { float4 position:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.local = v.position.xy;
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }
            float3 grain(float2 uv)
            {
                float3 detail = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                float3 base = tex2Dlod(_MainTex, float4(uv, 0, 3.4)).rgb;
                return (detail - base) / max(base, .13);
            }
            fixed4 frag(Varying i):SV_Target
            {
                float4 color = tex2D(_MainTex, i.uv);
                float2 texels = i.uv * _MainTex_TexelSize.zw;
                float footprint = max(length(ddx(texels)), length(ddy(texels)));
                float blend = smoothstep(1.8, 9., rcp(max(footprint, .00001)));
                // 가까이에서만 같은 원화의 카펫 결이나 나뭇결을 겹친다. 무늬 좌표는 방에 고정한다.
                float2 patchSize = float2(160, 100);
                float2 p = (i.uv - float2(.55, .384)) * _MainTex_TexelSize.zw * 11. / patchSize;
                float2 patch = (1. - abs(frac(p*.5)*2.-1.)) * patchSize;
                float3 rug = grain((float2(650, 110) + patch) * _MainTex_TexelSize.xy);
                float3 wood = grain((float2(350, 470) + patch) * _MainTex_TexelSize.xy);
                float3 detail = lerp(rug, wood, smoothstep(.385, .394, i.uv.y));
                color.rgb *= 1. + blend * clamp(detail * float3(.42, .37, .31), -.13, .13);
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                return color * i.color;
            }
            ENDCG
        }
    }
}
