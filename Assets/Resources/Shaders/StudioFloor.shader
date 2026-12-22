Shader "Junkyard/StudioFloor" {
 Properties { _Size("Dimensions", Vector)=(1,1,1,1) }
 SubShader {
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Size;
 struct Out {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 Out vert(appdata_base i){Out o;o.p=UnityObjectToClipPos(i.vertex);o.uv=mul(unity_ObjectToWorld,i.vertex).xz;return o;}
 float4 frag(Out i):SV_Target{
    float2 uv=i.uv/_Size.xy;
    float t=length(uv);
    float2 sq=abs(uv);
    float contact=length(max(sq-float2(.67,.67),0));
    float occlusion=.61*exp(-contact*contact*6)+.20*exp(-t*t);
    float drop=length((sq-float2(_Size.z,_Size.w))*float2(4,6));
    occlusion+=.40*exp(-drop*drop);
    float3 c=lerp(float3(.1412,.1804,.2157),float3(.419,.495,.545),exp(-.115*t*t));
    c*=1-min(.97,occlusion);
    #ifndef UNITY_COLORSPACE_GAMMA
    c=GammaToLinearSpace(c);
    #endif
    return float4(c,1);
 }
 ENDCG
 }
 }
}
