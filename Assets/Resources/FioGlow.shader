Shader "Fio/Glow" { // luz somada: feixes, setas, jato
  Properties { _Color("Cor",Color)=(1,1,1,1) _Mode("Modo",Float)=0 }
  SubShader { Tags{"Queue"="Transparent+10" "RenderType"="Transparent"} Blend One One ColorMask RGB ZWrite Off Cull Off
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.0
      #include "UnityCG.cginc"
      half4 _Color; float _Mode;
      struct o{ float4 p:SV_POSITION; float3 l:TEXCOORD0; float3 n:TEXCOORD1; float3 w:TEXCOORD2; };
      o v(appdata_base a){ o r; r.p=UnityObjectToClipPos(a.vertex); r.l=a.vertex.xyz; r.n=UnityObjectToWorldNormal(a.normal); r.w=mul(unity_ObjectToWorld,a.vertex).xyz; return r; }
      half4 f(o i):SV_Target{
        float3 vd=normalize(_WorldSpaceCameraPos-i.w); float k=1;
        if(_Mode>.5){ float e=abs(dot(normalize(i.n),vd)); k=e*e*pow(saturate(1+i.l.y),1.6)*saturate(distance(_WorldSpaceCameraPos,i.w)*.35-.2); }
        return half4(_Color.rgb*k,1); }
      ENDCG } }
}
