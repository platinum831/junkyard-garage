Shader "Junkyard/TowFinish" {
 Properties { _MainTex ("Deck",2D)="white" {} _Color ("Finish",Color)=(1,1,1,1) }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex;
  fixed4 _Color;
  struct Input { float2 uv_MainTex; };
  void surf(Input IN,inout SurfaceOutputStandard o) {
    fixed3 c=tex2D(_MainTex,IN.uv_MainTex).rgb;
    o.Albedo=lerp(c,dot(c,float3(.3,.59,.11))*1.6,saturate(1-min(_Color.r,min(_Color.g,_Color.b))))*_Color.rgb;
    o.Smoothness=.31;
    o.Metallic=.15;
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}