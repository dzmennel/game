Shader "Genesis/Anatomy"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        Pass
        {
            ZTest Always
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Output { float4 clip : SV_POSITION; half4 color : COLOR; };
            Output Vert(float3 p:POSITION,half4 color:COLOR)
            {
                Output o;
                o.clip=TransformObjectToHClip(p);
                o.color=color;
                return o;
            }
            half4 Frag(Output v) : SV_Target { return v.color; }
            ENDHLSL
        }
    }
}
