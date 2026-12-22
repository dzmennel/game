using System;
using static Genesis.V;

namespace Genesis
{
    /// <summary>
    /// Ridgeback phenotype. The mesh is swept along the articulated centre lines.
    /// All lengths below are in resting body units. Only the final radii are
    /// scaled here, as the rig has already scaled the skeleton.
    /// </summary>
    public sealed class BioMesh
    {
        public Geometry geo = new Geometry(true);

        const int Cream = 0xb29c7b, Honey = 0x94452d, Coral = 0xa82d27;
        const int Peach = 0xff7438, Ink = 0x090c14, Pearl = 0xffe6ae;
        static readonly V Up = new V(0,1,0);
        static readonly float[] Widths = {.434f,.47f,.475f,.455f,.43f,.44f,.466f,.464f,.424f};
        static readonly float[] Heights = {.41f,.44f,.47f,.48f,.46f,.46f,.46f,.442f,.397f};
        // Skull profile narrows towards an elongated upper jaw.
        static readonly float[] SkullZ = {-.46f,-.41f,-.33f,-.19f,-.06f,.06f,.16f,.24f,.32f,.41f,.52f,.65f,.73f,.78f,.81f};
        static readonly float[] SkullY = {.02f,.02f,.02f,.01f,0,0,.005f,.016f,.015f,.009f,0,-.013f,-.02f,-.03f,-.04f};
        static readonly float[] SkullW = {.06f,.242f,.352f,.445f,.47f,.456f,.433f,.374f,.323f,.28f,.255f,.249f,.231f,.177f,.061f};
        static readonly float[] SkullH = {.06f,.196f,.289f,.348f,.36f,.345f,.312f,.268f,.224f,.191f,.166f,.151f,.134f,.11f,.039f};

        // Reused for each connected piece. Stations go from base to tip.
        readonly V[] points = new V[32];
        readonly float[] widths = new float[32], heights = new float[32];
        readonly int[] baseColors = new int[32], topColors = new int[32], bottomColors = new int[32];
        readonly float[] cos = new float[32], sin = new float[32];
        // Fixed anatomical landmarks keep detail pinned during breathing,
        // wrist flexion, neck compression and changes in gait.
        static readonly float[] LegStation = {0,.1f,.19f,.29f,.45f,.77f,.90f,.99f,1.08f,1.19f,1.51f,1.71f,1.85f};
        int n, cachedSides, markings;
        V right, forward;
        float scale;
        int body, shade, light, dark;
        bool high,feral;

        static int Blend(int a, int b, float t)
        {
            if (t>=1) return b;
            int k = (int)(256 * Math.Max(0,t));
            int j = 256-k;
            return ((((a & 0xff00ff)*j + (b & 0xff00ff)*k)>>8) & 0xff00ff)
                 | ((((a & 0xff00)*j + (b & 0xff00)*k)>>8) & 0xff00);
        }

        void Ring(V center, float width, float height, int color, int above=-1, int below=-1)
        {
            points[n]=center;
            widths[n]=width*scale;
            heights[n]=height*scale;
            baseColors[n]=color;
            topColors[n]=above<0 ? color : above;
            bottomColors[n]=below<0 ? color : below;
            n++;
        }

