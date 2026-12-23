Shader "Fio/Text" {
  Properties { _MainTex("Fonte",2D)="white"{} _Color("Cor",Color)=(1,1,1,1) }
  SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} Lighting Off Cull Back ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.0
      #include "Psx.cginc"
      sampler2D _MainTex,_PsxTela,_PsxGenteTela; float _PsxGenteOn; fixed4 _Color; // no estilo PS1 o texto sai nitido, por cima da imagem pequena, e some atras das coisas
      struct o{ float4 p:SV_POSITION; float2 u:TEXCOORD0; fixed4 c:COLOR; float4 s:TEXCOORD1; };
      o v(appdata_full a){ o r; r.p=UnityObjectToClipPos(a.vertex); r.u=a.texcoord.xy; r.c=a.color*_Color; r.s=ComputeScreenPos(r.p); r.s.z=-UnityObjectToViewPos(a.vertex).z; return r; }
      fixed4 f(o i):SV_Target{ fixed4 c=i.c; if(_PsxFog.w>.5){ float d=tex2Dlod(_PsxTela,float4(i.s.xy/i.s.w,0,0)).a; if(_PsxGenteOn>.5) d=max(d,tex2Dlod(_PsxGenteTela,float4(i.s.xy/i.s.w,0,0)).a); clip(1/max(i.s.z,.02)*1.05+.012-d); c.a*=1-PsxNevoa(i.s.z); } float2 dx=ddx(i.u),dy=ddy(i.u); float s=0; for(int y=0;y<4;y++) for(int x=0;x<4;x++) s+=tex2Dlod(_MainTex,float4(i.u+dx*((x+.5)/4-.5)+dy*((y+.5)/4-.5),0,0)).a; c.a*=s/16; return c; }
      ENDCG } }
}
