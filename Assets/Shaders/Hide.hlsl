// Shared by Unity and WebGL. Each vertex keeps its coordinates in the
// unposed ring, so the pattern follows a joint even during a tight turn.
float hideHash(float2 cell)
{
    float3 q=frac(cell.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}

// Transform a height gradient into view or world space. This uses the
// derivatives of the animated mesh, so no stored tangent basis is needed.
float3 hideBump(float3 n,float3 pos,float h)
{
    float3 px=ddx(pos),py=ddy(pos);
    float3 r1=cross(py,n),r2=cross(n,px);
    float det=dot(px,r1);
    float3 g=(ddx(h)*r1+ddy(h)*r2)*sign(det)/max(1e-10,abs(det));
    return normalize(n-g*min(1.0,.62/max(.001,length(g))));
}

// Fields: longitudinal position, cosine, sine, and material family.
// Values 1..3 represent inherited trunk patterns, 4 limbs, 5 face,
// 6 keratin, 7 iris, 8 aquatic scales and 9 fin membrane,
// 10 paw pads and 11 lower jaw.
void shadeHide(float4 mark,float3 pos,inout float3 n,inout float3 albedo,inout float gloss)
{
    float kind=floor(mark.w+.5);
    if(kind<.5)return;
    float pattern=floor(kind/16.0);
    kind-=16.0*pattern;
    float x=mark.x;
    float2 radial=mark.yz/max(.001,length(mark.yz));
    float v=atan2(radial.y,radial.x+.000001)*.159154943;
    float side=radial.y;
    float h=0.0;
    if(kind<5.5 || kind==8.0 || kind>=10.0)
    {
        bool trunk=kind<3.5;
        bool ocean=kind==8.0;
        bool face=kind==5.0 || kind==11.0;
        if(kind==10.0)x*=.46;
        if(kind==11.0)x*=-.89;
        float rows=ocean?36.0:trunk?24.0:face?26.0:14.0;
        float freq=ocean?7.4:trunk?8.6:face?13.0:11.0;
        float2 uv=float2(x*freq,rows*v);
        float level=max(fwidth(x)*freq,length(fwidth(radial))*.159155*rows);
        float detail=1.0-smoothstep(.22,.62,level);
        // Warp the lattice at the anatomical folds. Find the closest of
        // two offset columns and curve its trailing edge over the next row.
        uv.x+=.38*sin(11.0*x+side*2.7)+.22*radial.x;
        uv.y+=.21*sin(7.0*x+side*5.0);
        float2 repeatSize=float2(2.0,1.0);
        float2 a=(frac(uv/repeatSize+.5)-.5)*repeatSize;
        float2 b=(frac((uv+float2(1.0,.5))/repeatSize+.5)-.5)*repeatSize;
        float2 q=dot(a,a)<dot(b,b)?a:b;
        float2 cell=floor(2.0*(uv-q)+.5);
        cell.y=frac(cell.y/(2.0*rows))*2.0*rows;
        float seed=hideHash(floor(cell+.5));
        float r=length(q*float2(.85,1.04));
        float ridge=max(2.0*abs(q.y),1.6*abs(q.x)+.8*abs(q.y));
        float d=lerp(ridge,r*1.78,.44)+.042*sin(13.0*q.y+9.0*seed);
        float plate=1.0-smoothstep(.74,1.02,d);
        float rim=smoothstep(.51,.81,d)*(1.0-smoothstep(.83,1.03,d));
        float fleck=smoothstep(.8,.98,seed);
        float band=sin(14.1*x+1.65*sin(4.0*side+2.3*x)+.4*sin(6.1*x+7.0*side));
        float flankLine=side-.105*sin(x*5.0)-.044*sin(16.0*x);
        float ventral=trunk||ocean?1.0-smoothstep(-.68,-.38,side):0.0;
        float3 tint=albedo;
        if(kind!=10.0)
        {
            // Countershading, broken saddles, and a contrasting lateral line.
            if(trunk)pattern=kind-1.0;
            float strength=trunk||ocean?smoothstep(-.55,.14,side):face?.59:.84;
            float mask=smoothstep(-.26,.32,band+.6*side);
            float accent=(1.0-smoothstep(.018,.19,abs(flankLine+.107)))*(.4+.56*smoothstep(-.73,.65,band));
            if(!trunk && !ocean)
            {
                mask=smoothstep(.36,.88,band);
                accent=.59*smoothstep(.72,.99,band);
            }
            if(pattern==1.0)
            {
                float2 island=float2(x*(trunk?3.1:4.1),side*(trunk?1.92:1.55)+.19*sin(14.0*x));
                island.x+=floor(island.y)*.5;
                float radius=length(frac(island)-.5)+.055*sin(18.0*side+6.0*x);
                mask=1.0-smoothstep(.31,.41,radius);
                accent=(1.0-smoothstep(.13,.25,radius))*.9;
            }
            if(pattern==2.0)
            {
                float veins=sin(8.0*side+5.0*x+2.5*sin(6.0*x+side)+sin(11.0*x-3.0*side));
                mask=smoothstep(-.72,.5,veins);
                accent=smoothstep(.64,.99,veins);
            }
            tint*=lerp(1.78,.17,mask*strength);
            tint+=float3(.017,.046,.065)*strength;
            float3 stripe=ocean?float3(.045,.76,.62):float3(.95,.47,.128);
            tint=lerp(tint,stripe,accent*(.63+.32*seed)*(1.0-ventral)*(face?.31:1.0));
            tint+=float3(.26,.41,.26)*fleck*strength*detail*(trunk||ocean?1.0:.24);
            // Broad shields across the underside, with dark sutures.
            float belly=abs(frac(x*freq+side*.6)-.5);
            tint=lerp(tint,albedo*(1.46-.86*smoothstep(.34,.5,belly)*detail),ventral);
            h+=ventral*detail*.009*(1.0-belly*2.0);
        }
        else
        {
            tint*=lerp(.75,1.52,x*2.0);
        }
        float grain=sin(q.x*29.0+seed*3.0)*sin(q.y*32.0+seed*5.0);
        float wear=(.82+.37*seed+.08*grain)*plate;
        float lightLip=rim*(.15+.85*smoothstep(-.25,.25,q.x-q.y));
        float visible=detail*(1.0-.91*ventral);
        albedo=tint*lerp(1.0,.31+.82*wear+.39*lightLip,visible);
        albedo+=visible*(lightLip*float3(.078,.093,.076)+fleck*plate*float3(.032,.024,.016));
        h+=visible*(.53*plate+.36*(1.0-d)+.11*rim+.16*q.x+.023*grain)*(ocean?.016:face?.006:.0095);
        gloss=lerp(.54,.18+.85*plate+.15*seed,detail);
    }
    else if(kind==6.0)
    {
        // Horn growth rings cut across finer longitudinal grooves.
        float across=length(fwidth(radial));
        float grain=sin(75.39822*v+2.6*x+sin(25.13274*v))*(1.0-smoothstep(.08,.26,across));
        float ring=frac(9.0*x+.043*grain+.28*side);
        float raised=smoothstep(.02,.17,ring)*(1.0-smoothstep(.32,.97,ring));
        float amount=1.0-smoothstep(.27,.65,fwidth(x)*9.0);
        albedo*=1.08+amount*(.13*grain+.49*raised-.23);
        h=.0029*amount*(raised+.23*grain);
        gloss=.53+.27*raised;
    }
    else if(kind==7.0)
    {
        float rays=sin(182.2124*v+sin(62.83185*v)+4.0*x);
        albedo*=1.68+.46*rays;
        gloss=1.3;
    }
    else
    {
        float rib=sin(31.41593*radial.x+4.0*x);
        float tip=smoothstep(.73,.98,x);
        albedo*=1.3+.39*rib;
        albedo+=float3(.29,.057,.018)*(tip+.43*abs(radial.x));
        h=.0035*rib;
        gloss=.62;
    }
    n=hideBump(n,pos,h);
}
