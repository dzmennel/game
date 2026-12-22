using System;
using static Genesis.V;

namespace Genesis
{
    /// <summary>
    /// River sprite phenotype. The mesh is swept along the articulated centre lines.
    /// All lengths below are in resting body units. Only the final radii are
    /// scaled here, as the rig has already scaled the skeleton.
    /// </summary>
    public sealed class BioMesh
    {
        public Geometry geo = new Geometry();

        const int Cream = 0xffedc7, Honey = 0xffba48, Coral = 0xff7161;
        const int Peach = 0xffbd86, Ink = 0x11233b, Pearl = 0xffffed;
        static readonly V Up = new V(0,1,0);
        static readonly float[] Widths = {.434f,.47f,.475f,.455f,.43f,.44f,.466f,.464f,.424f};
        static readonly float[] Heights = {.41f,.44f,.47f,.48f,.46f,.46f,.46f,.442f,.397f};
        static readonly float[] SkullZ = {-.545f,-.52f,-.46f,-.36f,-.24f,-.1f,.04f,.18f,.30f,.40f,.48f,.56f,.63f,.67f,.68f};
        static readonly float[] SkullY = {.03f,.03f,.03f,.03f,.03f,.025f,.018f,0,-.024f,-.062f,-.098f,-.133f,-.15f,-.16f,-.16f};
        static readonly float[] SkullW = {.065f,.185f,.307f,.427f,.521f,.575f,.59f,.568f,.515f,.441f,.357f,.28f,.191f,.095f,.032f};
        static readonly float[] SkullH = {.058f,.155f,.265f,.37f,.453f,.494f,.504f,.478f,.425f,.35f,.28f,.212f,.145f,.074f,.024f};

        // Reused for each connected piece. Stations go from base to tip.
        readonly V[] points = new V[32];
        readonly float[] widths = new float[32], heights = new float[32];
        readonly int[] baseColors = new int[32], topColors = new int[32], bottomColors = new int[32];
        readonly float[] cos = new float[32], sin = new float[32];
        int n, cachedSides;
        V right, forward;
        float scale;
        int body, shade, light, dark;
        bool high;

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

        void Sweep(V wide, int sides, V axis=default, bool belly=false, int innerEar=0)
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
            int startCap=geo.Add(points[0],baseColors[0]), endCap=geo.Add(points[n-1],baseColors[n-1]);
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

