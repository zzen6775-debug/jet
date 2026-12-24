Shader "Jet/Enamel" {
 Properties { _Color ("Paint", Color)=(1,1,1,1) _Tile ("Grain",Float)=.9 _Glossiness ("Gloss",Range(0,1))=.14 _Metallic ("Metallic",Range(0,1))=.03 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 #pragma multi_compile_instancing
 struct Input {float3 worldPos;};
 float4 _Color;half _Glossiness,_Metallic;float _Tile;
 float hash(float3 p){float3 q=frac(p*float3(.1031,.11369,.13787));q+=dot(q,q.yzx+19.19);return frac((q.x+q.y)*q.z);}
 void surf(Input i,inout SurfaceOutputStandard o){
    float3 p=i.worldPos*_Tile;
    float f=hash(floor(p))+hash(floor(p*.23))-.98;
    float fade=1-smoothstep(75,900,distance(i.worldPos,_WorldSpaceCameraPos));
    o.Albedo=_Color.rgb*(1+f*(.045+.136*fade));
    o.Metallic=_Metallic;o.Smoothness=_Glossiness;o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
