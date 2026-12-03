Shader "Irrigation/HudGlass" {
 Properties { [PerRendererData] _MainTex("Mask",2D)="white"{} _WorldTex("World",2D)="black"{} _BlurSize("Blur pixels",Float)=3 _TintMix("Tint",Range(0,1))=.82
 _StencilComp("Stencil Comparison",Float)=8 _Stencil("Stencil ID",Float)=0 _StencilOp("Stencil Operation",Float)=0 _StencilWriteMask("Stencil Write Mask",Float)=255 _StencilReadMask("Stencil Read Mask",Float)=255 _ColorMask("Color Mask",Float)=15 }
 SubShader { Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"} Stencil{Ref[_Stencil] Comp[_StencilComp] Pass[_StencilOp] ReadMask[_StencilReadMask] WriteMask[_StencilWriteMask]}
 Cull Off Lighting Off ZWrite Off ZTest[unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask[_ColorMask]
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
 #include "UnityCG.cginc"
 #include "UnityUI.cginc"
 struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 screen:TEXCOORD1;float4 local:TEXCOORD2;};
 sampler2D _MainTex,_WorldTex;float4 _WorldTex_TexelSize,_ClipRect;float _BlurSize,_TintMix;
 v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(v2f i):SV_Target {float2 uv=i.screen.xy/i.screen.w;float2 d=abs(_WorldTex_TexelSize.xy)*_BlurSize;
 fixed3 b=tex2D(_WorldTex,uv).rgb*4; b+=tex2D(_WorldTex,uv+float2(d.x,0)).rgb*2; b+=tex2D(_WorldTex,uv-float2(d.x,0)).rgb*2;b+=tex2D(_WorldTex,uv+float2(0,d.y)).rgb*2;b+=tex2D(_WorldTex,uv-float2(0,d.y)).rgb*2;b+=tex2D(_WorldTex,uv+d).rgb;b+=tex2D(_WorldTex,uv-d).rgb;b+=tex2D(_WorldTex,uv+float2(d.x,-d.y)).rgb;b+=tex2D(_WorldTex,uv+float2(-d.x,d.y)).rgb;b/=16;
 fixed4 c=fixed4(lerp(b,i.color.rgb,_TintMix),i.color.a*tex2D(_MainTex,i.uv).a);c.rgb+=fixed3(.015,.035,.055)*i.uv.y;
 #ifdef UNITY_UI_CLIP_RECT
 c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
 #endif
 return c; }
 ENDCG }
 }
}
