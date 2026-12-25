Shader "Jet/Glass" {
 Properties {
    _Color ("Tint", Color)=(.055,.15,.23,1)
    _SkyColor ("Sky Reflection", Color)=(.48,.73,.95,1)
    _Smoothness ("Smoothness", Range(0,1))=.94
    _Metallic ("Metallic", Range(0,1))=.72
    _Fresnel ("Fresnel Power", Float)=2.6
    _Strength ("Fresnel Strength", Range(0,2))=.7
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 struct Input { float3 worldNormal; float3 viewDir; };
 float4 _Color,_SkyColor; half _Smoothness,_Metallic; float _Fresnel,_Strength;
 void surf(Input i,inout SurfaceOutputStandard o){
    float3 n=normalize(i.worldNormal),v=normalize(i.viewDir);
    float rim=pow(1-saturate(dot(n,v)),_Fresnel);
    float sun=saturate(dot(n,normalize(float3(.65,.31,.66))))*.5+.5;
    o.Albedo=_Color.rgb*(.72+.28*rim);
    o.Metallic=_Metallic;o.Smoothness=_Smoothness;o.Alpha=1;
    o.Emission=_SkyColor.rgb*(rim*_Strength*.7+.07)*sun+_Color.rgb*.15;
 }
 ENDCG
 }
}
