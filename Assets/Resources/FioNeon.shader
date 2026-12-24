Shader "Fio/Neon" { // letreiro de neon com o nome da sala: a nevoa clareia, mas nao apaga
  Properties { _MainTex("Fonte",2D)="white"{} _Cor("Cor",Color)=(1,1,1,1) _Luz("Aceso",Float)=1 _Ver("Nada na frente",Float)=1 _Moldura("Tubo em volta",Float)=0 _Tam("Tamanho e tubo",Vector)=(1,1,.1,.02) }
  SubShader { Tags{"Queue"="Transparent+20" "RenderType"="Transparent"} Lighting Off Cull Back ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.0
      #include "Psx.cginc"
      sampler2D _MainTex,_PsxTela,_PsxGenteTela; float _PsxGenteOn,_Luz,_Ver,_Moldura; half4 _Cor; float4 _Tam; // _Tam: meia largura, meia altura, canto, grossura (metros)
      struct o{ float4 p:SV_POSITION; float2 u:TEXCOORD0; float4 s:TEXCOORD1; };
      o v(appdata_base a){ o r; r.p=UnityObjectToClipPos(a.vertex); r.u=a.texcoord.xy; r.s=ComputeScreenPos(r.p); r.s.z=-UnityObjectToViewPos(a.vertex).z; return r; }
      half4 f(o i):SV_Target{
        float2 t=i.s.xy/i.s.w; float n=0; if(_PsxFog.w>.5){ float d=tex2Dlod(_PsxTela,float4(t,0,0)).a; if(_PsxGenteOn>.5) d=max(d,tex2Dlod(_PsxGenteTela,float4(t,0,0)).a); clip(1/max(i.s.z,.02)*1.05+.012-d); n=PsxNevoa(i.s.z); }
        float k=_Luz*_Ver, longe=saturate(i.s.z/45); half3 miolo=lerp(_Cor.rgb,1,.62);
        if(_Moldura>.5){ // tubo arredondado e o clarao dele no ar
          float2 q=abs((i.u-.5)*2*(_Tam.xy+.45))-(_Tam.xy-_Tam.z); float r=length(max(q,0))+min(max(q.x,q.y),0)-_Tam.z, e=abs(r), px=fwidth(r), tubo=1-smoothstep(_Tam.w,_Tam.w+max(px,.008),e);
          float dentro=saturate(-r*2.2), borda=saturate(1-max(r,0)/.45); float halo=(.40*exp(-e*9)+.09*dentro+.16*borda*borda)*lerp(.55,1,n)*borda;
          return half4((lerp(_Cor.rgb,miolo,.8)*tubo+_Cor.rgb*halo)*k,tubo*k*.9); }
        float2 dx=ddx(i.u), dy=ddy(i.u); float s=0; for(int y=0;y<4;y++) for(int x=0;x<4;x++) s+=tex2Dlod(_MainTex,float4(i.u+dx*((x+.5)/4-.5)+dy*((y+.5)/4-.5),0,0)).a; s/=16;
        float a=s*k*lerp(1,.8,longe); half3 c=lerp(_Cor.rgb,miolo,smoothstep(.35,1,s))*1.1; return half4(c*a,a); }
      ENDCG } }
}
