Shader "Genesis/Cell"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Hide.hlsl"
            struct Output { float4 clip:SV_POSITION; half3 normal:TEXCOORD0; half3 color:COLOR; float4 markings:TEXCOORD1; float3 world:TEXCOORD2; };
            Output Vert(float3 p:POSITION,half3 n:NORMAL,half4 color:COLOR,float4 markings:TEXCOORD0)
            {
                Output o;
                o.clip=TransformObjectToHClip(p);
                o.normal=TransformObjectToWorldNormal(n);
                o.color=color.rgb;
                o.markings=markings;
                o.world=TransformObjectToWorld(p);
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float3 n=SafeNormalize(i.normal);
                half3 key=normalize(half3(3,5,5));
                half3 bounce=normalize(half3(-4,2,-3));
                float3 pigment=i.color;
                #if UNITY_COLORSPACE_GAMMA
                    pigment=SRGBToLinear(pigment);
                #endif
                float gloss=1.0;
                shadeHide(i.markings,i.world,n,pigment,gloss);
                half3 ambient=lerp(half3(.22,.18,.42),half3(.41,.64,.7),n.y*.5+.5);
                half3 light=ambient+half3(.82,.73,.61)*saturate(dot(n,key));
                light+=half3(.12,.79,.96)*saturate(dot(n,bounce));
                half glint=pow(saturate(dot(n,normalize(key+half3(0,0,1)))),51);
                half rim=pow(1-saturate(n.z),3);
                half3 color=light*pigment+glint*.34*gloss+rim*(.19*pigment+half3(.018,.096,.14));
                #if UNITY_COLORSPACE_GAMMA
                    color=LinearToSRGB(color);
                #endif
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
