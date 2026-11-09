Shader "CookAndRun/TutorialKeyTint"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
 Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex;float4 _MainTex_TexelSize;fixed4 _Color;
 float4 _Key0,_Key1,_Key2,_Key3,_Key4;float4 _Pressed;float _Shift;
 v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
 float keyMask(float2 p,float4 r) {
 float2 d=abs(p-(r.xy+r.zw)*.5);float2 halfSize=(r.zw-r.xy)*.5;
 return step(d.x,halfSize.x)*step(d.y,halfSize.y)*step(d.x+d.y,halfSize.x+halfSize.y-24);
 }
 fixed4 frag(v2f i):SV_Target {
 fixed4 c=tex2D(_MainTex,i.uv);float2 p=float2(i.uv.x,1-i.uv.y)*_MainTex_TexelSize.zw;
 float mask=saturate(keyMask(p,_Key0)*_Pressed.x+keyMask(p,_Key1)*_Pressed.y+keyMask(p,_Key2)*_Pressed.z+keyMask(p,_Key3)*_Pressed.w+keyMask(p,_Key4)*_Shift);
 // 원본 UV/외곽선/글자/알파는 그대로 유지하고 밝은 키 면만 주황색으로 바꾼다.
 float face=smoothstep(.45,.75,c.r)*smoothstep(.38,.7,c.g);
 c.rgb=lerp(c.rgb,c.rgb*float3(1,.61,.12),mask*face);
 return c*i.color;
 }
 ENDCG
 }
 }
}
