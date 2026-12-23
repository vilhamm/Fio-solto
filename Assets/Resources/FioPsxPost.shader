Shader "Hidden/Fio/PsxPost" { // imagem pequena para a tela: neblina, 15 bits, pontilhado e fita VHS
  Properties { _MainTex("",2D)="black"{} }
  SubShader { Cull Off ZWrite Off ZTest Always Pass { CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment f
      #pragma target 3.5
      #include "Psx.cginc"
      sampler2D _MainTex; float4 _PsxCor; // tons por canal, pontilhado, vhs, exposicao
      float h(float2 p){ return frac(sin(dot(p,float2(12.98,78.23)))*43758.5); }
      half3 T(float2 px){ half4 c=tex2Dlod(_MainTex,float4((clamp(px,0,_PsxRes.xy-1)+.5)/_PsxRes.xy,0,0)); return lerp(c.rgb,_PsxFogCor.rgb,PsxNevoa(1/max(c.a,1e-4))); }
      float _PsxSo; // 1: so as pessoas, por cima do cenario
      half4 f(v2f_img i):SV_Target{
        float v=_PsxCor.z, t=floor(_Time.y*15); float2 px=floor(i.uv*_PsxRes.xy); 
        if(v>.001){ float faixa=step(px.y,7)*(h(float2(px.y,t))*10+4), onda=(h(float2(floor(px.y/3),t))-.5)*1.3+step(.985,h(float2(floor(px.y/10),t)))*5; px.x+=floor((faixa+onda)*v+.5); }
        if(_PsxSo>.5) clip(tex2Dlod(_MainTex,float4((clamp(px,0,_PsxRes.xy-1)+.5)/_PsxRes.xy,0,0)).a-1e-4);
        half3 c=T(px);
        if(v>.001){ float s=1+floor(v*1.5); half3 e=half3(T(px-float2(s,0)).r,c.g,T(px+float2(s,0)).b); c=lerp(c,e,.75*v); half g=dot(c,half3(.3,.59,.11)); c=lerp(c,g.xxx,.18*v); c*=1-.12*v*fmod(px.y,2); c+=(h(px+t*1.7)-.5)*.02*v; }
        c=max(0,c)*_PsxCor.w; c=c/(1+c*.35); c=LinearToGammaSpace(saturate(c));
        const float M[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5}; float2 q=fmod(px+16,4); float d=(M[(int)(q.y*4+q.x)]+.5)/16;
        c=saturate(floor(c*_PsxCor.x+lerp(.5,d,_PsxCor.y))/_PsxCor.x); return half4(GammaToLinearSpace(c),1); }
      ENDCG } }
}
