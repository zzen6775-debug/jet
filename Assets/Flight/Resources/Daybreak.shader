Shader "Jet/Daybreak" {
 SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 V vert(float4 v:POSITION){V o;o.pos=UnityObjectToClipPos(v);o.ray=v.xyz;return o;}
 float hash(float2 p){float3 q=frac(p.xyx*float3(.1031,.11369,.13787));q+=dot(q,q.yzx+19.19);return frac((q.x+q.y)*q.z);}
 float noise(float2 p){
    float2 u=frac(p);p=floor(p);u=u*u*(3-2*u);
    return lerp(lerp(hash(p),hash(p+float2(1,0)),u.x),lerp(hash(p+float2(0,1)),hash(p+1),u.x),u.y);
 }
 float density(float2 p){return noise(p)*.56+noise(p*2.52+4)*.28+noise(p*5.2)*.12+noise(p*12.1)*.04;}
 float4 frag(V i):SV_Target {
    float3 d=normalize(i.ray);
    float3 s=normalize(float3(.65,.37,.66));
    float sun=saturate(dot(s,d));float h=max(0,d.y);
    float3 rim=float3(.56,.793,.876);
    float3 sky=lerp(rim,float3(.07,.415,.75),smoothstep(0,.38,h));
    sky=lerp(sky,float3(.017,.129,.48),smoothstep(.28,1,h));
    sky+=pow(sun,9)*float3(.57,.27,.11)+pow(sun,200)*.58;
    sky+=smoothstep(.998,.9986,sun)*float3(1.4,1.12,.78);
    float2 p=d.xz/(h+.048)*float2(1.22,2.15)+_WorldSpaceCameraPos.xz*.00032+float2(_Time.y*.012,0);
    p=floor(p*49)/49;
    float f=density(p);
    float offset=density(p+float2(.11,.065));
    float3 shade=lerp(float3(.365,.592,.776),float3(.758,.825,.914),step(.59,f));
    shade=lerp(shade,float3(1,.97,.895),step(offset-.017,f));
    shade+=pow(sun,12)*float3(.4,.19,.06);
    sky=lerp(sky,shade,smoothstep(.534,.544,f)*smoothstep(.008,.16,h)*.94);
    sky=lerp(sky,rim,smoothstep(.0,.064,-d.y));
    return float4(sky,1);
 }
 ENDCG
 }
 }
}
