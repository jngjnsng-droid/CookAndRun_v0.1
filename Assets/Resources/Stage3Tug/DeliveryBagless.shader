Shader "CookAndRun/DeliveryBagless" {
 Properties { [PerRendererData] _MainTex ("Sprite",2D)="white"{} _FrameRect("Frame UV",Vector)=(0,0,1,1) _Color("Tint",Color)=(1,1,1,1) [HideInInspector] _RendererColor("Renderer Color",Color)=(1,1,1,1) [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex SpriteVert
 #pragma fragment frag
 #include "UnitySprites.cginc"
 float4 _FrameRect;float4 _MainTex_TexelSize;
 float skin(float3 c){return c.r>.62 && c.g>.32 && c.b>.20;}
 fixed4 frag(v2f i):SV_Target {
   float2 uv=i.texcoord;
   fixed4 c=SampleSpriteTexture(uv);float2 p=(uv-_FrameRect.xy)/_FrameRect.zw;
   // 원본 동작/팔/다리 픽셀을 유지하며 등 가방의 주황/초록 면과 외곽만 가린다.
   if(p.x>.19 && p.x<.375 && p.y>.29 && p.y<.54) {
     bool orange=c.r>.27 && c.r>c.g*1.12 && c.g>c.b*1.65;
     bool green=c.g>c.r*1.04 && c.g>c.b*1.3;
     float2 t=_MainTex_TexelSize.xy*2;
     bool arm=skin(tex2D(_MainTex,uv+float2(t.x,0)).rgb)||skin(tex2D(_MainTex,uv-float2(t.x,0)).rgb)||skin(tex2D(_MainTex,uv+float2(0,t.y)).rgb)||skin(tex2D(_MainTex,uv-float2(0,t.y)).rgb);
     if(orange || green || (p.x<.30 && c.r<.18 && !arm))clip(-1);
   }
   return c*i.color;
 }
 ENDCG
 }
 }
}