        void Sweep(V wide, int sides, V axis=default, bool belly=false, int innerEar=0, int surface=0)
        {
            if (cachedSides!=sides)
            {
                for (int i=0;i<sides;i++)
                {
                    double t=i*(2*Math.PI/sides);
                    sin[i]=(float)Math.Sin(t);
                    cos[i]=(float)Math.Cos(t);
                }
                cachedSides=sides;
            }
            // Encode the inherited pattern in the high bits on limbs and face.
            int material=surface==4 || surface==5 || surface==11 ? surface+16*markings : surface;
            int first=-1;
            for (int i=0;i<n;i++)
            {
                V direction = axis.Magnitude>0 ? axis : (points[Math.Min(i+1,n-1)]-points[Math.Max(i-1,0)]).Unit;
                V across=Cross(direction,wide);
                if (across.Magnitude<.001f) across=Cross(direction,forward);
                if (across.Magnitude<.001f) across=Cross(direction,Up);
                across=across.Unit;
                V u=Cross(across,direction).Unit*widths[i], v=across*heights[i];
                for (int j=0;j<sides;j++)
                {
                    float f=sin[j];
                    int c = f>0 ? Blend(baseColors[i],topColors[i],f*f)
                                : Blend(baseColors[i],bottomColors[i],belly ? (-f-.27f)*3.9f : -f);
                    if (innerEar!=0)
                    {
                        // Inlay shares the frond surface, preventing edge flicker.
                        float t=i/(float)(n-1);
                        float edge=.75f+1.9f*(t-.37f)*(t-.37f);
                        c=Blend(c,Blend(Peach,Coral,t*1.7f),(f*innerEar-edge)*12f);
                    }
                    int idx=geo.Add(points[i]+u*cos[j]+v*f,c);
                    if(surface!=0)
                    {
                        float station=surface<=3 ? (20-i)*.205f :
                            surface==4 ? LegStation[i] : surface==5 ? -SkullZ[i] : (float)i/(n-1);
                        geo.Mark(station,cos[j],f,material);
                    }
                    if (i==0 && j==0) first=idx;
                }
                if (i==0) continue;
                int prev=first+(i-1)*sides;
                for (int j=0;j<sides;j++)
                {
                    int a=prev+j, b=prev+((j+1)%sides);
                    geo.Quad(a,b,b+sides,a+sides);
                }
            }
            int last=first+(n-1)*sides;
            int startCap=geo.Add(points[0],baseColors[0]);
            if (surface!=0) geo.Mark(geo.skin[first*4],0,0,material);
            int endCap=geo.Add(points[n-1],baseColors[n-1]);
            if (surface!=0) geo.Mark(geo.skin[last*4],0,0,material);
            for (int j=0;j<sides;j++)
            {
                int k=(j+1)%sides;
                geo.Tri(startCap,first+k,first+j);
                geo.Tri(endCap,last+j,last+k);
            }
            n=0;
        }

        void DotMark(V c,float radius,int rgb)
        {
            float r=radius*scale;
            geo.Oval(c,right*r,Up*r,forward*r,rgb,high?8:5,high?5:3);
        }

        public void Build(Animal a, Pose p, bool detailed,bool predator=false)
        {
            geo.Clear();
            high=detailed;
            feral=predator;
            scale=a.gene.size;
            markings=a.gene.pattern;
            body=feral?0x56142c:Palette.Colors[a.gene.color];
            shade=Blend(body,0x0b2132,.36f);
            dark=Blend(body,0x07121b,.74f);
            light=Blend(body,Pearl,.32f);
            forward=new V((float)Math.Sin(a.yaw),0,(float)Math.Cos(a.yaw));
            right=Cross(Up,forward);
            Trunk(p);
            for (int i=0;i<a.gene.legs;i++) Limb(p,i,a.gene.legs);
            Face(p);
            if(feral)
            {
                // A ruff of crimson quills fans out from either shoulder.
                for(int sign=-1;sign<=1;sign+=2)
                for(int j=0;j<7;j++)
                {
                    float t=j/6f;
                    V root=p.spine[8-j/2]+(right*(.31f*sign)+Up*.15f)*scale;
                    V dir=right*(sign*(.47f-.26f*t))+Up*(.32f+.57f*t)-forward*(.37f+.56f*t);
                    Plume(root,dir*.68f+Up*.07f,dir,right,.09f,.062f,Ink,0xcc2034,0xff7842);
                }
            }
        }

