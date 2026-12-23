Shader "Fio/PsxNormal" { // o mesmo boneco quando o estilo PS1 esta desligado: textura simples, luz comum do jogo
  Properties { _PsxTex("Textura",2D)="white"{} [Enum(Off,0,Back,2)] _Lado("Lado",Float)=2 }
  SubShader { Tags{"RenderType"="Opaque"} Cull [_Lado]
    CGPROGRAM
    #pragma surface s Lambert fullforwardshadows addshadow
    #pragma target 3.0
    sampler2D _PsxTex; struct Input{ float2 uv_PsxTex; };
    void s(Input i, inout SurfaceOutput o){ half3 t=tex2Dgrad(_PsxTex,i.uv_PsxTex,ddx(i.uv_PsxTex)*.6,ddy(i.uv_PsxTex)*.6).rgb; o.Albedo=t; o.Emission=t*.06; }
    ENDCG
  }
}
