Shader "Fio/Post" {
  Properties { _MainTex("",2D)="white"{} }
  CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0
    sampler2D _MainTex,_AO,_Bloom; float4 _MainTex_TexelSize; sampler2D_float _CameraDepthTexture; float4 _CameraDepthTexture_TexelSize; float4 _Proj; float _Amount,_UseAO;
    struct o{ float4 p:SV_POSITION; float2 u:TEXCOORD0; };
    o v(appdata_img a){ o r; r.p=UnityObjectToClipPos(a.vertex); r.u=a.texcoord; return r; }
    float3 VP(float2 u){ float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(u,0,0))); return float3((u*2-1)*_Proj.xy*z,z); }
    float hash(float2 p){ return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715)))); }
  ENDCG
  SubShader { Cull Off ZWrite Off ZTest Always
    Pass { CGPROGRAM // 0 sombra de contato
      #pragma vertex v
      #pragma fragment f
      half4 f(o i):SV_Target{
        float2 t=_CameraDepthTexture_TexelSize.xy; float3 c=VP(i.u); if(c.z>70) return 1;
        float3 r=VP(i.u+float2(t.x,0))-c, l=c-VP(i.u-float2(t.x,0)), u=VP(i.u+float2(0,t.y))-c, d=c-VP(i.u-float2(0,t.y));
        float3 n=normalize(cross(abs(r.z)<abs(l.z)?r:l, abs(u.z)<abs(d.z)?u:d)); if(dot(n,c)>0) n=-n;
        float a=hash(i.p.xy)*6.2832, occ=0, R=.55; float2 sr=R/(c.z*_Proj.xy)*.5;
        for(int k=0;k<12;k++){ float q=(k+.5)/12; float an=a+k*2.39996; float3 s=VP(i.u+float2(cos(an),sin(an))*q*sr)-c; float m=length(s)+1e-4; occ+=saturate(dot(n,s)/m-.08)*saturate(1-m/(R*1.6)); }
        return saturate(1-occ/12*2.6); }
      ENDCG }
    Pass { CGPROGRAM // 1 suaviza a sombra
      #pragma vertex v
      #pragma fragment f
      half4 f(o i):SV_Target{ float z=VP(i.u).z; float s=0,w=0; for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++){ float2 u=i.u+float2(x,y)*_MainTex_TexelSize.xy; float k=saturate(1-abs(VP(u).z-z)*4)+.001; s+=tex2Dlod(_MainTex,float4(u,0,0)).r*k; w+=k; } return s/w; }
      ENDCG }
    Pass { CGPROGRAM // 2 separa os brilhos
      #pragma vertex v
      #pragma fragment f
      half4 f(o i):SV_Target{ half3 c=min(tex2D(_MainTex,i.u).rgb,12); half b=max(c.r,max(c.g,c.b)); return half4(c*saturate((b-1.7)/max(b,.01)),1); }
      ENDCG }
    Pass { CGPROGRAM // 3 reduz
      #pragma vertex v
      #pragma fragment f
      half4 f(o i):SV_Target{ float2 t=_MainTex_TexelSize.xy; return (tex2D(_MainTex,i.u)*2+tex2D(_MainTex,i.u+t)+tex2D(_MainTex,i.u-t)+tex2D(_MainTex,i.u+float2(t.x,-t.y))+tex2D(_MainTex,i.u+float2(-t.x,t.y)))/6; }
      ENDCG }
    Pass { Blend One One CGPROGRAM // 4 amplia somando
      #pragma vertex v
      #pragma fragment f
      half4 f(o i):SV_Target{ float2 t=_MainTex_TexelSize.xy; return (tex2D(_MainTex,i.u+t)+tex2D(_MainTex,i.u-t)+tex2D(_MainTex,i.u+float2(t.x,-t.y))+tex2D(_MainTex,i.u+float2(-t.x,t.y)))*.25*.8; }
      ENDCG }
    Pass { CGPROGRAM // 5 junta tudo, névoa e cor de cinema
      #pragma vertex v
      #pragma fragment f
      half4 f(o i):SV_Target{
        float3 c=tex2D(_MainTex,i.u).rgb; float z=VP(i.u).z; if(_UseAO>.5) c*=lerp(1,tex2D(_AO,i.u).r,.85);
        c=lerp(c,float3(.062,.066,.072),(1-exp(-z*.008))*step(z,150)); c+=tex2D(_Bloom,i.u).rgb*.055; c*=_Amount;
        c=saturate((c*(2.51*c+.03))/(c*(2.43*c+.59)+.14));
        float g=dot(c,float3(.3,.59,.11)); c=lerp(g.xxx,c,1.06); float2 q=i.u-.5; c*=1-dot(q,q)*.55; float gr=frac(sin(dot(i.p.xy+frac(_Time.y)*61,float2(12.9898,78.233)))*43758.5453)-.5; c+=gr*.035*(c+.004);
        return half4(c,1); }
      ENDCG }
    Pass { CGPROGRAM // 6 suaviza serrilhado
      #pragma vertex v
      #pragma fragment f
      float L(float2 u){ return dot(tex2D(_MainTex,u).rgb,float3(.3,.59,.11)); }
      half4 f(o i):SV_Target{ float2 t=_MainTex_TexelSize.xy; float a=L(i.u-t),b=L(i.u+float2(t.x,-t.y)),c=L(i.u+float2(-t.x,t.y)),d=L(i.u+t),m=L(i.u);
        float lo=min(m,min(min(a,b),min(c,d))),hi=max(m,max(max(a,b),max(c,d))); if(hi-lo<max(.03,hi*.1)) return tex2D(_MainTex,i.u);
        float2 e=float2(-((a+b)-(c+d)),(a+c)-(b+d)); float r=max((a+b+c+d)*.03,.008); e=clamp(e/(min(abs(e.x),abs(e.y))+r),-8,8)*t;
        float3 A=.5*(tex2D(_MainTex,i.u+e*(1./3-.5)).rgb+tex2D(_MainTex,i.u+e*(2./3-.5)).rgb),B=A*.5+.25*(tex2D(_MainTex,i.u-e*.5).rgb+tex2D(_MainTex,i.u+e*.5).rgb);
        float l=dot(B,float3(.3,.59,.11)); return half4(l<lo||l>hi?A:B,1); }
      ENDCG }
    Pass { CGPROGRAM // 7 reflexo de tela no piso liso
      #pragma vertex v
      #pragma fragment f
      sampler2D _CameraGBufferTexture1,_CameraGBufferTexture2; float4x4 _View;
      half4 f(o i):SV_Target{
        half4 c0=tex2D(_MainTex,i.u); float3 p=VP(i.u); float3 n=tex2Dlod(_CameraGBufferTexture2,float4(i.u,0,0)).xyz*2-1; float sm=tex2Dlod(_CameraGBufferTexture1,float4(i.u,0,0)).a;
        if(p.z>35||n.y<.9||sm<.35) return c0;
        n=mul((float3x3)_View,normalize(n)); n.z=-n.z; float3 d=normalize(p), r=normalize(reflect(d,n)); float j=hash(i.p.xy), st=.12, t=st*(.4+j), pt=0; float2 hu=0; float hit=0;
        [loop] for(int k=0;k<30;k++){ float3 q=p+n*.02+r*t; if(q.z<.1) break; float2 u=q.xy/(_Proj.xy*q.z)*.5+.5; if(any(u<0)||any(u>1)) break; float z=VP(u).z, df=q.z-z;
          if(df>0&&df<max(.35,(t-pt)*1.6)){ float lo=pt,hi=t; for(int b=0;b<5;b++){ float md=(lo+hi)*.5; float3 g=p+n*.02+r*md; float2 gu=g.xy/(_Proj.xy*g.z)*.5+.5; if(g.z>VP(gu).z) hi=md; else lo=md; hu=gu; } hit=1; break; }
          pt=t; t+=st; st*=1.16; }
        if(hit<.5) return c0; float2 e=saturate((.5-abs(hu-.5))*7); float fr=.05+.95*pow(1-saturate(dot(-d,n)),5); float2 bl=_MainTex_TexelSize.xy*(1-sm)*min(t,4)*9;
        half3 s=(tex2Dlod(_MainTex,float4(hu,0,0)).rgb+tex2Dlod(_MainTex,float4(hu+bl,0,0)).rgb+tex2Dlod(_MainTex,float4(hu-bl,0,0)).rgb+tex2Dlod(_MainTex,float4(hu+float2(bl.x,-bl.y),0,0)).rgb+tex2Dlod(_MainTex,float4(hu-float2(bl.x,-bl.y),0,0)).rgb)/5;
        return half4(c0.rgb+min(s,1.4)*fr*exp(-t*.16)*e.x*e.y*smoothstep(.35,.7,sm),1); }
      ENDCG }
  }
}
