Shader "Fio/PsxDust" { // sujeira em pontos grandes
  Properties { _Color("Cor",Color)=(.5,.45,.38,.8) }
  SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
    Pass { Tags{"LightMode"="Always"} CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.5
      #include "Psx.cginc"
      fixed4 _Color; struct o{ float4 p:SV_POSITION; float3 q:TEXCOORD0; float3 s:TEXCOORD1; half3 l:TEXCOORD2; };
      float h(float2 p){ return frac(sin(dot(p,float2(12.98,78.23)))*43758.5); }
      float n(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y); }
      o v(appdata_base a){ o r; r.p=PsxPos(a.vertex.xyz); r.q=a.vertex.xyz; float3 w=mul(unity_ObjectToWorld,float4(a.vertex.xyz,1)).xyz; r.s=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz; r.l=PsxLuz(w,normalize(_WorldSpaceCameraPos-w)*.5+UnityObjectToWorldNormal(a.normal)*.5); return r; }
      half4 f(o i):SV_Target{ float2 q=(floor(i.q.xy*32)+.5)/32, w=q*14+i.s.xz*7; float k=n(w)*.6+n(w*3.1)*.4; return half4(_Color.rgb*(.7+.5*k)*i.l,_Color.a*step(.35,smoothstep(.5,.12,length(q)+(k-.5)*.35))*.85); }
      ENDCG } }
}
