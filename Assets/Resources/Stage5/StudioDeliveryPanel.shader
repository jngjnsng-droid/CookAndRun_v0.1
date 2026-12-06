Shader "CookAndRun/Stage5 Delivery Panel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _AlphaThreshold ("Low alpha fringe cutoff", Range(0,1)) = .18
        _PanelDesaturation ("Panel desaturation", Range(0,1)) = 0
        _WhiteText ("White button lettering", Range(0,1)) = 0
        _WhiteTextRect ("Lettering bounds", Vector) = (0,0,0,0)
        _WhiteKeyRect ("Number bounds", Vector) = (0,0,0,0)
        _WhiteTextRect1 ("Highlighted lettering bounds", Vector) = (0,0,0,0)
        _WhiteKeyRect1 ("Highlighted number bounds", Vector) = (0,0,0,0)
        _WhiteTextRect2 ("Pressed lettering bounds", Vector) = (0,0,0,0)
        _WhiteKeyRect2 ("Pressed number bounds", Vector) = (0,0,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;};
            sampler2D _MainTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;float _AlphaThreshold,_PanelDesaturation;
            float _WhiteText;float4 _WhiteTextRect,_WhiteKeyRect;
            float4 _WhiteTextRect1,_WhiteKeyRect1,_WhiteTextRect2,_WhiteKeyRect2;
            v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target{
                fixed4 c=(tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;clip(c.a-_AlphaThreshold);
                fixed luminance=dot(c.rgb,fixed3(.299,.587,.114));
                c.rgb=lerp(fixed3(.75,.40,.10),fixed3(.014,.009,.011),smoothstep(.10,.90,luminance));
                float letters=max(UnityGet2DClipping(i.uv,_WhiteTextRect),max(UnityGet2DClipping(i.uv,_WhiteTextRect1),UnityGet2DClipping(i.uv,_WhiteTextRect2)));
                float number=max(UnityGet2DClipping(i.uv,_WhiteKeyRect),max(UnityGet2DClipping(i.uv,_WhiteKeyRect1),UnityGet2DClipping(i.uv,_WhiteKeyRect2)));
                c.rgb=lerp(c.rgb,fixed3(1,1,1),_WhiteText*max(letters,number)*(1-smoothstep(.20,.40,luminance)));
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
