Shader "Jet/Lagoon" {
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION; float3 w:TEXCOORD0; UNITY_FOG_COORDS(1)};
 #pragma multi_compile_fog
 V vert(float4 p:POSITION){
    V o; o.w=mul(unity_ObjectToWorld,p).xyz;
    o.w.y+=.38*sin(o.w.z*.074+_Time.y*1.35)+.18*cos(o.w.x*.17+o.w.z*.11-_Time.y);
    o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));UNITY_TRANSFER_FOG(o,o.pos);return o;
 }
 float rim(float2 p,float2 r){float2 q=abs(p/r);return (pow(dot(q*q,q*q),.25)-1)*min(r.x,r.y);}
 fixed4 frag(V i):SV_Target{
    float2 p=floor(i.w.xz*.55)*1.81818;float t=_Time.y;
    float2 a=abs(p-float2(0,7000));
    float d=min(rim(a-float2(0,7000),float2(760,1600)),rim(a-float2(1190,2920),float2(335,755)));
    d=min(d,rim(float2(abs(a.x-2200)-1100,a.y),float2(272,465)));
    float2 base=p;
    p+=float2(9*sin(p.y*.019)+15*cos(p.x*.011+p.y*.005),6*sin(p.x*.023+p.y*.013)+4*cos(p.x*.041)+22*sin(p.x*.005-p.y*.009));
    float fade=1-smoothstep(400,2800,distance(_WorldSpaceCameraPos.xz,base));
    float v=sin(p.x*.039+p.y*.103+t*1.22)+.7*cos(p.x*.013-p.y*.2-t*1.7)+.34*sin(p.y*.81+p.x*.29-t*2);
    float w=sin(p.x*.003+p.y*.01+t*.18)*cos(p.y*.018+p.x*.005);
    float3 c=lerp(float3(.012,.155,.31),float3(.013,.52,.6),saturate(1-d/360+w*.13));
    c=lerp(c,float3(.12,.76,.65),saturate(1-d/81+v*.09));
    c+=float3(.01,.014,.017)*floor(v*1.45)*(.2+.8*fade)+float3(.004,.033,.044)*w;
    float glint=step(1.83,v)*(.3+.19*sin(p.y*.01))*fade;
    c+=float3(.6,.85,.97)*glint;
    c+=.17*step(.86,sin(d*.21+t*1.9+v*.65))*saturate(1-abs(d-18)/53);
    fixed4 col=fixed4(c,1);UNITY_APPLY_FOG(i.fogCoord,col);return col;
 }
 ENDCG
 }
 }
}

