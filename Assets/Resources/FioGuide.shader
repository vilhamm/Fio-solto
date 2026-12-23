Shader "Fio/Guide" { // guias de montagem: holograma e setas que aparecem em cima de tudo
  Properties { _Color("Cor",Color)=(1,1,1,1) _Holo("Holograma",Float)=0 _ZT("Teste",Float)=8 }
  SubShader { Tags{"Queue"="Transparent+20" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB ZWrite Off Cull Off ZTest [_ZT]
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma target 3.0
      #include "UnityCG.cginc"
      half4 _Color; float _Holo;
      struct o{ float4 p:SV_POSITION; float3 n:TEXCOORD0; float3 w:TEXCOORD1; };
      o v(appdata_base a){ o r; r.p=UnityObjectToClipPos(a.vertex); r.n=UnityObjectToWorldNormal(a.normal); r.w=mul(unity_ObjectToWorld,a.vertex).xyz; return r; }
      half4 f(o i):SV_Target{
        if(_Holo<.5) return _Color;
        float3 vd=normalize(_WorldSpaceCameraPos-i.w), n=normalize(i.n); float e=1-abs(dot(n,vd)); float s=.55+.45*saturate(n.y*.6+.5); float ln=.82+.18*step(.5,frac(i.w.y*14-_Time.y*.7));
        return half4(_Color.rgb*(s+e*1.4)*ln,saturate(.5+e*.5)); }
      ENDCG } }
}
