Shader "Junkyard/WorkshopAtlas" {
 Properties { _MainTex ("Workshop palette",2D)="white" {} }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex;
  struct Input { float2 uv_MainTex; };
  void surf(Input IN,inout SurfaceOutputStandard o) {
    o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb;
    o.Smoothness=.32;
    o.Metallic=.14;
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
