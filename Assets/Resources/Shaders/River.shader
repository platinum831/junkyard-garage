Shader "Junkyard/MillRiver" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard
  #pragma target 3.0
  struct Input { float3 worldPos; float3 viewDir; };
  void surf(Input IN,inout SurfaceOutputStandard o){
   float2 p=IN.worldPos.xz;
   float t=_Time.y;
   float rip=sin(p.y*5-t*3+sin(p.x*1.7+t))+sin(p.y*9+p.x*1.9-t*5)+cos(p.x*4+t+p.y);
   float shore=smoothstep(14,18,abs(p.x-126)+.44*rip);
   float3 col=lerp(float3(.025,.19,.22),float3(.16,.46,.38),shore);
   col+=smoothstep(2.32,3,rip)*.25;
   o.Albedo=col;o.Smoothness=.83;o.Metallic=.23;
   o.Emission=col*.25+float3(.078,.13,.17)*pow(1-saturate(abs(IN.viewDir.y)),3);
  }
  ENDCG
 }
}
