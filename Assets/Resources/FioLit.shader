Shader "Fio/Lit" {
  Properties { _Color("Cor",Color)=(1,1,1,1) _Glow("Brilho",Color)=(0,0,0,0) _Gloss("Liso",Range(0,1))=0.2 _Metal("Metal",Range(0,1))=0 _Kind("Tipo",Float)=0 }
  SubShader { Tags{"RenderType"="Opaque"} LOD 200
    CGPROGRAM
    #pragma surface surf Standard fullforwardshadows
    #pragma target 3.0
    struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };
    fixed4 _Color; half4 _Glow; half _Gloss,_Metal; float _Kind; sampler2D _FioN,_FioB;
    void surf(Input i, inout SurfaceOutputStandard o){
      float3 wn=WorldNormalVector(i,float3(0,0,1)), a=abs(wn), p=i.worldPos;
      float2 uv = a.y>.6 ? p.xz : (a.x>a.z ? p.zy : p.xy);
      float4 n1=tex2D(_FioN,uv*.09), n2=tex2D(_FioN,uv*.63+.37);
      float wear=n1.r*.6+n2.r*.4; float3 col=_Color.rgb*lerp(.72,1.2,wear); float gl=_Gloss*lerp(.6,1.2,n2.g), me=_Metal;
      float3 b=UnpackNormal(tex2D(_FioB,uv*.8)); float2 bump=b.xy*(_Metal>.2?.04:.12);
      if(_Kind>.5&&_Kind<1.5){ // concreto polido
        float2 d=abs(frac(uv/4)-.5); float jw=fwidth(max(d.x,d.y)); float jn=smoothstep(.496-jw,.4985,max(d.x,d.y))*saturate(.004/max(jw,.0001));
        float wet=smoothstep(.5,.68,n1.r); col=_Color.rgb*lerp(.7,1.15,n1.g*.5+n2.r*.5)*lerp(1,.72,wet)*(1-.65*jn);
        gl=lerp(.42,.86,wet)*(1-.7*jn)-n2.b*.08; bump*=lerp(1.6,.3,wet);
      } else if(_Kind<2.5&&_Kind>1.5){ // parede: sujeira perto do chão
        col*=lerp(.55,1,saturate(p.y*.45+n2.r*.6)); col*=1-.35*smoothstep(.62,.8,tex2D(_FioN,uv*float2(.5,.05)).r); bump*=2.2;
        if(a.y<.6){ float2 bk=uv/float2(.4,.2); bk.x+=.5*fmod(abs(floor(bk.y)),2); float2 bf=abs(frac(bk)-.5), bw=fwidth(bk); float fd=saturate(1.4-max(bw.x,bw.y)*5); float2 mj=smoothstep(float2(.47,.44)-bw,float2(.49,.48),bf); float mo=max(mj.x,mj.y)*fd; col*=1-.38*mo; gl*=1-.6*mo; float2 sg=sign(frac(bk)-.5)*mj*fd; bump+=sg*.35*(1-mo*.5); float hb=frac(sin(dot(floor(bk),float2(12.99,78.23)))*43758.5); col*=lerp(1,.9+.2*hb,fd); }
      } else if(_Kind<3.5&&_Kind>2.5){ // piso perfurado
        float2 t=abs(frac(uv/.6)-.5); float edge=smoothstep(.485,.495,max(t.x,t.y)); float2 id=floor(uv/.6); float hv=frac(sin(dot(id,float2(41.3,289.1)))*4375.85), perf=step(.8,hv);
        float2 g=uv/float2(.1,.05), h=abs(frac(g)-.5); float fw=max(fwidth(g.x),fwidth(g.y));
        float hole=(1-smoothstep(.26,.34,max(h.x*.95,h.y)))*step(max(t.x,t.y),.42); hole=lerp(hole,.34*step(max(t.x,t.y),.42),saturate(fw*1.6-.3));
        hole*=perf; float sp=tex2D(_FioN,uv*2.3).g; col*=(.93+.14*frac(hv*7.3))*lerp(1,smoothstep(.3,.42,sp)*.18+.84,1-perf)*(1-.93*hole)*(1-.6*edge); gl=lerp(gl,_Gloss*lerp(.75,1.15,n1.r),1-perf)*(1-hole)*(1-.6*edge); me=perf*.6*(1-hole); bump*=(1-hole)*.4;
      } else if(_Kind<4.5&&_Kind>3.5){ // metal escovado
        float s=tex2D(_FioN,uv*float2(.15,4)).b; col*=lerp(.85,1.12,s); gl*=lerp(.8,1.15,s);
      } else if(_Kind>4.5&&_Kind<5.5){ // telha ondulada
        float w=uv.x*6.2832/.32; float f=saturate(1.6-fwidth(w)); bump.x+=cos(w)*.75*f; col*=lerp(1,.72+.28*sin(w),f)*lerp(.6,1,saturate(p.y*.25+n1.r*.6));
      } else if(_Kind>5.5&&_Kind<6.5){ // faixa de perigo
        float s=step(.5,frac((uv.x+uv.y)/.5)); col=lerp(float3(.03,.03,.035),_Color.rgb,s)*lerp(.6,1.1,wear);
      }
      float3 dn=fwidth(wn); gl=lerp(gl,min(gl,.15),saturate(dot(dn,dn)*1.5)); o.Albedo=col; float tr=_Kind>6.5 ? .62+.38*saturate(sin(_Time.y*7+dot(p,float3(6,11,6)))*2+sin(_Time.y*17+dot(p,float3(3,5,3)))) : 1; o.Emission=_Glow.rgb*tr; o.Smoothness=saturate(gl); o.Metallic=me; o.Normal=normalize(float3(bump,1));
    }
    ENDCG }
  FallBack "Diffuse"
}
