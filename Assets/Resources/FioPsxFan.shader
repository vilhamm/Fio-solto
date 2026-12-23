Shader "Fio/PsxFan" { // ventoinha em 32x32 pontos
  Properties { _Color("Cor",Color)=(1,1,1,1) _Spin("Giro",Float)=0 }
  SubShader { Tags{"RenderType"="Opaque"} Pass { Tags{"LightMode"="Always"} CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.5
      #include "Psx.cginc"
      fixed4 _Color; float _Spin; struct o{ float4 p:SV_POSITION; float4 uv:TEXCOORD0; float k:TEXCOORD1; half3 l:TEXCOORD2; float z:TEXCOORD3; };
      o v(appdata_base a){ o r; r.p=PsxPos(a.vertex.xyz); r.k=PsxK(r.p); r.uv=float4(a.texcoord.xy,a.texcoord.xy*r.k); float3 w=mul(unity_ObjectToWorld,float4(a.vertex.xyz,1)).xyz; r.l=PsxLuz(w,UnityObjectToWorldNormal(a.normal)); r.z=-mul(UNITY_MATRIX_V,float4(w,1)).z; return r; }
      half4 f(o i):SV_Target{ float2 q=lerp(i.uv.xy,i.uv.zw/i.k,_PsxA.y); q=(floor(q*32)+.5)/16-1; float r=length(q); clip(1-r); float a=atan2(q.y,q.x), s=frac((a+floor(_Time.y*15)/15*_Spin+r*1.1)/6.28318*7);
        float3 c=(s<.62&&r>.3&&r<.93)?.06+.08*s:.008; if(r<.3) c=r<.17?_Color.rgb*.35:.05; return half4(c*i.l*1.6,1/max(i.z,.02)); }
      ENDCG } }
}
