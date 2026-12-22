Shader "Genesis/Spores"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float _GenesisClock;
            struct Output { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; half blood:TEXCOORD1; };
            Output Vert(float3 p:POSITION,half4 color:COLOR)
            {
                Output o;
                o.clip=TransformObjectToHClip(p);
                o.blood=color.b;
                o.uv=color.xy*2-1;
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float radius=length(i.uv);
                if(i.blood>.5)
                {
                    half alpha=.72*(1-smoothstep(.04,1.,radius));
                    return half4(half3(.52,.004,.014)*alpha,alpha);
                }
                float core=1-smoothstep(.205,.26,radius);
                float halo=exp(-radius*4.8)*(.87+.18*sin(4*_GenesisClock));
                float shine=exp(-22*length(i.uv-float2(-.07,.09)));
                half3 color=core*half3(1,.7,.12)+halo*half3(1,.58,.045)+shine;
                #ifndef UNITY_COLORSPACE_GAMMA
                    color=SRGBToLinear(color);
                #endif
                return half4(color,0);
            }
            ENDHLSL
        }
    }
}