        public void Build(Animal a, Pose p, bool detailed)
        {
            geo.Clear();
            high=detailed;
            scale=a.gene.size;
            body=Palette.Colors[a.gene.color];
            shade=Blend(body,0x13274f,.52f);
            dark=Blend(body,0x13274f,.74f);
            light=Blend(body,Pearl,.48f);
            forward=new V((float)Math.Sin(a.yaw),0,(float)Math.Cos(a.yaw));
            right=Cross(Up,forward);
            Trunk(p);
            for (int i=0;i<a.gene.legs;i++) Limb(p,i,a.gene.legs);
            Face(p);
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
            Sweep(right,high?32:10,default,true);
            for (int i=0;i<5;i++)
            {
                int k=i*2;
                V basePoint=p.spine[k]+Up*((Heights[k]-.09f)*scale);
                float h=.2f+.046f*i;
                Plume(basePoint,Up*(h*.65f)-forward*.116f,Up*(h+.05f)-forward*(.33f+.018f*i),forward,
                      .108f+.009f*i,.053f,shade,body,Peach);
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
                        DotMark(center,i%2==0?.066f:.041f,i%2==0?Cream:light);
                    }
                }
            }
            V t=p.tail[11], d=(p.tail[12]-p.tail[10]).Unit;
            Plume(t,d*.32f+Up*.16f,d*.72f+Up*.36f,Up,.172f,.068f,shade,Coral,Peach);
            Plume(t,d*.25f-Up*.106f,d*.52f-Up*.155f,Up,.111f,.055f,shade,Coral,Honey);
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
            Sweep(wide,innerEar==0 ? (high?14:5) : (high?32:8),default,false,innerEar);
        }

        void Limb(Pose p, int i, int legs)
        {
            V root=p.roots[i], knee=p.knees[i], foot=p.feet[i];
            V ankle=foot+(Up*.144f-forward*.024f)*scale;
            float m=legs==2 ? 1.16f : legs==4 ? 1 : legs==6 ? .82f : .69f;
            V top=root+(Up*.192f+right*(i%2==0?.105f:-.105f))*scale;
            V thigh=knee-root, shin=ankle-knee;
            Ring(top,.117f*m,.109f*m,body);
            Ring((root+top)*.5f,.188f*m,.163f*m,body);
            Ring(root,.217f*m,.19f*m,body);
            Ring(root+thigh*.13f,.228f*m,.204f*m,body);
            Ring(root+thigh*.32f,.22f*m,.201f*m,body);
            Ring(root+thigh*.72f,.157f*m,.136f*m,body);
            Ring(knee-thigh*.11f,.145f*m,.131f*m,Blend(body,shade,.09f));
            Ring(knee+(shin-thigh)*.036f,.139f*m,.126f*m,Blend(body,shade,.2f));
            Ring(knee+shin*.11f,.142f*m,.121f*m,Blend(body,shade,.29f));
            Ring(knee+shin*.26f,.142f*m,.114f*m,Blend(body,shade,.48f));
            Ring(knee+shin*.67f,.09f*m,.085f*m,shade);
            Ring(ankle,.101f*m,.098f*m,dark);
            Ring(foot+Up*(.067f*scale),.098f*m,.104f*m,dark);
            Sweep(forward,high?18:6);
            V pad=foot+(Up*.113f+forward*.037f)*scale;
            geo.Oval(pad,right*(.156f*m*scale),Up*(.114f*scale),forward*(.207f*m*scale),dark,high?14:7,high?8:4);
            if (high)
            {
                for (int toe=-1;toe<=1;toe++)
                {
                    V c=foot+Up*(.066f*scale)+(forward*(toe==0?.207f:.178f)+right*(.083f*toe))*(m*scale);
                    geo.Oval(c,right*(.057f*m*scale),Up*(.054f*scale),forward*(.079f*m*scale),light,8,5);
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
                Ring(head+y*SkullY[i]+z*SkullZ[i],SkullW[i],SkullH[i],i<10?body:Blend(body,light,(i-9)*.19f),i<8?shade:body,Cream);
            }
            Sweep(sideAxis,high?32:12,nose,true);
            for (int side=-1;side<=1;side+=2)
            {
                V outward=sideAxis*side, cheek=x*side;
                V ear=head+cheek*.335f+y*.235f-z*.133f;
                V bend=outward*(.31f+.018f*p.breath)+crown*.29f-nose*.253f;
                V tip=outward*.6f+crown*(.495f-.051f*p.breath)-nose*.68f;
                V broad=(crown*.83f-outward*.48f+nose*.22f).Unit;
                Plume(ear,bend,tip,broad,.213f,.113f,shade,body,light,side);
                V jaw=head+cheek*.407f-y*.016f-z*.139f;
                Plume(jaw,outward*.267f-crown*.035f-nose*.26f,
                      outward*.43f+crown*(.11f+.029f*p.breath)-nose*.594f,crown,.141f,.076f,shade,Coral,Peach);
                V horn=head+cheek*.205f+y*.397f-z*.062f;
                Ring(horn,.121f,.126f,shade);
                Ring(horn+y*.074f-z*.03f,.101f,.101f,Honey);
                Ring(horn+y*.17f-z*.088f+cheek*.022f,.077f,.078f,Honey);
                Ring(horn+y*.259f-z*.183f+cheek*.038f,.046f,.045f,Peach);
                Ring(horn+y*.311f-z*.316f+cheek*.04f,.008f,.008f,Cream);
                Sweep(sideAxis,high?14:6);
                V eye=head+cheek*.434f+y*.039f+z*.377f;
                V normal=(outward*.74f+nose*.67f+crown*.13f).Unit;
                Eye(eye,normal,crown,p.blink);
                if (high)
                {
                    DotMark(head+cheek*.365f+y*.298f+z*.26f,.047f,Cream);
                    DotMark(head+cheek*.445f+y*.285f+z*.145f,.033f,Cream);
                    DotMark(head+cheek*.499f-y*.137f+z*.247f,.039f,Peach);
                    DotMark(head+cheek*.548f-y*.103f+z*.164f,.024f,Peach);
                    V nostril=head+cheek*.116f-y*.103f+z*.654f;
                    geo.Oval(nostril,x*.028f,y*.017f,z*.023f,dark,8,5);
                }
            }
            if (high)
            {
                for (int i=-8;i<=8;i++)
                {
                    float t=i*.125f;
                    float f=t*t;
                    float r=.011f-.005f*f;
                    Ring(head+x*(t*.235f)-y*(.236f-.039f*f)+z*(.664f-.053f*f-.018f*f*f),r,r,dark);
                }
                Sweep(crown,6);
                DotMark(head+y*.361f+z*.302f,.047f,Cream);
                DotMark(head+y*.437f+z*.216f,.037f,Cream);
            }
        }

        void Eye(V center, V normal, V up, float blink)
        {
            // Concentric, slightly convex cornea. The iris and two catchlights
            // recede together as the eyelids close.
            float open=1-blink*.93f;
            V x=Cross(up,normal).Unit;
            V y=Cross(normal,x);
            V outAxis=normal*scale;
            float depth=.103f*(.18f+.82f*open);
            Ring(center-outAxis*.059f,.168f,.193f*open,shade);
            Ring(center,.178f,.206f*open,Ink);
            Ring(center+outAxis*(depth*.45f),.158f,.183f*open,Ink);
            Ring(center+outAxis*(depth*.58f),.14f,.165f*open,0x17415b,Ink,0x39aaa7);
            Ring(center+outAxis*(depth*.77f),.117f,.134f*open,0x0d2543,Ink,0x5ed9bf);
            Ring(center+outAxis*(depth*.815f),.108f,.127f*open,0x071528);
            Ring(center+outAxis*depth,.03f,.035f*open,0x091729);
            Sweep(x,high?24:10,normal);
            V shine=center+outAxis*(depth*.91f)+y*(.076f*open*scale)-x*(.044f*scale);
            geo.Oval(shine,x*(.044f*open*scale),y*(.044f*open*scale),outAxis*(.019f*open),Pearl,high?12:6,high?7:4);
            if (high) DotMark(center+outAxis*(depth*.87f)-y*(.045f*open*scale)+x*(.083f*scale),.019f*open,Pearl);
        }
    }
}
