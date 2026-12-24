Shader "Hidden/Jet/SpeedBlur"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Amount;
            half4 frag(v2f_img i) : SV_Target
            {
                float2 d=i.uv-0.5;
                // Keep the aircraft and gun sight readable. Concentrate streaks on the sides.
                float edge=smoothstep(.255,.535,length(d*float2(1.1,.85)));
                float cockpit=length(float2(d.x/.224,(abs(d.y)-.275)/.161));
                edge*=smoothstep(.74,1.16,cockpit);
                float2 stepUV=d*(edge*_Amount/19.0);
                half4 sum=0;
                [unroll] for(int n=0;n<20;n++)
                    sum+=tex2D(_MainTex,i.uv-stepUV*n);
                return sum/20.0;
            }
            ENDCG
        }
    }
}
