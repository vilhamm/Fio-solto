Shader "Fio/Psx" { // PS1: vertice tremendo, textura torta, luz por vertice, sem brilho nem relevo
  Properties { _Color("Cor",Color)=(1,1,1,1) _Glow("Brilho",Color)=(0,0,0,0) _Gloss("",Float)=0 _Metal("",Float)=0 _Kind("Tipo",Float)=0
    _PsxTex("Textura",2D)="white"{} _Esc("Repeticoes por metro",Float)=1 _Malha("Usa o mapa da malha",Float)=0 _Forca("Contraste da textura",Float)=1 _Vulto("Some no escuro",Float)=0 _Falha("Pontos que faltam",Float)=0 [Enum(Off,0,Back,2)] _Lado("Lado",Float)=2 }
  SubShader { Tags{"RenderType"="Opaque"} Cull [_Lado]
    Pass { Tags{"LightMode"="Always"} CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.5
      #pragma multi_compile_instancing
      #pragma multi_compile _ PSX_GENTE
      #include "Psx.cginc"
      fixed4 _Color; half4 _Glow; float _Kind,_Esc,_Malha,_Metal,_Forca,_Vulto,_Falha; sampler2D _PsxTex,_PsxTela;
      struct a2{ float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
      struct o{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 tw:TEXCOORD2; float4 uv:TEXCOORD3; half3 l:TEXCOORD4; float z:TEXCOORD5;
      #ifdef PSX_GENTE
        float4 s:TEXCOORD6;
      #endif
      };
      o v(a2 a){ o r; UNITY_SETUP_INSTANCE_ID(a); r.p=PsxPos(a.vertex.xyz); r.w=mul(unity_ObjectToWorld,float4(a.vertex.xyz,1)).xyz; r.n=UnityObjectToWorldNormal(a.normal);
        float k=PsxK(r.p); r.tw=float4(r.w*k,k); r.uv=float4(a.uv,a.uv*k); r.l=PsxLuz(r.w,normalize(r.n)); r.z=-mul(UNITY_MATRIX_V,float4(r.w,1)).z;
      #ifdef PSX_GENTE
        r.s=ComputeScreenPos(r.p);
      #endif
        return r; }
      half4 f(o i):SV_Target{
      #ifdef PSX_GENTE
        clip(1/max(i.z,.02)*1.012+.002-tex2Dlod(_PsxTela,float4(i.s.xy/i.s.w,0,0)).a); if(_Falha>0){ uint2 q=(uint2)i.p.xy&3; uint e=q.x^q.y; clip((((e&1)<<3|(q.y&1)<<2|(e&2)|(q.y&2)>>1)+.5)/16-_Falha); } // a pessoa some atras do cenario, que ja esta na imagem pequena
      #endif
        float3 n=normalize(i.n), b=abs(n), p=lerp(i.w,i.tw.xyz/i.tw.w,_PsxA.y); float2 u=b.y>.6?p.xz:(b.x>b.z?p.zy:p.xy);
        if(_Malha>.5) u=lerp(i.uv.xy,i.uv.zw/i.tw.w,_PsxA.y); else u*=_Esc;
        float2 gx=ddx(u)*.6, gy=ddy(u)*.6; half3 t=_Malha>.5?tex2Dgrad(_PsxTex,u,gx,gy).rgb:lerp(1,tex2Dlod(_PsxTex,float4(u,0,0)).rgb*1.6,_Forca); // de longe a textura das pessoas usa a versao menor, sem chuvisco
        half3 l=i.l; if(_PsxA.z<.999) l=lerp(PsxLuz(i.w,n),l,_PsxA.z);
      #ifdef PSX_GENTE
        l+=_PsxPiso*(1-_Vulto)*saturate(1.1-l.g)*(.62+.25*n.y+.50*saturate(dot(n,normalize(_WorldSpaceCameraPos-i.w)))); // quem olha para voce tem o rosto aceso
      #else
        if(_Malha>.5) l+=_PsxPiso*saturate(1-l.g)*(.72+.28*n.y); // gente nao some no escuro do patio
      #endif
        float pisca=_Kind>6.5?.62+.38*saturate(sin(_Time.y*7+dot(i.w,float3(6,11,6)))*2+sin(_Time.y*17+dot(i.w,float3(3,5,3)))):1;
        return half4(_Color.rgb*t*l*(1+_Metal*.5)+_Glow.rgb*pisca,1/max(i.z,.02)); }
      ENDCG }
    Pass { Tags{"LightMode"="ShadowCaster"} ColorMask 0 CGPROGRAM // so para o visual normal
      #pragma vertex v
      #pragma fragment f
      #pragma multi_compile_shadowcaster
      #pragma multi_compile_instancing
      #include "UnityCG.cginc"
      struct a2{ float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct o{ V2F_SHADOW_CASTER; };
      o v(a2 v){ o r; UNITY_SETUP_INSTANCE_ID(v); TRANSFER_SHADOW_CASTER_NORMALOFFSET(r) return r; } float4 f(o i):SV_Target{ SHADOW_CASTER_FRAGMENT(i) }
      ENDCG }
  }
}
