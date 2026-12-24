Shader "Jet/Plume" {
 Properties { _Color ("Colour",Color)=(1,.36,.055,.5) }
 SubShader {
 Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Blend SrcAlpha One ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 v2f vert(appdata_base v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2-1;return o;
 }
 float4 _Color;
 float4 frag(v2f i):SV_Target {
    float r=dot(i.uv,i.uv);
    float f=pow(saturate(1-r),4)*.32+pow(saturate(1-r*3),5)*.68;
    return float4(_Color.rgb,_Color.a*f*(.94+.06*sin(_Time.y*43)));
 }
 ENDCG
 }
 }
}
