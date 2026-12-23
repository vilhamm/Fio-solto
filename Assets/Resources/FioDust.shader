Shader "Fio/Dust" {
  Properties { _Color("Cor",Color)=(.5,.45,.38,.8) _Gloss("Liso",Range(0,1))=0 }
  SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Offset -1,-1
    CGPROGRAM
    #pragma surface surf Standard alpha:fade
    #pragma target 3.0
    struct Input { float3 worldPos; };
    fixed4 _Color; half _Gloss;
    float h(float2 p){ return frac(sin(dot(p,float2(12.98,78.23)))*43758.5); }
    float n(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y); }
    void surf(Input i, inout SurfaceOutputStandard o){
      float3 l=mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
      float2 w=i.worldPos.xz*7+i.worldPos.y*9;
      float k=n(w)*.6+n(w*3.1)*.4;
      o.Albedo=_Color.rgb*(.7+.5*k);
      o.Smoothness=_Gloss; o.Alpha=_Color.a*smoothstep(.5,.12,length(l.xy)+(k-.5)*.35);
    }
    ENDCG }
}