        void Trunk(Pose p)
        {
            // A single continuous sweep from the caudal fin through the ribcage.
            for (int i=12;i>=1;i--)
            {
                float f=(12-i)/12f;
                float radius=.042f+.114f*f+.227f*f*f*f*f*f;
                Ring(p.tail[i],radius,radius*1.09f,Blend(shade,body,f),shade,Blend(light,Cream,f));
            }
            for (int i=0;i<9;i++)
            {
                float inhale=1+p.breath*(.01f+.002f*i);
                Ring(p.spine[i],Widths[i]*inhale,Heights[i]*inhale,body,shade,Cream);
            }
            Ring(p.chest*.75f+p.neck*.25f,.396f,.369f,body,shade,Cream);
            Ring((p.chest+p.neck)*.5f,.364f,.35f,body,shade,Cream);
            Ring(p.neck,.295f,.286f,body,shade,Cream);
            Ring(p.head,.28f,.26f,body,shade,Cream);
            // Ease the transition where the spine turns up into the neck.
            points[20]=(points[19]+points[20]*2+points[21])/4;
            Sweep(right,high?32:10,default,true,0,1+markings);
            for (int i=0;i<5;i++)
            {
                int k=i*2;
                V basePoint=p.spine[k]+Up*((Heights[k]-.09f)*scale);
                float h=(.27f+.055f*i)*(1+.26f*p.alert-.28f*p.run);
                Plume(basePoint,Up*(h*.72f)-forward*.14f,Up*(h+.05f)-forward*(.51f+.022f*i),forward,
                      .134f+.011f*i,.065f,dark,Honey,Pearl);
            }
            if (high)
            {
                for (int side=-1;side<=1;side+=2)
                {
                    for (int i=0;i<7;i++)
                    {
                        int k=i+1;
                        float y=i%2==0 ? .43f : .65f;
                        float x=(float)Math.Sqrt(1-y*y);
                        V center=p.spine[k]+(right*(Widths[k]*x*side)+Up*(Heights[k]*y))*(scale*(.964f+p.breath*(.01f+.002f*k)));
                        V axis=right*(x*side)+Up*y;
                        Plume(center-axis*.067f*scale,axis*.092f-forward*.06f,
                              axis*.094f-forward*.26f+Up*.04f,Up,.118f,.061f,body,dark,i%2==0?Peach:light);
                    }
                }
            }
            V t=p.tail[11], d=(p.tail[12]-p.tail[10]).Unit;
            Plume(t,d*.32f+Up*.16f,d*.71f+Up*.11f,Up,.113f,.075f,dark,Honey,Pearl);
            Plume(t,d*.25f-Up*.106f,d*.45f-Up*.29f,Up,.086f,.045f,dark,Honey,Cream);
            if (high)
            {
                for (int i=3;i<=9;i+=2)
                {
                    V root=p.tail[i]+Up*(scale*(.172f-.011f*i));
                    Plume(root,Up*.098f-forward*.087f,Up*.164f-forward*.212f,forward,.08f,.037f,shade,body,Cream);
                }
            }
        }

        void Plume(V c, V mid, V tip, V wide, float w,float h, int start,int center,int end,int innerEar=0)
        {
            int rings=high ? 11 : 5;
            for (int i=0;i<=rings;i++)
            {
                float t=i/(float)rings;
                V pos=c+(mid*(4*t*(1-t))+tip*(t*(2*t-1)))*scale;
                float u=1-t;
                float bulge=u*(.24f+3.49f*t);
                int color=t<.46f ? Blend(start,center,t/.46f) : Blend(center,end,(t-.46f)/.54f);
                Ring(pos,.004f+w*bulge,.004f+h*bulge*(1.14f-.33f*t),color,Blend(color,end,.26f));
            }
            Sweep(wide,innerEar==0 ? (high?14:5) : (high?32:8),default,false,innerEar,6);
        }

