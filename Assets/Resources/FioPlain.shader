Shader "Fio/Plain" {
  Properties { _Color("Cor",Color)=(1,1,1,1) _Glow("Brilho",Color)=(0,0,0,0) _Gloss("Liso",Range(0,1))=0.2 _Metal("Metal",Range(0,1))=0 }
  SubShader { Tags{"RenderType"="Opaque"}
    CGPROGRAM
    #pragma surface surf Standard fullforwardshadows
    #pragma target 3.0
    #pragma multi_compile_instancing
    struct Input { float3 worldPos; };
    fixed4 _Color; half4 _Glow; half _Gloss,_Metal;
    void surf(Input i, inout SurfaceOutputStandard o){ o.Albedo=_Color.rgb; o.Emission=_Glow.rgb; o.Smoothness=_Gloss; o.Metallic=_Metal; }
    ENDCG }
  FallBack "Diffuse"
}
