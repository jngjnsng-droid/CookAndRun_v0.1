Shader "CookAndRun/TugSprite" {
 Properties { [PerRendererData] _MainTex ("Sprite",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) [HideInInspector] _RendererColor("Renderer Color",Color)=(1,1,1,1) [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex SpriteVert
 #pragma fragment frag
 #include "UnitySprites.cginc"
 fixed4 frag(v2f i):SV_Target {fixed4 c=SampleSpriteTexture(i.texcoord);clip(c.a-.97);return fixed4(c.rgb,1)*i.color;}
 ENDCG
 }
 }
}
