Shader "Junkyard/AutoGlass" {
 Properties { _Studio("Studio", 2D)="black"{} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 ZWrite Off
 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _Studio; float _Focus;
 struct Out {float4 position:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; float film:TEXCOORD2;};
 Out vert(appdata_full a){
   Out o;o.film=a.color.g+a.color.b<.001 ? a.color.r : 0;o.position=UnityObjectToClipPos(a.vertex);o.n=UnityObjectToWorldNormal(a.normal);o.world=mul(unity_ObjectToWorld,a.vertex).xyz;return o;
 }
 float4 frag(Out i):SV_Target{
   float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world),r=reflect(-v,n);
   float f=pow(1-saturate(dot(n,v)),3);
   float2 uv=float2(.5+atan2(r.z,r.x)*.159155,.5+asin(clamp(r.y,-1,1))*.31831);
   float3 env=tex2D(_Studio,uv).rgb;
   float3 c=float3(.045,.105,.15)+float3(.105,.165,.21)*smoothstep(-.1,.65,r.y)+env/(env+1)*(.14+.23*f);
   return float4(c*(1-.82*i.film)+_Focus*float3(0,.37,.26),lerp(.28+.34*f,.99,i.film));
 }
 ENDCG
 }
 }
}


