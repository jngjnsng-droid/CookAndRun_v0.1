Shader "Hidden/CookAndRun/RequestGaussianBlur"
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
                float2 stepUV = _Direction.xy * _MainTex_TexelSize.xy * 5;
                fixed4 color = tex2D(_MainTex, input.uv) * .18;
                color += (tex2D(_MainTex, input.uv + stepUV) + tex2D(_MainTex, input.uv - stepUV)) * .16;
                color += (tex2D(_MainTex, input.uv + stepUV * 2) + tex2D(_MainTex, input.uv - stepUV * 2)) * .12;
                color += (tex2D(_MainTex, input.uv + stepUV * 3) + tex2D(_MainTex, input.uv - stepUV * 3)) * .09;
                color += (tex2D(_MainTex, input.uv + stepUV * 4) + tex2D(_MainTex, input.uv - stepUV * 4)) * .04;
                return color;
            }
            ENDCG
        }
    }
}
