Shader "Junkyard/Fit"{
 SubShader {
 Tags {"Queue"="Transparent+10" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f{float4 pos:SV_POSITION;float3 normal:TEXCOORD0;float3 eye:TEXCOORD1;};
 v2f vert(appdata_base v){
 v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);o.eye=WorldSpaceViewDir(v.vertex);return o;}
 fixed4 frag(v2f i):SV_Target {
 float f=1-saturate(dot(normalize(i.eye),normalize(i.normal)));
 return float4(.08,.95,.72,.36+.54*f*f);
 }
 ENDCG
 }
 }
}
