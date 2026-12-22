Shader "Genesis/Field"
{
    Properties { _Water ("Stream", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Water;
            CBUFFER_END
            float _GenesisDay, _GenesisTime;
            float4 _GenesisSky;
            struct Vertex
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            };
            struct Varying
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : TEXCOORD2;
            };
            Varying Vert(Vertex v)
            {
                Varying o;
                o.world=TransformObjectToWorld(v.pos);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.color=v.color.rgb;
                return o;
            }
            half4 Frag(Varying i) : SV_Target
            {
                half3 n=SafeNormalize(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                Light source=GetMainLight(shadowCoord);
                half light=saturate(dot(n,source.direction))*source.shadowAttenuation;
                half3 ambient=lerp(half3(.12,.17,.32),half3(.49,.53,.55),_GenesisDay);
                half rim=pow(1-saturate(dot(view,n)),4)*saturate(n.y+.55);
                half3 color=i.color*(ambient + source.color*.72*light);
                color+=rim*.12*_GenesisDay;
                if (_Water>.5)
                {
                    float2 uv=i.world.xz;
                    float wave=sin(5*uv.x+2*cos(7*uv.y+_GenesisTime))+cos(17*uv.y+sin(9*uv.x)+_GenesisTime);
                    color+=(.04*wave+.45*smoothstep(1.67,2,wave))*(.18+.82*_GenesisDay);
                }
                float d=distance(i.world,GetCameraPositionWS())*.023;
                return half4(lerp(_GenesisSky.rgb,color,exp(-d*d)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float3 pos:POSITION, float3 normal:NORMAL) : SV_POSITION
            {
                float3 p=TransformObjectToWorld(pos);
                float3 n=TransformObjectToWorldNormal(normal);
                return TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
