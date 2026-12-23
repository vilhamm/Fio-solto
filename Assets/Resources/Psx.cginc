// Estilo PlayStation 1: parte comum dos shaders (pipeline embutido).
#ifndef FIO_PSX
#define FIO_PSX
#include "UnityCG.cginc"
#define PSX_LUZES 24
float4 _PsxA;    // x tremor, y distorcao, z luz por vertice, w brilho geral
float4 _PsxRes;  // largura e altura da imagem pequena
float4 _PsxFog;  // comeco, fim, forca, 1 quando o estilo esta ligado
half _PsxPiso; half4 _PsxFogCor, _PsxAmb; // cor da neblina; luz minima (rgb)
float4 _PLPos[PSX_LUZES], _PLCol[PSX_LUZES], _PLDir[PSX_LUZES]; float _PLN;

/// Vertice preso na grade de pixels da imagem pequena: e isso que faz tudo tremer ao mover.
float4 PsxPos(float3 local){
  float4 p=UnityObjectToClipPos(float4(local,1)); if(_PsxA.x<.001||p.w<.12) return p;
  float2 g=_PsxRes.xy*.5/max(1,_PsxA.x), n=p.xy/p.w; p.xy=lerp(n,floor(n*g+.5)/g,saturate(_PsxA.x))*p.w; return p;
}
/// Peso que desfaz a correcao de perspectiva: a textura entorta como no PS1.
float PsxK(float4 clip){ return max(clip.w,.25); }
float3 PsxLuz(float3 w, float3 n){
  float3 c=_PsxAmb.rgb*(.8+.35*n.y); int q=(int)_PLN;
  for(int i=0;i<q;i++){ float3 d=_PLPos[i].xyz-w; float r=dot(d,d)*_PLPos[i].w; if(r>=1) continue; float len=sqrt(dot(d,d))+1e-4; d/=len;
    float a=1/(1+9*r)*(1-r)*(1-r), s=saturate((dot(-d,_PLDir[i].xyz)-_PLCol[i].w)*_PLDir[i].w); c+=_PLCol[i].rgb*(a*s*saturate(dot(n,d)*.85+.15)); }
  return c;
}
float PsxNevoa(float z){ return _PsxFog.w*_PsxFog.z*smoothstep(_PsxFog.x,_PsxFog.y,z); }
#endif
