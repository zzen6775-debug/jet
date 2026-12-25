Shader "Jet/Tide" {
 Properties {
  _Phase ("Time Phase 0=Day 1=Dusk 2=Night", Float)=1
  _SunDir ("Sun or Moon Reflection Direction", Vector)=(.65,.37,.66,0)
 }
 SubShader {Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 float _Phase;
 float4 _SunDir;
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
    float phase=_Phase;
    float3 deep,mid,shallow,reflectTint,glintTint,foam;
    float glintAmt,foamAmt,lightPow;
    if(phase<.5){
        deep=float3(.004,.11,.255);mid=float3(.004,.38,.62);shallow=float3(.085,.70,.68);
        reflectTint=float3(.60,.82,.96);glintTint=float3(1,.94,.78);glintAmt=1.04;foamAmt=.62;lightPow=17;
        foam=float3(.88,1,.97);
    }else if(phase<1.5){
        deep=float3(.007,.072,.205);mid=float3(.003,.305,.435);shallow=float3(.085,.595,.505);
        reflectTint=float3(.40,.60,.74);glintTint=float3(1.0,.83,.60);glintAmt=1.12;foamAmt=.67;lightPow=13;
        foam=float3(.83,1,.94);
    }else{
        deep=float3(.0015,.012,.045);mid=float3(.004,.055,.15);shallow=float3(.02,.14,.19);
        reflectTint=float3(.11,.22,.40);glintTint=float3(.55,.72,1.0);glintAmt=.38;foamAmt=.38;lightPow=22;
        foam=float3(.28,.42,.58);
    }
    float3 c=lerp(deep,mid,1-smoothstep(-30,510,d));
    c=lerp(c,shallow,1-smoothstep(0,132,d));
    c+=float3(.006,.013,.015)*floor(v*1.32)*(.18+.82*fade)+float3(.004,.026,.044)*sw;
    float fres=pow(saturate(1-view.y),6);
    c=lerp(c,reflectTint,fres*.85);
    float light=pow(saturate(dot(reflect(-view,float3(0,1,0)),normalize(_SunDir.xyz))),lightPow);
    float flecks=hash(floor(i.world.xz*float2(.22,.75)+float2(t*.25,t)));
    float glint=smoothstep(1.62,2.2,v+.5*flecks)*(.28+light)*fade;
    c+=glintTint*(glint+light*(.06+.8*step(.86,flecks)*fade))*glintAmt;
    float wave=smoothstep(.76,.95,sin(d*.206+t*1.66+v*.42))*(1-smoothstep(0,61,abs(d-18)));
    c=lerp(c,foam,wave*foamAmt);
    float4 col=float4(c,1);UNITY_APPLY_FOG(i.fogCoord,col);return col;
 }
 ENDCG
 }
 }
}
