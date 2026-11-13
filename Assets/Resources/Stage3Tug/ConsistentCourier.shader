Shader "CookAndRun/ConsistentCourier" {
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Frame("Source rectangle",Vector)=(0,0,256,256)
  _Metrics("Neck X/Y, sole Y, head top Y",Vector)=(125,151,248,30)
  _Facing("Facing direction",Float)=1
  [HideInInspector] _RendererColor("Renderer Color",Color)=(1,1,1,1)
  [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnitySprites.cginc"
   float4 _Frame,_Metrics,_MainTex_TexelSize;
   float _Facing;
   v2f vert(appdata_t v) {
    float2 p=float2(v.texcoord.x*_MainTex_TexelSize.z-_Frame.x,_Frame.w-(v.texcoord.y*_MainTex_TexelSize.w-_Frame.y));
    // Each anatomical region scales uniformly: original head137px, neck-to-sole108px.
    // Only the transparent collar seam blends over4 source pixels; arms/legs retain their shape.
    float head=137/(_Metrics.y-_Metrics.w),body=108/(_Metrics.z-_Metrics.y);
    float scale=lerp(head,body,smoothstep(_Metrics.y-2,_Metrics.y+2,p.y));
    v2f result;
    float2 position=float2((p.x-_Metrics.x)*scale*_Facing,108+(_Metrics.y-p.y)*scale)/140;
    result.vertex=UnityObjectToClipPos(float4(position,v.vertex.z,1));
    result.texcoord=v.texcoord;
    result.color=v.color*_Color*_RendererColor;
    return result;
   }
   fixed4 frag(v2f i):SV_Target {fixed4 c=SampleSpriteTexture(i.texcoord);clip(c.a-.97);return fixed4(c.rgb,1)*i.color;}
   ENDCG
  }
 }
}
