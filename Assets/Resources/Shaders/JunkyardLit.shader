Shader "Junkyard/Lit"
{
    Properties
    {
        [HideInInspector] _GroundOverlay ("Ground marking",Float)=0
        _Surface ("Surface type",Float)=0
        _Color ("Color", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.25
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        float _Surface, _CountyWet, _CountySnow, _CountySeason;
        float _GroundOverlay,_TerrainReady;
        sampler2D _CountyCuts;
        float fleck(float2 p){
            float3 s=frac(p.xyx*float3(.1031,.11369,.13787));
            s+=dot(s,s.yzx+19.19);return frac((s.x+s.y)*s.z);
        }
        float stain(float2 p){
            float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(fleck(a),fleck(a+float2(1,0)),f.x),lerp(fleck(a+float2(0,1)),fleck(a+1),f.x),f.y);
        }
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;

        struct Input
        {
            float3 worldPos;
            float4 tint : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            if(_GroundOverlay>.5 && _TerrainReady>.5){
                float2 grid=(IN.worldPos.xz+float2(300,260))*2;
                float2 uv=(grid+.5)/float2(1201,1041);
                clip(.01-tex2D(_CountyCuts,uv).r);
            }
            o.Albedo = _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            if(_Surface>.5){
                float2 p=IN.worldPos.xz;
                float nearFade=1-smoothstep(5,45,distance(_WorldSpaceCameraPos,IN.worldPos));
                float grain=(fleck(floor(p*93))-.5)*nearFade;
                float mottling=stain(p*.21)*.62+stain(p*1.26)*.28+stain(p*9)*.1;
                if(_Surface>4.5){
                    // Bank layers follow the real excavation. Damp low spots stay darker.
                    float depth=max(0,-IN.worldPos.y);
                    float layer=smoothstep(.25,.6,depth+.26*(mottling-.5));
                    float pool=smoothstep(.045,.19,depth)*_CountyWet;
                    float strata=sin(21*depth+stain(p*.83)*3);
                    o.Albedo*=lerp(float3(1,1,1),float3(1.22,1.48,1.62),layer);
                    o.Albedo*=(.67+.65*mottling+.26*grain+.07*layer*strata)*(1-.34*pool);
                    o.Smoothness=lerp(o.Smoothness,.86,pool);
                }else if(_Surface>3.5){
                    float wet=_CountyWet*smoothstep(.2,.77,mottling);
                    float3 paint=IN.tint.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    paint=GammaToLinearSpace(paint);
                    #endif
                    o.Albedo=paint*(.8+.36*mottling+.21*grain)*(1-.29*wet);
                    o.Smoothness=.16+.6*wet;
                }else if(_Surface<1.5){
                    o.Albedo*=lerp(float3(.52,.69,.59),float3(1.37,1.24,1.08),mottling)+grain*.19;
                    float wet=_CountyWet*smoothstep(.26,.69,mottling);
                    o.Albedo=lerp(o.Albedo,float3(.125,.071,.036),wet*.9);
                    o.Smoothness=lerp(o.Smoothness,.69,wet);
                }else if(_Surface<2.5){
                    o.Albedo*=.72+.48*mottling+.24*grain;
                    o.Smoothness=.12+.13*stain(p*.57);
                }else{
                    float2 seams=abs(frac(p/3.2)-.5);
                    float joint=smoothstep(.494,.499,max(seams.x,seams.y))*nearFade;
                    o.Albedo*=.72+.45*mottling+.085*grain-joint*.18;
                    o.Smoothness=.28+.28*mottling;
                }
                if(_Surface<1.5){
                    if(_CountySeason==1)o.Albedo*=float3(1.21,1.04,.76);
                    if(_CountySeason==2)o.Albedo*=float3(1.62,.87,.56);
                    if(_CountySeason==3)o.Albedo*=float3(.82,.82,.87);
                }
                if(_Surface<1.5||_Surface>3.5){
                    float snow=saturate(_CountySnow*1.85-mottling*.82);
                    o.Albedo=lerp(o.Albedo,float3(.8,.88,.97)*(.86+.17*mottling),snow);
                    o.Smoothness=lerp(o.Smoothness,.25,snow);
                }
            }
            o.Alpha = _Color.a;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