        void Limb(Pose p, int i, int legs)
        {
            V root=p.roots[i], knee=p.knees[i], foot=p.feet[i];
            V tangent=p.pawForward[i];
            if (tangent.Magnitude<.5f) tangent=forward;
            V lateral=Cross(Up,tangent).Unit;
            V sole=Cross(tangent,lateral).Unit;
            float pitch=p.toePitch[i];
            V toeDir=tangent*(float)Math.Cos(pitch)+sole*(float)Math.Sin(pitch);
            V padUp=Cross(toeDir,lateral);
            V ankle=foot+(padUp*.142f-toeDir*.046f)*scale;
            float m=legs==2 ? 1.16f : legs==4 ? 1 : legs==6 ? .82f : .69f;
            V top=root+(Up*.192f+right*(i%2==0?.105f:-.105f))*scale;
            V thigh=knee-root, shin=ankle-knee;
            Ring(top,.117f*m,.109f*m,body);
            Ring((root+top)*.5f,.188f*m,.163f*m,body);
            Ring(root,.217f*m,.19f*m,body);
            Ring(root+thigh*.13f,.228f*m,.204f*m,body);
            Ring(root+thigh*.32f,.243f*m,.218f*m,shade,body);
            Ring(root+thigh*.72f,.157f*m,.136f*m,body);
            Ring(knee-thigh*.11f,.145f*m,.131f*m,Blend(body,shade,.09f));
            Ring(knee+(shin-thigh)*.036f,.139f*m,.126f*m,Blend(body,shade,.2f));
            Ring(knee+shin*.11f,.142f*m,.121f*m,Blend(body,shade,.29f));
            Ring(knee+shin*.26f,.142f*m,.114f*m,Blend(body,shade,.48f));
            Ring(knee+shin*.67f,.09f*m,.085f*m,shade);
            Ring(ankle,.101f*m,.098f*m,dark);
            Ring(foot+padUp*(.067f*scale),.098f*m,.104f*m,dark);
            Sweep(forward,high?18:6,surface:4);
            V pad=foot+(padUp*.106f+toeDir*.037f)*scale;
            geo.Oval(pad,lateral*(.157f*m*scale),padUp*(.106f*scale),toeDir*(.21f*m*scale),shade,high?14:7,high?8:4,surface:10);
            if (high)
            {
                for (int toe=-1;toe<=1;toe++)
                {
                    V c=foot+padUp*(.069f*scale)+(toeDir*(toe==0?.207f:.178f)+lateral*(.089f*toe))*(m*scale);
                    V dir=(toeDir+lateral*(toe*.22f)).Unit;
                    Ring(c-dir*(.065f*scale),.059f*m,.056f,dark);
                    Ring(c,.062f*m,.065f,shade);
                    Ring(c+dir*(.05f*scale),.044f*m,.047f,Honey);
                    Ring(c+(dir*.096f-padUp*.015f)*scale,.027f*m,.026f,Cream);
                    Ring(c+(dir*.14f-padUp*.058f)*scale,.004f,.003f,Pearl);
                    Sweep(lateral,8,surface:6);
                }
            }
        }

