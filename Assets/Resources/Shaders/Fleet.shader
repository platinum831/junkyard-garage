Shader "Junkyard/Fleet" {
 Properties { _Studio("Studio", 2D)="black"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows vertex:panelVert addshadow
 #pragma target 3.0
 sampler2D _Studio; float _Focus; float4 _Panel; float _Step, _Top, _PaintZone, _CoatStep; float4 _PaintMix;
 float _BodyMud; float _Dent;float4 _DentAxis;
 struct Input { float4 color : COLOR; float3 worldNormal; float3 worldPos; float3 localPaint; };
 void panelVert(inout appdata_full v, out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.localPaint=v.vertex.xyz;
   if(_Dent>0 && _Panel.w>0){
     float3 rel=mul(unity_ObjectToWorld,v.vertex).xyz-_Panel.xyz;
     float3 axis=_DentAxis.xyz;
     float3 lateral=rel-axis*dot(axis,rel);
     float radius=max(.08,_Panel.w*4.2);
     float falloff=saturate(1-dot(lateral,lateral)/(radius*radius));
     if(abs(dot(rel,axis))<.13){
       v.vertex.xyz-=mul((float3x3)unity_WorldToObject,axis)*(.045*falloff*falloff*_Dent);
       v.normal=normalize(v.normal-mul((float3x3)unity_WorldToObject,lateral)*(.18*falloff*_Dent/(radius*radius)));
     }
   }
 }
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
   env=env*.38+studio/(studio+.78)*.72;
   o.Albedo=c;
   o.Metallic=k>.7&&k<.84?.65:.17;
   o.Smoothness=k<.2?.18:k>.56&&k<.7?.48:.44;
   o.Emission=k>.96?c*.72:k>.84?env*.21+float3(.009,.019,.028):k>.7?env*.46:k>.2?env*(k*.24+.36*f):0;
   if((k>.60 && k<.64)||(k>.546 && k<.587)){
     // Broad planes of colour keep the body silhouette legible at driving distance.
     float upper=smoothstep(.15,.7,N.y);
     float edge=smoothstep(.32,.92,f);
     o.Albedo=c*(.94+.06*upper);
     o.Metallic=.08;
     o.Smoothness=.48;
     o.Emission=c*(.035+.035*upper)+env*(.018+.085*edge);
   }
   o.Emission+=_Focus*float3(.018,.22,.15)*(.32+.68*f);
   if(_PaintZone>0 && abs(k*255-_PaintZone)<.4){
     float3 delta=IN.worldPos-_Panel.xyz;
     float2 tile=saturate(float2(_Top>1.5?delta.x:delta.z,-(_Top>.5&&_Top<1.5?delta.x:delta.y))/(_Panel.w*float2(8,6))+.5);
     float2 grid=floor(tile*3.999);
     float coatIndex=grid.y*4+(fmod(grid.y,2)>.5?3-grid.x:grid.x);
     if(coatIndex<_CoatStep){
       o.Albedo=coatIndex<_CoatStep-16?_PaintMix.rgb:float3(.38,.39,.41);
       o.Metallic=coatIndex<_CoatStep-16?.3:.02;
       o.Smoothness=coatIndex<_CoatStep-32?.92:.22;
       o.Emission=coatIndex<_CoatStep-32?env*.13:0;
     }
   }
   if(_Panel.w>0 && _Dent<=0 && _PaintZone==0){
     float3 rel=IN.worldPos-_Panel.xyz;
     if(_Top>1.5)rel=rel.zyx;else if(_Top>.5)rel=rel.yxz;
     float2 q=float2(rel.z,-rel.y)/_Panel.w;
     float2 dist=abs(q)-float2(4,3);
     float edge=max(dist.x,dist.y);
     if(abs(rel.x)<.17 && edge<.5){
       float2 xy=q+float2(4,3);
       float t=dist.x>dist.y?(q.x>0?8+xy.y:28-xy.y):(q.y>0?22-xy.x:xy.x);
       float2 cell=floor(saturate(xy/float2(8,6)) * 3.999);
       float order=cell.y*4+(fmod(cell.y,2)>.5?3-cell.x:cell.x);
       float grit=frac(sin(dot(floor(q*39),float2(12.9898,78.233)))*43758.5453);
       float patina=sin(q.x*4+sin(q.y*8))+cos(q.y*5+sin(q.x*4))+grit;
       if(edge<0){
         if(_Step==44)clip(-1);
         o.Metallic=.68;o.Smoothness=.43;o.Emission=env*.12;
         o.Albedo=float3(.25,.29,.32)*(.82+grit*.21);
         if(_Step<16 && order>=_Step && edge<-.1+patina*.08){
           o.Albedo=lerp(float3(.047,.009,.003),float3(.49,.14,.026),saturate(.38+patina*.22+grit*.25));
           o.Metallic=.09;o.Smoothness=.13;o.Emission=0;
         }
       }
       if(_Step>=76 && edge<.08 && order<_Step-76){
         bool coarse=order<_Step-92;
         bool fine=order<_Step-108;
         float scratches=sin(q.y*87+q.x*12+grit)*.035;
         o.Albedo=fine?float3(.57,.56,.51)*(.98+.02*grit):
                  coarse?float3(.43,.42,.37)*(.92+.13*grit+scratches):
                  float3(.63,.45,.25)*(.8+.2*grit);
         o.Metallic=0;o.Smoothness=fine?.31:coarse?.16:.09;o.Emission=0;
       }
       if((_Step<76 || order>=_Step-76) && abs(edge)<.068 && (_Step>=44 || t<_Step-16)){
         o.Albedo=.012;o.Emission=0;
         if(t<_Step-48){
           o.Albedo=float3(.34,.37,.41)*(.8+.2*cos(t*47));o.Metallic=.86;o.Emission=env*.3;
         }
       }
     }
   }
   if(_BodyMud>0 && k<.96){
     // Object space keeps splashes fixed on moving panels and rotating wheels.
     float3 p=IN.localPaint;
     float3 cell=floor(p*float3(38,49,38));
     float grain=frac(sin(dot(cell,float3(12.9898,78.233,39.425)))*43758.5453);
     float spray=.15*sin(p.z*13+p.x*9)+.082*sin(p.z*27-p.y*22);
     float coverage=smoothstep(.04,.24,_BodyMud*1.29+.16+spray+grain*.44-max(0,p.y));
     float dirt=coverage*saturate(_BodyMud*4)*(.57+grain*.41);
     o.Albedo=lerp(o.Albedo,float3(.164,.081,.033)*(.64+.58*grain),dirt);
     o.Metallic*=1-dirt;
     o.Smoothness=lerp(o.Smoothness,.22,dirt);
     o.Emission*=1-dirt;
   }
   o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Diffuse"
}





