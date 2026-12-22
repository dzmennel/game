Shader "Genesis/Abyss"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float _GenesisClock, _GenesisTitle, _GenesisHurt;
            struct Output { float4 clip:SV_POSITION; float2 xy:TEXCOORD0; };

            Output Vert(float3 position:POSITION)
            {
                Output o;
                o.clip=TransformObjectToHClip(position);
                o.xy=position.xy*float2(-1,1);
                return o;
            }

            float Hash(float2 p)
            {
                float3 n=frac(p.xyx*.1031);
                n+=dot(n,n.yzx+33.33);
                return frac((n.x+n.y)*n.z);
            }

            float Field(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            // Each layer has a distinct parallax speed and rising current.
            float Suspended(float2 p,float ring)
            {
                float2 id=floor(p);
                float s=Hash(id);
                float2 mid=.2+.6*float2(s,Hash(id+34));
                float2 d=(frac(p)-mid)/(.24+.8*Hash(id+15));
                float radius=length(d);
                float mote=exp(-radius*42)+.28*exp(-radius*16);
                float edge=exp(-abs(radius-.105)*150);
                float gleam=exp(-length(d-float2(-.067,.069))*145);
                return (.12+.88*s)*lerp(mote,.33*edge+gleam,ring);
            }

            float Kelp(float2 uv,float offset)
            {
                float rim=pow(saturate(abs(uv.x-.5)*2),4);
                float u=uv.x*24+offset+.37*sin(uv.y*17+offset+.42*_GenesisClock)
                    +uv.y*sin(uv.x*12+_GenesisClock*.25+offset);
                float h=(.09+rim*.33)*(.47+Hash(floor(u).xx));
                float f=saturate((uv.y+.02)/h);
                float w=.38*sin(f*3.14159);
                return (1-smoothstep(w-.01,w+.035,abs(frac(u)-.5)))*(1-smoothstep(.96,1,f));
            }

            half4 Frag(Output i) : SV_Target
            {
                float t=_GenesisClock;
                float2 center=GetCameraPositionWS().xy*float2(-1,1);
                float2 p=i.xy-center;
                float2 uv=.5+p/unity_OrthoParams.xy;
                float2 q=p*.45+center*.12;
                float shafts=uv.x+.33*(1-uv.y)+.025*sin(t*.23+uv.x*12)+center.x*.004;
                float streak=Field(float2(shafts*23,t*.19))*.72+Field(float2(shafts*77,t*.15))*.28;
                float cloud=Field(q+float2(0,t*.04))*.6+Field(q*2-t*.03)*.4;
                float sun=exp(-3.4*length((uv-float2(.76,1.12))*float2(1.28,1)));
                float3 color=lerp(float3(.006,.014,.032),float3(.014,.115,.145),uv.y*.68+cloud*.38);
                color+=float3(.22,.73,.79)*(streak*.82+.12)*sun*(.9+cloud);
                color+=float3(.019,.143,.163)*exp(-6*length(uv-float2(.68,.51)))*_GenesisTitle;
                color+=float3(.32,.021,.036)*exp(-4.3*length((uv-float2(.78,.15))*float2(.86,1.4)))*cloud;
                color*=lerp(1,.5+.53*smoothstep(.12,.76,uv.x),_GenesisTitle);

                float dust=Suspended((p+center*.32)*1.41-float2(.06,.12)*t,0);
                dust+=.55*Suspended((p+center*.5)*2.05-float2(-.09,.08)*t,0);
                float bubbles=Suspended((p+center*.2)*.66-float2(.02,.14)*t,1);
                color+=float3(.31,.82,1)*(dust+.68*bubbles);

                if(_GenesisTitle>.5)
                {
                    color=lerp(color,float3(.022,.165,.235),Kelp(uv,1.2)*.8);
                    color=lerp(color,float3(.01,.065,.17),Kelp(uv*float2(1,1.42),3.3));
                }
                float edge=length(i.xy)-45;
                color+=float3(.18,.65,.7)*exp(-abs(edge)*9);
                color*=1-.76*smoothstep(0,2,edge);
                float vignette=smoothstep(.30,.77,length(uv-.5));
                color*=1-.45*vignette;
                color+=float3(.48,.028,.08)*vignette*smoothstep(.6,1.4,_GenesisHurt);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color=SRGBToLinear(color);
                #endif
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