        void Face(Pose p)
        {
            V gaze=(p.gaze-p.head).Unit;
            V nose=(forward*.38f+gaze*.62f).Unit;
            V sideAxis=Cross(Up,nose).Unit;
            V crown=Cross(nose,sideAxis);
            V x=sideAxis*scale, y=crown*scale, z=nose*scale;
            V head=p.head;
            for (int i=0;i<SkullZ.Length;i++)
            {
                int pigment=i<9?body:Blend(body,dark,(i-8)*.16f);
                Ring(head+y*SkullY[i]+z*SkullZ[i],SkullW[i],SkullH[i],pigment,shade,i<6?dark:0x661123);
            }
            Sweep(sideAxis,high?32:12,nose,true,surface:5);

            // The jaw, tongue and lower teeth rotate together about the skull hinge.
            float gape=.04f+.48f*p.jaw;
            float ca=(float)Math.Cos(gape),sa=(float)Math.Sin(gape);
            V hinge=head-y*.193f+z*.033f;
            V bite=z*ca-y*sa, chin=y*ca+z*sa;
            Ring(hinge-bite*.133f,.131f,.074f,shade);
            Ring(hinge,.398f,.153f,body);
            Ring(hinge+bite*.108f-chin*.025f,.391f,.161f,body,Coral,light);
            Ring(hinge+bite*.239f-chin*.079f,.332f,.144f,body,Ink,light);
            Ring(hinge+bite*.388f-chin*.122f,.261f,.115f,shade,Ink,Cream);
            Ring(hinge+bite*.551f-chin*.114f,.218f,.09f,shade,Ink,Cream);
            Ring(hinge+bite*.667f-chin*.091f,.189f,.071f,dark,Coral,Cream);
            Ring(hinge+bite*.728f-chin*.072f,.135f,.055f,dark);
            Ring(hinge+bite*.744f-chin*.071f,.043f,.022f,dark);
            Sweep(sideAxis,high?24:8,bite.Unit,surface:11);
            if (high)
                geo.Oval(hinge+bite*.43f-chin*.027f,x*.159f,chin*.044f,bite*.269f,0x97263b,14,7);

            for (int side=-1;side<=1;side+=2)
            {
                V outward=sideAxis*side, cheek=x*side;
                V ear=head+cheek*.296f+y*.116f-z*.202f;
                float fold=.21f*p.run-.17f*p.alert;
                V bend=outward*(.27f+.023f*p.breath)+crown*(.094f-fold*.5f)-nose*.22f;
                V tip=outward*(.47f-fold)+crown*(.2f-fold)-nose*(.68f+fold);
                V broad=(crown*.86f-outward*.42f+nose*.23f).Unit;
                Plume(ear,bend,tip,broad,.152f,.073f,shade,dark,Cream,side);
                V jaw=head+cheek*.348f-y*.086f-z*.03f;
                Plume(jaw,outward*.221f-crown*.041f-nose*.209f,
                      outward*.342f+crown*.069f-nose*.57f,crown,.122f,.082f,dark,Honey,Cream);
                V horn=head+cheek*.206f+y*.208f-z*.101f;
                // Corrugated horn base tapering into worn ivory.
                Ring(horn,.168f,.177f,shade);
                Ring(horn+y*.128f-z*.042f,.153f,.169f,dark);
                Ring(horn+y*.225f-z*.126f+cheek*.056f,.124f,.126f,Honey);
                Ring(horn+y*.261f-z*.173f+cheek*.081f,.136f,.138f,0x623924);
                Ring(horn+y*.317f-z*.26f+cheek*.121f,.104f,.105f,Honey);
                Ring(horn+y*.353f-z*.312f+cheek*.145f,.111f,.113f,0x8e6e49);
                Ring(horn+y*.421f-z*.43f+cheek*.197f,.08f,.082f,Cream);
                Ring(horn+y*.498f-z*.525f+cheek*.218f,.05f,.05f,Cream);
                Ring(horn+y*.594f-z*.615f+cheek*.221f,.026f,.026f,Pearl);
                Ring(horn+y*.729f-z*.672f+cheek*.201f,.005f,.005f,Pearl);
                Sweep(sideAxis,high?16:6,surface:6);

                V eye=head+cheek*.391f+y*.061f+z*.219f;
                V normal=(outward*.765f+nose*.64f+crown*.074f).Unit;
                Eye(eye,normal,crown,p.blink);
                V brow=head+cheek*.245f+y*.102f+z*.349f;
                Plume(brow,outward*.177f+crown*.088f-nose*.179f,
                      outward*.327f+crown*.174f-nose*.392f,crown,.084f,.089f,shade,dark,light);
                V nostril=head+cheek*.149f+y*.034f+z*.74f;
                geo.Oval(nostril,x*.043f,y*.031f,z*.06f,Ink,high?10:5,high?5:3);
                Fang(head+cheek*.235f-y*.088f+z*.625f,-y,z,feral?.49f:.21f,sideAxis);
                if (high)
                {
                    // Soft gingiva spans from the back molars to the tip of the muzzle.
                    for (int j=0;j<=10;j++)
                    {
                        float f=j*.1f;
                        float width=.317f-.086f*(float)Math.Sqrt(f);
                        Ring(hinge+cheek*(width-.029f)-chin*(.04f+.038f*f)+bite*(.26f+.219f*f),
                            .056f,.044f,0x781a2f,Coral,shade);
                    }
                    Ring(hinge+cheek*.202f-chin*.085f+bite*.55f,.054f,.048f,0x781a2f,Coral,shade);
                    Ring(hinge+cheek*.156f-chin*.073f+bite*.68f,.053f,.049f,0x781a2f,Coral,shade);
                    Ring(hinge+cheek*.101f-chin*.067f+bite*.712f,.016f,.019f,0x781a2f);
                    Sweep(sideAxis,10,bite.Unit);
                    Fang(hinge+cheek*.233f-chin*.058f+bite*.491f,chin,bite,.138f,sideAxis);
                    for (int j=0;j<6;j++)
                    {
                        float f=j/5f;
                        float width=.317f-.086f*(float)Math.Sqrt(f);
                        Fang(head+cheek*width-y*(.095f+.034f*f)+z*(.304f+.255f*f),
                            -y,z,j%2==0?.097f:.116f,sideAxis);
                        Fang(hinge+cheek*(width-.015f)-chin*(.018f+.04f*f)+bite*(.26f+.219f*f),
                            chin,bite,.087f,sideAxis);
                    }
                    Ring(head+cheek*.325f-y*.069f+z*.227f,.053f,.069f,shade);
                    Ring(head+cheek*.292f-y*.078f+z*.309f,.072f,.058f,0x821f2a);
                    Ring(head+cheek*.242f-y*.105f+z*.443f,.059f,.054f,0x721429);
                    Ring(head+cheek*.219f-y*.092f+z*.614f,.053f,.056f,0x721429);
                    Ring(head+cheek*.148f-y*.093f+z*.724f,.062f,.042f,0x721429);
                    Ring(head+cheek*.032f-y*.071f+z*.759f,.037f,.047f,0x721429);
                    Sweep(sideAxis,10,nose);
                    Fang(head+cheek*.15f-y*.092f+z*.735f,-y,z,.113f,sideAxis);
                    Fang(head+cheek*.051f-y*.092f+z*.767f,-y,z,.085f,sideAxis);
                    Fang(hinge+cheek*.158f-chin*.055f+bite*.688f,chin,bite,.107f,sideAxis);
                    for (int j=0;j<3;j++)
                    {
                        V ridge=head+cheek*(.405f+.012f*j)-y*(.045f*j)-z*(.12f-.066f*j);
                        Plume(ridge,outward*.102f-crown*.067f-nose*.064f,
                              outward*.168f-crown*.132f-nose*.235f,crown,.058f,.044f,body,dark,Cream);
                    }
                }
            }
        }

