Shader "Jet/Daybreak" {
 Properties {
  _Phase ("Time Phase 0=Day 1=Dusk 2=Night", Float)=1
  _SunDir ("Sun or Moon Direction", Vector)=(.62,.155,.72,0)
 }
 SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Phase;
 float4 _SunDir;
 struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 V vert(float4 v:POSITION){ V o; o.pos=UnityObjectToClipPos(v); o.ray=v.xyz; return o; }
 float hash(float2 p){ float3 q=frac(p.xyx*float3(.1031,.11369,.13787)); q+=dot(q,q.yzx+19.19); return frac((q.x+q.y)*q.z); }
 float noise(float2 p){
    float2 i=floor(p),u=frac(p); u=u*u*(3-2*u);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
 }
 float fbm(float2 p){
    float v=0,a=.52;
    for(int n=0;n<5;n++){ v+=a*noise(p); p=p*2.03+float2(17.3,9.1); a*=.49; }
    return v;
 }
 float4 frag(V i):SV_Target {
    float phase=_Phase;
    float3 d=normalize(i.ray);
    float3 sunDir=normalize(_SunDir.xyz);
    float sun=saturate(dot(sunDir,d));
    float h=max(d.y,0);
    float side=saturate(dot(normalize(float3(d.x,0,d.z)+float3(.0001,0,0)),normalize(float3(sunDir.x,0,sunDir.z)))*.5+.5);
    float3 horizon,sky,shadow,lit,wispColor;
    float wispOpacity,hazeAmt,cloudAmount;
    if(phase<.5){
        // Clean, bright archipelago daylight: azure zenith, pale horizon, white cumulus.
        horizon=lerp(float3(.50,.72,.89),float3(.86,.92,.95),smoothstep(.1,.94,side));
        sky=lerp(horizon,float3(.18,.53,.90),smoothstep(0,.20,h));
        sky=lerp(sky,float3(.060,.29,.70),smoothstep(.13,.6,h));
        sky=lerp(sky,float3(.030,.19,.58),smoothstep(.55,1,h));
        sky+=float3(1,.94,.76)*pow(sun,9.0)*.10;
        sky+=float3(1,.96,.84)*pow(sun,48.0)*.20;
        sky+=float3(4.6,4.0,3.2)*smoothstep(.99955,.99985,sun);
        shadow=lerp(float3(.40,.52,.68),float3(.58,.65,.75),side);
        lit=lerp(float3(.92,.96,1),float3(1.04,.98,.90),smoothstep(.22,.9,side));
        wispColor=float3(.96,.99,1);wispOpacity=.28;hazeAmt=.21;cloudAmount=.82;
    }else if(phase<1.5){
        // Golden hour: warm peach horizon, deep blue zenith, slate-and-gold clouds.
        horizon=lerp(float3(.42,.60,.73),float3(1.02,.61,.35),smoothstep(.1,.94,side));
        sky=lerp(horizon,float3(.20,.46,.76),smoothstep(0,.19,h));
        sky=lerp(sky,float3(.055,.22,.55),smoothstep(.13,.6,h));
        sky=lerp(sky,float3(.022,.095,.31),smoothstep(.55,1,h));
        sky+=float3(1.0,.39,.10)*pow(sun,8.0)*.28;
        sky+=float3(1.0,.65,.28)*pow(sun,36.0)*.34;
        // The sun disc is deliberately HDR; the camera grade adds a broad halation.
        sky+=float3(4.8,2.2,.8)*smoothstep(.9993,.99985,sun);
        shadow=lerp(float3(.15,.24,.42),float3(.34,.28,.39),side);
        lit=lerp(float3(.92,.96,1.0),float3(1.46,.86,.56),smoothstep(.22,.9,side));
        wispColor=float3(1.08,.93,.80);wispOpacity=.42;hazeAmt=.54;cloudAmount=1.0;
    }else{
        // Blue-hour night: dim indigo horizon, starlight and a cold luminous moon.
        horizon=lerp(float3(.040,.078,.155),float3(.075,.11,.21),smoothstep(.1,.94,side));
        sky=lerp(horizon,float3(.022,.050,.125),smoothstep(0,.20,h));
        sky=lerp(sky,float3(.011,.027,.082),smoothstep(.13,.6,h));
        sky=lerp(sky,float3(.003,.009,.032),smoothstep(.55,1,h));
        sky+=float3(.20,.31,.56)*pow(sun,10.0)*.22;
        sky+=float3(.46,.58,.88)*pow(sun,64.0)*.22;
        sky+=float3(1.6,1.8,2.3)*smoothstep(.99955,.99988,sun);
        float2 sph=float2(atan2(d.x,d.z),asin(clamp(d.y,-1.0,1.0)));
        float2 sp=sph*float2(72.0,96.0);
        float2 sc=floor(sp);float2 sf=frac(sp)-.5;
        float sh=hash(sc);
        float star=smoothstep(.988,.999,sh)*smoothstep(.21,.025,length(sf));
        sky+=float3(.68,.80,1.0)*star*(.55+1.0*sh)*smoothstep(.02,.2,h);
        shadow=lerp(float3(.016,.027,.055),float3(.034,.045,.076),side);
        lit=lerp(float3(.095,.145,.245),float3(.18,.22,.32),smoothstep(.22,.9,side));
        wispColor=float3(.20,.29,.47);wispOpacity=.18;hazeAmt=.42;cloudAmount=.90;
    }
    // Painterly cumulus deck: slow drift, warm sun-lit crowns and cool slate shadows.
    float2 uv=d.xz/(h+.17);
    float2 wind=float2(_Time.y*.006,-_Time.y*.0035);
    float2 cp=uv*float2(.68,1.18)+wind;
    float n=fbm(cp*1.15+float2(1.7,4.2))*.70+fbm(cp*2.7-float2(3.1,1.1))*.30;
    float cover=smoothstep(.49,.635,n)*smoothstep(.003,.07,h)*cloudAmount;
    float crown=fbm(cp*1.5+float2(.9,3.7)+sunDir.xz*.32);
    float shade=fbm(cp*2.2+float2(-2.3,1.4));
    float lightMix=smoothstep(.34,.66,crown*.82+shade*.32+.05*side);
    float3 cloud=lerp(shadow,lit,lightMix);
    if(phase<.5) cloud+=float3(1,.9,.72)*pow(sun,5.0)*(.06+.12*lightMix);
    else if(phase<1.5) cloud+=float3(.75,.31,.10)*pow(sun,5.0)*(.16+.28*lightMix);
    else cloud+=float3(.24,.37,.68)*pow(sun,6.0)*(.08+.16*lightMix);
    sky=lerp(sky,cloud,cover*.94);
    // Thin high-altitude streaks break up the large soft shapes.
    float wisps=fbm(float2(cp.x*1.75+cp.y*.55,cp.y*6.3-cp.x*.35)+float2(2.1,.4));
    float wispMask=smoothstep(.53,.75,wisps)*smoothstep(.02,.22,h)*(1-cover*.72);
    sky=lerp(sky,wispColor,wispMask*wispOpacity);
    // Warm horizon haze and an upward scattering bloom near the sun.
    float haze=1-smoothstep(.0,.115,h);
    float hazeGain=phase<.5?1.04:phase<1.5?1.10:1.0;
    sky=lerp(sky,horizon*hazeGain,haze*hazeAmt);
    if(phase<.5) sky+=float3(1,.92,.74)*pow(sun,4.0)*.05*(1-smoothstep(.0,.42,h));
    else if(phase<1.5) sky+=float3(1.0,.45,.16)*pow(sun,4.0)*.12*(1-smoothstep(.0,.42,h));
    else sky+=float3(.20,.32,.62)*pow(sun,4.0)*.07*(1-smoothstep(.0,.42,h));
    return float4(max(sky,0),1);
 }
 ENDCG
 }
 }
}
