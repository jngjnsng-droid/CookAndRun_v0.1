Shader "Hidden/CookAndRun/PauseGaussianBlur"
{
    Properties { _MainTex("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Direction;
            fixed4 frag(v2f_img input) : SV_Target
            {
                // 인접 화소를 선형 보간하는 정규화 가우시안. 성긴 샘플로 인한 잔상을 방지한다.
                float2 stepUV = _Direction.xy * _MainTex_TexelSize.xy;
                fixed4 color = tex2D(_MainTex, input.uv) * 0.2270270270;
                color += (tex2D(_MainTex, input.uv + stepUV * 1.3846153846) + tex2D(_MainTex, input.uv - stepUV * 1.3846153846)) * 0.3162162162;
                color += (tex2D(_MainTex, input.uv + stepUV * 3.2307692308) + tex2D(_MainTex, input.uv - stepUV * 3.2307692308)) * 0.0702702703;
                return color;
            }
            ENDCG
        }
    }
}
