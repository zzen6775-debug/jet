Shader "Jet/Tide" {
 SubShader {Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0; UNITY_FOG_COORDS(1)};
 V vert(float4 p:POSITION){
    V o;o.world=mul(unity_ObjectToWorld,p).xyz;
    o.world.y+=.25*sin(o.world.z*.024+_Time.y)+.13*cos(o.world.x*.03+o.world.z*.022-_Time.y);
    o.pos=mul(UNITY_MATRIX_VP,float4(o.world,1));UNITY_TRANSFER_FOG(o,o.pos);return o;
 }
 float rim(float2 p,float2 r){float2 q=abs(p/r);return (pow(dot(q*q,q*q),.25)-1)*min(r.x,r.y);}
 float hash(float2 p){float3 q=frac(p.xyx*float3(.1031,.11369,.13787));q+=dot(q,q.yzx+19.19);return frac((q.x+q.y)*q.z);}
 float4 frag(V i):SV_Target{
    float t=_Time.y;
    float3 view=normalize(_WorldSpaceCameraPos-i.world);
    float range=distance(_WorldSpaceCameraPos,i.world);
    float2 base=floor(i.world.xz*.8)*1.25;
    float2 a=abs(base-float2(0,7000));
    float d=min(rim(a-float2(0,7000),float2(765,1590)),rim(a-float2(1190,2920),float2(335,755)));
    d=min(d,rim(float2(abs(a.x-2200)-1100,a.y),float2(275,472)));
    float2 p=base+float2(19*sin(base.y*.012)+9*cos(base.x*.023+base.y*.011),10*sin(base.x*.02+base.y*.017)+23*sin(base.x*.005-base.y*.012));
    float v=sin(p.x*.039+p.y*.1+t*1.22)+.76*cos(p.x*.013-p.y*.19-t*1.7)+.3*sin(p.y*.72+p.x*.29-t*2);
    float sw=sin(p.x*.003+p.y*.01+t*.15)*cos(p.y*.018+p.x*.005);
    d+=sw*24+v*4;
    float fade=1-smoothstep(650,3200,range);
    float3 c=lerp(float3(.009,.118,.276),float3(.004,.46,.57),1-smoothstep(-30,510,d));
    c=lerp(c,float3(.125,.733,.61),1-smoothstep(0,132,d));
    c+=float3(.006,.013,.015)*floor(v*1.32)*(.18+.82*fade)+float3(.004,.026,.044)*sw;
    float fres=pow(saturate(1-view.y),6);
    c=lerp(c,float3(.34,.656,.849),fres*.85);
    float light=pow(saturate(dot(reflect(-view,float3(0,1,0)),normalize(float3(.65,.37,.66)))),13);
    float flecks=hash(floor(i.world.xz*float2(.22,.75)+float2(t*.25,t)));
    float glint=smoothstep(1.62,2.2,v+.5*flecks)*(.28+light)*fade;
    c+=float3(.85,.91,.93)*(glint+light*(.06+.8*step(.86,flecks)*fade));
    float wave=smoothstep(.76,.95,sin(d*.206+t*1.66+v*.42))*(1-smoothstep(0,61,abs(d-18)));
    c=lerp(c,float3(.83,1,.94),wave*.67);
    float4 col=float4(c,1);UNITY_APPLY_FOG(i.fogCoord,col);return col;
 }
 ENDCG
 }
 }
}
