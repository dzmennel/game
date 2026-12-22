Shader "Genesis/Field"
{
    Properties
    {
        _Water ("Stream", Float) = 0
        _Scenery ("Fade in foreground", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../Hide.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Water, _Scenery;
            CBUFFER_END
            float _GenesisDay, _GenesisTime;
            float4 _GenesisSky, _PlayerFocus;
            struct Vertex
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float4 markings : TEXCOORD0;
            };
            struct Varying
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : TEXCOORD2;
                float4 markings : TEXCOORD3;
            };
            Varying Vert(Vertex v)
            {
                Varying o;
                o.world=TransformObjectToWorld(v.pos);
                if(v.markings.w==0 && v.markings.x>0)
                {
                    float wind=sin(o.world.x*1.84+o.world.z*1.17+_GenesisTime*2.12);
                    o.world.x+=v.markings.x*(.19*wind+.11*sin(_GenesisTime*3.1+o.world.z*3.7));
                }
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.color=v.color.rgb;
                o.markings=v.markings;
                return o;
            }
            half4 Frag(Varying i) : SV_Target
            {
                if(_Scenery>.5)
                {
                    float3 ray=SafeNormalize(GetCameraPositionWS()-_PlayerFocus.xyz);
                    float3 offset=(i.world-_PlayerFocus.xyz)/max(.01,_PlayerFocus.w);
                    float depth=dot(offset,ray);
                    float lateral=length(offset-depth*ray);
                    float fade=smoothstep(1.05,2.1,depth)*(1-smoothstep(2.1,3.55,lateral));
                    float hatch=frac(52.982*frac(dot(floor(i.clip.xy),float2(.06711,.005837))));
                    clip(hatch-fade);
                }
                float3 n=SafeNormalize(i.normal);
                float3 pigment=i.color;
                float gloss=1.0;
                bool skin=i.markings.w>.5;
                if(skin) shadeHide(i.markings,i.world,n,pigment,gloss);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                Light source=GetMainLight(shadowCoord);
                half light=saturate(dot(n,source.direction))*source.shadowAttenuation;
                half3 ambient=lerp(half3(.12,.17,.32),half3(.49,.53,.55),_GenesisDay);
                half rim=pow(1-saturate(dot(view,n)),4)*saturate(n.y+.55);
                half3 color=pigment*(ambient + source.color*.72*light);
                if(skin)
                {
                    half highlight=pow(saturate(dot(n,SafeNormalize(source.direction+view))),28);
                    color+=highlight*gloss*.34*source.color*source.shadowAttenuation;
                    color+=rim*half3(.09,.17,.22)+pigment*.14;
                }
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
