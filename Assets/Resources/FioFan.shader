Shader "Fio/Fan" { // ventoinha do rack: pás girando atrás da grade
  Properties { _MainTex("",2D)="white"{} _Color("Cor",Color)=(1,1,1,1) _Spin("Giro",Float)=0 }
  SubShader { Tags{"RenderType"="Opaque"} LOD 200
    CGPROGRAM
    #pragma surface surf Standard
    #pragma target 3.0
    struct Input { float2 uv_MainTex; }; sampler2D _MainTex; fixed4 _Color; float _Spin;
    void surf(Input i, inout SurfaceOutputStandard o){
      float2 q=i.uv_MainTex*2-1; float r=length(q); clip(1-r); float a=atan2(q.y,q.x), w=fwidth(r)+.001;
      float s=frac((a+_Time.y*_Spin+r*1.1)/6.28318*7), bl=smoothstep(0,.12,s)*(1-smoothstep(.62,.74,s))*step(.3,r)*step(r,.93);
      float3 c=lerp(float3(.006,.006,.007),lerp(.035,.11,s).xxx,bl); float me=0, gl=.45;
      float hub=1-smoothstep(.29,.29+w,r); c=lerp(c,lerp(float3(.05,.05,.055),_Color.rgb*.35,step(r,.17)),hub);
      float gr=(1-smoothstep(.05,.05+w*5,abs(frac(r*4.5)-.5)))*step(.3,r); float sp=1-smoothstep(.018,.018+w,min(abs(q.x+q.y),abs(q.x-q.y))*.7071); gr=max(gr,sp*step(.3,r)); gr*=saturate(1.3-w*9);
      c=lerp(c,float3(.1,.103,.107),gr); me=gr*.8; gl=lerp(gl,.5,gr); o.Albedo=c; o.Metallic=me; o.Smoothness=gl; }
    ENDCG }
  FallBack "Diffuse"
}
