Shader "Jet/OrbBeacon" {
 Properties {
    _Color ("Signal",Color)=(1,.64,.025,1)
    _Upgrade ("Upgrade",Float)=0
 }
 SubShader {
 Tags {"Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off ZTest LEqual Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _Color;
 float _Upgrade;
 struct OutData {float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float fade:TEXCOORD1;};
 OutData vert(float4 v:POSITION){
    OutData o;
    float3 basePos=unity_ObjectToWorld._m03_m13_m23;
    float3 eye=_WorldSpaceCameraPos-basePos;
    float dist=length(eye);
    float3 right=UNITY_MATRIX_V[0].xyz, up=UNITY_MATRIX_V[1].xyz;
    float3 side=length(eye.xz)>.01?normalize(float3(eye.z,0,-eye.x)):right;
    float3 p=basePos;
    if(v.z>.5){
        p.y+=390;
        float range=distance(p,_WorldSpaceCameraPos);
        p+=(right*v.x+up*v.y)*max(1.2,.017*range);
        o.fade=smoothstep(50,200,range);
    }else{
        p.y+=360*v.y;
        p+=side*v.x*max(.85,.025*dist);
        o.fade=lerp(.35,1,smoothstep(3,25,dist));
    }
    o.uv=v.xyz;
    o.pos=UnityWorldToClipPos(p);
    return o;
 }
 float4 frag(OutData i):SV_Target {
    float2 q=abs(i.uv.xy);
    float3 tint=_Color.rgb;
    if(i.uv.z>.5){
        float d=q.x+q.y;
        float aa=max(.015,fwidth(d)*.55);
        float3 badge=lerp(tint,float3(.075,.075,.14),smoothstep(.74-aa,.74+aa,d));
        float glyph=lerp(d-.34,max(min(q.x,q.y)-.105,max(q.x,q.y)-.42),_Upgrade);
        badge=lerp(badge,1,1-smoothstep(-aa,aa,glyph));
        return float4(badge,(1-smoothstep(1-aa,1+aa,d))*i.fade);
    }
    float x=q.x,y=q.y;
    float pulse=1-smoothstep(.01,.09,abs(frac(y*4-_Time.y*.65)-.5));
    float shaft=1-smoothstep(.105,.21,x);
    float aura=pow(saturate(1-x),2);
    float core=1-smoothstep(.018,.064,x);
    float3 col=lerp(tint,1,core*.8+pulse*.16);
    float opacity=saturate(.78*shaft+aura*(.32+.32*pulse));
    return float4(col,opacity*(1-smoothstep(.78,1,y))*i.fade);
 }
 ENDCG
 }
 }
}
