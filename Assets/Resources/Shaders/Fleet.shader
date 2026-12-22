Shader "Junkyard/Fleet" {
 Properties { _Studio("Studio", 2D)="black"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _Studio; float _Focus;
 struct Input { float4 color : COLOR; float3 worldNormal; float3 worldPos; };
 void surf(Input IN, inout SurfaceOutputStandard o) {
   half3 c=IN.color.rgb;
   #ifndef UNITY_COLORSPACE_GAMMA
   c=GammaToLinearSpace(c);
   #endif
   float k=IN.color.a;
   float3 N=normalize(IN.worldNormal);
   float3 V=normalize(_WorldSpaceCameraPos.xyz-IN.worldPos);
   float3 R=reflect(-V,N);
   float f=pow(1-saturate(dot(N,V)),3);
   float sky=smoothstep(-.1,.28,R.y);
   float band=smoothstep(.36,.39,R.y)*(1-smoothstep(.44,.53,R.y));
   float3 env=lerp(float3(.04,.043,.05),float3(.30,.51,.72),sky)+band*.18;
   float2 uv=float2(.5+atan2(R.z,R.x)*.159155,.5+asin(clamp(R.y,-1,1))*.31831);
   float3 studio=tex2Dbias(_Studio,float4(uv,0,k<.2?3:1.5)).rgb;
   env=env*.38+studio/(studio+.78)*1.6;
   o.Albedo=c;
   o.Metallic=k>.7&&k<.84?.65:.17;
   o.Smoothness=k<.2?.18:k>.56&&k<.7?.93:.65;
   o.Emission=k>.96?c*.72:k>.84?env*.21+float3(.009,.019,.028):k>.7?env*.46:k>.2?env*(k*.24+.36*f):0;
   o.Emission+=_Focus*float3(.018,.22,.15)*(.32+.68*f);
   o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Diffuse"
}





