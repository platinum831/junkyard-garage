Shader "Junkyard/CountySky" {
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _Horizon, _SunDir;
   float _Day;
   struct Out {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
   Out vert(float4 vertex:POSITION){
     Out o;o.pos=UnityObjectToClipPos(vertex);o.ray=vertex.xyz;return o;
   }
   float rand2(float2 p){
     float3 a=frac(float3(p.xyx)*float3(.1031,.103,.0973));
     a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);
   }
   float pattern(float2 p){
     float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
     return lerp(lerp(rand2(a),rand2(a+float2(1,0)),b.x),lerp(rand2(a+float2(0,1)),rand2(a+1),b.x),b.y);
   }
   float4 frag(Out i):SV_Target{
     float3 v=normalize(i.ray);
     float y=saturate(v.y);
     float s=saturate(dot(v,normalize(_SunDir.xyz)));
     float3 zenith=lerp(float3(.017,.028,.085),float3(.11,.36,.65),_Day);
     float3 c=lerp(_Horizon.rgb,zenith,sqrt(y));
     float2 p=v.xz/(y+.08)*1.16+_Time.y*float2(.003,.0018);
     float cloud=.51*pattern(p)+.26*pattern(p*2.14)+.15*pattern(p*4.42)+.08*pattern(p*9.21);
     float mass=smoothstep(.48,.71,cloud)*smoothstep(.01,.21,y);
     float3 vapor=lerp(float3(.04,.061,.11),lerp(_Horizon.rgb,float3(1,.97,.9),smoothstep(.43,.77,cloud)),_Day);
     c=lerp(c,vapor,mass*.87);
     c+=float3(1,.75,.41)*_Day*(.29*pow(s,15)+.46*pow(s,220)+1.8*smoothstep(.99974,.99985,s));
     float2 stars=v.xz/(y+.3)*260;
     c+=(1-_Day)*step(.998,rand2(floor(stars)))*(1-smoothstep(.05,.28,length(frac(stars)-.5)))*y;
     return float4(c,1);
   }
   ENDCG
  }
 }
}