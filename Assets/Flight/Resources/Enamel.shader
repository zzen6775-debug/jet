Shader "Jet/Enamel" {
 Properties {
    _Color ("Paint", Color)=(1,1,1,1)
    _Tile ("Grain Scale",Float)=.9
    _Glossiness ("Gloss",Range(0,1))=.28
    _Metallic ("Metallic",Range(0,1))=.12
    _RimColor ("Sky Rim Tint", Color)=(.42,.74,1,1)
    _RimStrength ("Sky Rim Strength", Range(0,.5))=.10
    [HDR]_EmissionColor ("Emission", Color)=(0,0,0,1)
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 #pragma multi_compile_instancing
 struct Input { float3 worldPos; float3 worldNormal; float3 viewDir; };
 float4 _Color,_RimColor,_EmissionColor;
 half _Glossiness,_Metallic;
 float _Tile,_RimStrength;
 float hash(float3 p){ float3 q=frac(p*float3(.1031,.11369,.13787)); q+=dot(q,q.yzx+19.19); return frac((q.x+q.y)*q.z); }
 void surf(Input i,inout SurfaceOutputStandard o){
    float3 p=i.worldPos*_Tile;
    float grain=hash(floor(p))+hash(floor(p*.23))-0.98;
    float mottle=hash(floor(p*.067)+float3(3.1,7.7,1.3))-.5;
    float fleck=hash(floor(p*3.71)+float3(5.2,1.9,8.6))-.5;
    float fade=1-smoothstep(75,900,distance(i.worldPos,_WorldSpaceCameraPos));
    float v=1+grain*(.018+.052*fade)+mottle*.052+fleck*.020*fade;
    float3 n=normalize(i.worldNormal),vd=normalize(i.viewDir);
    float rim=pow(1-saturate(dot(n,vd)),3);
    o.Albedo=_Color.rgb*v+_RimColor.rgb*rim*.035;
    o.Metallic=_Metallic;o.Smoothness=_Glossiness;o.Alpha=1;
    o.Emission=_RimColor.rgb*rim*_RimStrength+_EmissionColor.rgb;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