        void Fang(V root,V down,V axis,float size,V wide)
        {
            float thickness=size*.212f;
            Ring(root,thickness*1.12f,thickness*1.15f,0x7d1924);
            Ring(root+down*(size*.24f),thickness,thickness,Cream);
            Ring(root+down*(size*.59f)-axis*(size*.031f),thickness*.63f,thickness*.71f,Pearl);
            Ring(root+down*size-axis*(size*.166f),.0025f,.003f,0xfbe2aa);
            Sweep(wide,high?8:5);
        }

        void Eye(V center, V normal, V up, float blink)
        {
            float open=1-blink*.96f;
            V x=Cross(up,normal).Unit;
            V y=Cross(normal,x);
            V outAxis=normal*scale;
            float depth=.051f*(.18f+.82f*open);
            Ring(center-outAxis*.057f,.142f,.098f,shade);
            Ring(center,.137f,.083f*open,Ink);
            Ring(center+outAxis*(depth*.46f),.112f,.071f*open,Ink);
            Ring(center+outAxis*(depth*.63f),.091f,.062f*open,0xe85216,Honey,Peach);
            Ring(center+outAxis*(depth*.8f),.066f,.054f*open,0xffbb29);
            Ring(center+outAxis*(depth*.95f),.024f,.052f*open,0xffe26b);
            Ring(center+outAxis*depth,.014f,.054f*open,Ink);
            Sweep(x,high?24:10,normal,surface:7);
            if (high)
                geo.Oval(center+outAxis*depth+y*(.026f*open*scale)-x*(.027f*scale),
                    x*(.011f*open*scale),y*(.011f*open*scale),outAxis*(.008f*open),Pearl,9,5);
        }
    }
}
