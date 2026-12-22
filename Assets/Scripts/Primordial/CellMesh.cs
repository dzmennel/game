using System;

namespace Genesis
{
    /// <summary>
    /// Swimming phenotypes for the primordial ocean. A local side view keeps
    /// decorative shapes and the silhouette readable from a +Z camera.
    /// Local X points to the tail, local Y to the crown.
    /// </summary>
    public sealed class CellMesh
    {
        public readonly Geometry geo=new Geometry();
        const int Ink=0x0b1539, Teal=0x16d8c8, Sea=0x107394, Ice=0x93fffa, Pearl=0xfff7ce;
        const int Coral=0xff6480, Papaya=0xffb06d, Gold=0xffcd50, Lime=0xc9ff6a;
        static readonly V X=new V(1,0,0), Y=new V(0,1,0), Z=new V(0,0,1);
        static readonly float[] Axial={-1.002f,-.99f,-.96f,-.91f,-.84f,-.75f,-.64f,-.51f,-.36f,-.19f,0,.18f,.35f,.5f,.64f,.77f,.91f,1.05f,1.22f,1.4f,1.6f,1.8f,2,2.2f,2.39f,2.54f};
        static readonly float[] Radius={.027f,.137f,.244f,.361f,.473f,.578f,.672f,.753f,.814f,.852f,.856f,.828f,.768f,.685f,.582f,.475f,.363f,.273f,.201f,.148f,.119f,.099f,.079f,.061f,.044f,.013f};
        readonly V[] path=new V[40];
        readonly float[] widths=new float[40],depths=new float[40];
        readonly int[] pigment=new int[40];
        const float Tau=6.2831853f;
        int baseColor, crown, belly;
        float phase,inflate;
        bool high;

        static float Sin(float a)=>(float)Math.Sin(a);
        static float Cos(float a)=>(float)Math.Cos(a);
        static int Mix(int a,int b,float t)
        {
            int k=(int)(Math.Min(1,Math.Max(0,t))*256), j=256-k;
            return ((((a&0xff00ff)*j+(b&0xff00ff)*k)>>8)&0xff00ff) |
                   ((((a&0xff00)*j+(b&0xff00)*k)>>8)&0xff00);
        }
        static int Gradient(int a,int b,int c,float t) =>
            t<.5f? Mix(a,b,2*t) : Mix(b,c,t*2-1);

        public void Build(Cell a,int[] traits,bool detailed)
        {
            geo.Clear();
            phase=a.phase;
            high=detailed && a.kind==0;
            inflate=1+.023f*Sin(phase);
            switch(a.kind)
            {
                case 1: Grazer(); break;
                case 2: Hunter(); break;
                default: Sprite(a.kind==0?traits:null); break;
            }

            // This is a rotation about Z. Winding is preserved for both hosts.
            float x=-Cos(a.angle)*a.radius, y=-Sin(a.angle)*a.radius;
            var p=geo.vertices;
            for(int i=0;i<geo.count*3;i+=3)
            {
                float u=p[i], v=p[i+1];
                p[i]=a.x+x*u-y*v;
                p[i+1]=a.y+y*u+x*v;
                p[i+2]*=a.radius;
            }
        }

        void FinishRing(int first,int row,int sides)
        {
            if(row==0) return;
            int start=first+(row-1)*sides;
            for(int j=0;j<sides;j++)
            {
                int a=start+j,b=start+(j+1)%sides;
                geo.Quad(a,b,b+sides,a+sides);
            }
        }

        void Cap(int first,int sides)
        {
            int last=geo.count-sides;
            for(int i=1;i<sides-1;i++)
            {
                geo.Tri(first,first+i+1,first+i);
                geo.Tri(last,last+i,last+i+1);
            }
        }

        void Bead(V center,float radius,int rgb)
        {
            geo.Oval(center,X*radius,Y*radius,Z*radius,rgb,high?10:6,high?7:4);
        }

        // Elliptical ribs with a lengthwise vein for the swimmer's many fins.
        void Sweep(int rows,int sides,bool vein=false)
        {
            int first=geo.count;
            for(int i=0;i<rows;i++)
            {
                V dir=(path[Math.Min(i+1,rows-1)]-path[Math.Max(0,i-1)]).Unit;
                V u=V.Cross(Z,dir).Unit;
                V v=V.Cross(dir,u);
                for(int j=0;j<sides;j++)
                {
                    float t=Tau*j/sides, c=Cos(t), s=Sin(t);
                    int rgb=pigment[i];
                    if(vein)
                    {
                        float stripe=Math.Max(0,1-4*Math.Abs(c));
                        rgb=Mix(rgb,Pearl,.47f*stripe+.31f*c*c);
                    }
                    geo.Add(path[i]+u*(widths[i]*c)+v*(depths[i]*s),rgb);
                }
                FinishRing(first,i,sides);
            }
            Cap(first,sides);
        }

        // Cubic leaf blade with a pointed tip and pulsing middle.
        void Blade(V a,V b,V c,V d,float width,int root,int mid,int tip)
        {
            int n=high?13:7;
            for(int i=0;i<n;i++)
            {
                float t=i/(float)(n-1), u=1-t;
                path[i]=a*(u*u*u)+b*(3*t*u*u)+c*(3*t*t*u)+d*(t*t*t);
                widths[i]=width*(.05f+u*(.3f+3.28f*t))*inflate;
                depths[i]=widths[i]*.38f;
                pigment[i]=Gradient(root,mid,tip,t);
            }
            Sweep(n,high?16:6,true);
            if(high && width>.115f)
            {
                for(int i=5;i<=9;i+=2)
                {
                    V tangent=(path[i+1]-path[i-1]).Unit;
                    V across=V.Cross(Z,tangent).Unit;
                    V surface=V.Cross(tangent,across);
                    V spot=path[i]+surface*(depths[i]*.86f)+across*(widths[i]*.46f);
                    float r=width*(.166f-.0095f*i);
                    geo.Oval(spot,tangent*(r*1.55f),across*r,surface*r,Pearl,6,4);
                }
            }
        }

        // Directed flagellum with a travelling wave, curved tip and light organ.
        void Thread(V start,float length,float slope,float wave,float lag,float girth,int hue,float bulb)
        {
            int n=high?24:8;
            for(int i=0;i<n;i++)
            {
                float t=i/(float)(n-1);
                float wobble=wave*Sin(phase-lag-7*t);
                path[i]=start+new V(t*length,t*(slope+wobble),.07f*t*Cos(phase-6*t-lag));
                widths[i]=depths[i]=girth*(1-.88f*t);
                pigment[i]=Gradient(Sea,hue,Pearl,t);
            }
            Sweep(n,high?7:4);
            if(bulb>0) Bead(path[n-1],bulb,hue);
        }

        float Bend(float x)
        {
            float f=Math.Max(0,x-.43f);
            return f*(.075f+.19f*Sin(phase-3.2f*f));
        }

        void Body()
        {
            int first=geo.count, sides=high?42:10;
            int steps=high?2:1;
            for(int i=0;i<=(Axial.Length-1)*steps;i++)
            {
                int k=i/steps;
                float x=Axial[k], r=Radius[k];
                if (i%steps!=0)
                {
                    int a=Math.Max(k-1,0), b=Math.Min(k+2,Axial.Length-1);
                    x=(9*(x+Axial[k+1])-Axial[a]-Axial[b])/16;
                    r=(9*(r+Radius[k+1])-Radius[a]-Radius[b])/16;
                }
                r*=inflate;
                V center=new V(x,Bend(x),0);
                for(int j=0;j<sides;j++)
                {
                    float t=j*Tau/sides, y=Cos(t), z=Sin(t);
                    int color=Mix(baseColor,crown,.18f+.74f*y*y);
                    color=Mix(color,belly,(-y-.26f)*2.1f);
                    color=Mix(color,Ice,Math.Max(0,y-.75f)*3.5f);
                    // A narrow nacreous rim and a diffuse light pool on the crown.
                    float q=(x+.35f)*(x+.35f)+4*(y-.56f)*(y-.56f);
                    color=Mix(color,Ice,.39f*Math.Max(0,1-q*2.35f));
                    color=Mix(color,Pearl,(-x-.82f)*1.63f);
                    color=Mix(color,Sea,(x-.6f)*.55f);
                    color=Mix(color,Teal,(x-1.62f)*1.1f);
                    geo.Add(center+new V(0,r*y,r*z*.92f),color);
                }
                FinishRing(first,i,sides);
            }
            Cap(first,sides);
        }

        V Skin(float x,float y)
        {
            int i=1;
            while(i<Axial.Length-1 && Axial[i]<x) i++;
            float t=(x-Axial[i-1])/(Axial[i]-Axial[i-1]);
            float r=(Radius[i-1]+(Radius[i]-Radius[i-1])*t)*inflate;
            float z=(float)Math.Sqrt(Math.Max(0,r*r-y*y))*.92f;
            return new V(x,y+Bend(x),z);
        }

        void Spot(float x,float y,float size,int color)
        {
            V c=Skin(x,y);
            V u=(Skin(x+.01f,y)-Skin(x-.01f,y)).Unit;
            V n=V.Cross(u,Skin(x,y+.01f)-Skin(x,y-.01f)).Unit;
            geo.Oval(c,u*size,V.Cross(n,u)*size,n*(.4f*size),color,9,6);
        }

        void Face()
        {
            V eye=Skin(-.531f,.055f);
            V u=new V(.86f,0,.51f).Unit;
            V n=V.Cross(u,Y);
            float open=1-.92f*(float)Math.Pow(Math.Max(0,Cos(phase-4.7f)),160);
            Eye(eye,u,Y,n,.305f,open,false);
            if(!high) return;

            // A smile laid out on the breathing surface.
            for(int i=0;i<=14;i++)
            {
                float t=i/14f;
                path[i]=Skin(-.905f+.27f*t,-.257f-.079f*Sin(2.58f*t)) + Z*.002f;
                widths[i]=depths[i]=.008f+.008f*Sin(3.14159f*t);
                pigment[i]=0x24445d;
            }
            Sweep(15,7);
            Spot(-.316f,-.213f,.073f,Coral);
            Spot(-.199f,-.16f,.034f,Papaya);
            Spot(-.202f,-.245f,.02f,Pearl);
            Spot(-.749f,.372f,.042f,Pearl);
            Spot(-.647f,.475f,.032f,Pearl);
        }

        void Eye(V c,V u,V v,V n,float r,float open,bool angry)
        {
            int sides=high?40:12;
            int first=geo.count;
            float height=r*open;
            for(int i=0;i<9;i++)
            {
                float radius,depth;
                int tint;
                switch(i)
                {
                    case 0: radius=1; depth=-.21f; tint=angry?Ink:Sea; break;
                    case 1: radius=1.055f; depth=-.045f; tint=angry?Ink:Ice; break;
                    case 2: radius=.98f; depth=.09f; tint=Ink; break;
                    case 3: radius=.86f; depth=.21f; tint=Ink; break;
                    case 4: radius=.805f; depth=.25f; tint=angry?Gold:Teal; break;
                    case 5: radius=.685f; depth=.30f; tint=angry?Coral:0x2e7cbc; break;
                    case 6: radius=.64f; depth=.323f; tint=0x040d26; break;
                    case 7: radius=.42f; depth=.398f; tint=0x0a1537; break;
                    default: radius=.067f; depth=.44f; tint=0x152149; break;
                }
                for(int j=0;j<sides;j++)
                {
                    float t=Tau*j/sides, x=Cos(t), y=Sin(t);
                    int rgb=tint;
                    if(i==4 || i==5)
                    {
                        rgb=Mix(tint,Ink,y*.62f+.36f);
                        if(j%3==0) rgb=Mix(rgb,Pearl,.19f);
                    }
                    geo.Add(c+u*(radius*x*r)+v*(radius*y*height)+n*(depth*height),rgb);
                }
                FinishRing(first,i,sides);
            }
            Cap(first,sides);
            Bead(c+n*(.39f*height)+v*(.37f*height)-u*(r*.30f),.19f*height,0xfffffe);
            if(high) Bead(c+n*(.357f*height)-v*(.17f*height)+u*(r*.52f),.092f*height,Ice);
        }

        void Sprite(int[] traits)
        {
            baseColor=Teal;
            crown=0x0c609d;
            belly=0xffefbc;
            Body();
            Face();
            float flutter=.11f*Sin(phase-.6f);
            // Coral tipped crown and long waving antenna.
            Blade(new V(-.32f,.56f,0),new V(-.5f,1.07f,.01f),
                new V(.14f,1.15f,.09f),new V(.25f,1.49f+flutter,.05f),.164f,0x336bd4,Coral,Pearl);
            Blade(new V(.04f,.66f,-.02f),new V(.35f,1.2f,-.03f),
                new V(.61f,.98f,.04f),new V(.9f,1.25f+flutter,.02f),.176f,Sea,0x3ee7e1,Pearl);
            int rows=high?15:6;
            for(int i=0;i<rows;i++)
            {
                float t=i/(float)(rows-1);
                path[i]=new V(-.58f-.25f*Sin(3.1f*t)+flutter*t,.57f+t*.73f,.137f);
                widths[i]=depths[i]=.052f-.036f*t;
                pigment[i]=Gradient(Sea,Teal,Pearl,t);
            }
            Sweep(rows,high?10:5);
            V tip=path[rows-1];
            Bead(tip,.088f,Gold);
            if(high) Bead(tip+new V(-.01f,.021f,.067f),.033f,Pearl);

            // Long dorsal and ventral fins follow the travelling tail wave.
            float w=Sin(phase-2)*.22f;
            Blade(new V(.26f,.5f,-.12f),new V(.83f,1.06f,-.12f),
                  new V(1.17f,.46f,-.13f),new V(1.95f,.89f+w,0),.202f,0x3156c4,Teal,Ice);
            Blade(new V(.31f,-.56f,-.14f),new V(.93f,-1.01f,-.11f),
                  new V(1.35f,-.4f,0),new V(2.06f,-.86f+w,0),.16f,Sea,Teal,Pearl);
            V baseFin=new V(1.94f,Bend(1.94f),0);
            float y=Bend(2.31f);
            Blade(baseFin,new V(2.39f,y+.12f,0),new V(2.51f,y+.54f,0),
                  new V(3.19f,.25f+.26f*Cos(phase),0),.196f,Sea,Coral,Pearl);
            Blade(baseFin,new V(2.36f,y-.24f,0),new V(2.59f,y-.44f,0),
                  new V(2.96f,-.24f+.32f*Cos(phase),0),.148f,Sea,0x3cdee6,Pearl);
            Thread(new V(.63f,.23f,-.04f),2.63f,.57f,.43f,.19f,.069f,0x97fff9,.034f);
            Thread(new V(.62f,-.29f,-.06f),2.39f,-.54f,.4f,1,.062f,Papaya,.038f);
            // Three branchial petals on the near side of the head.
            Blade(new V(.02f,.01f,.71f),new V(.21f,.39f,.84f),
                new V(.79f,.27f,.76f),new V(1.04f,.62f+flutter,.46f),.139f,Sea,Coral,Gold);
            Blade(new V(.05f,-.083f,.715f),new V(.38f,.018f,.91f),
                new V(.77f,-.17f,.63f),new V(1.32f,.086f+flutter,.28f),.144f,Sea,Teal,Pearl);
            Blade(new V(.06f,-.201f,.715f),new V(.17f,-.49f,.91f),
                new V(.59f,-.386f,.51f),new V(.931f,-.628f+flutter,.25f),.112f,Sea,Coral,Papaya);
            if(high)
            {
                for(int i=0;i<6;i++)
                {
                    float x=-.39f+i*.17f, height=.68f-.58f*x*x;
                    Spot(x,height,.04f+.021f*Sin(i*1.51f),i%2==0?Pearl:Ice);
                    Spot(x-.061f,height-.124f,.021f,Ice);
                }
                Spot(-.071f,.354f,.06f,Gold);
                Spot(-.12f,.278f,.025f,Pearl);
                Spot(-.023f,.247f,.018f,Pearl);
                for(int i=0;i<7;i++)
                    Spot(.962f+.157f*i,0,.052f-i*.005f,i%2==0?Ice:Pearl);
                Thread(new V(.23f,-.59f,0),1.99f,-.294f,.226f,.4f,.04f,Ice,0);
                Thread(new V(.42f,.48f,0),1.9f,.32f,.23f,.9f,.041f,Coral,0);
                // Twin thin sensory streamers trace a counter-wave.
                Thread(new V(.6f,-.31f,-.09f),2.1f,-.856f,.22f,2.25f,.022f,Coral,.036f);
                Thread(new V(.84f,.31f,-.03f),1.76f,.647f,.29f,2.9f,.025f,Ice,.033f);
            }
            if(traits!=null) Adapt(traits);
        }

        void Adapt(int[] traits)
        {
            for(int i=0;i<traits[0];i++)
            {
                int s=i%2==0?1:-1;
                Thread(new V(.75f,.33f*s,0),2.7f,(.75f+.1f*i)*s,.53f,i*2.17f,.076f,Gold,.064f);
            }
            for(int i=0;i<traits[1];i++)
            {
                float x=.694f+i*.216f;
                V c=Skin(x,0);
                Blade(c-Y*.21f,c+Y*.079f+Z*.378f,c+Y*.31f+Z*.489f,
                    c+Y*.648f+X*.299f,.124f,0x162164,0x5972eb,Ice);
            }
            for(int i=0;i<traits[2];i++)
            {
                float a=-.56f+i*.373f;
                V c=new V(-.856f,a*.67f,-.06f);
                Blade(c,c-X*.36f,c-X*.43f+Y*(a*.7f),c-X*.641f+Y*(a+.05f*Sin(phase+i)),
                    .092f,Sea,Coral,Pearl);
            }
            for(int i=0;i<traits[3];i++)
            {
                V c=new V(.04f+i*.249f,.537f-.072f*i,0);
                Blade(c,c+Y*.618f,c+Y*.799f+X*.21f,c+Y*(1.011f+.083f*Cos(phase+i))+X*.565f,
                    .135f,0x13875c,Lime,Gold);
            }
        }

        void Grazer()
        {
            geo.Oval(new V(),X*1.02f,Y*(.72f*inflate),Z*.674f,0xb283fd,12,8);
            for(int s=-1;s<=1;s+=2)
            {
                Blade(new V(.12f,.47f*s,.05f),new V(.3f,.97f*s,.09f),
                    new V(.68f,.76f*s,.05f),new V(1.26f,(.89f+.18f*Sin(phase))*s,0),.204f,0x754ccc,0xeb96ff,Pearl);
                Thread(new V(.68f,.147f*s,0),1.06f,.23f*s,.296f,.6f,.098f,0xfca3ff,.08f);
                Bead(new V(.317f,.304f*s,.55f),.145f,0xfdc2ff);
            }
            Eye(new V(-.429f,0,.6f),X,Y,Z,.298f,1,false);
            Blade(new V(.133f,0,.619f),new V(.316f,.159f,.68f),
                  new V(.882f,.08f,.55f),new V(1.127f,Sin(phase)*.22f,.219f),.179f,0x6547a2,0xf691ed,Pearl);
        }

        void Hunter()
        {
            geo.Oval(new V(),X*1.04f,Y*(.85f*inflate),Z*.591f,0xd61c44,14,9);
            for(int i=-4;i<=4;i++)
            {
                float angle=.554f*i;
                V radial=new V(Cos(angle),Sin(angle),0);
                V anchor=radial*.58f;
                V end=radial*(1.3f+.1f*Cos(phase+i))+X*.29f;
                Blade(anchor,radial*.804f,radial*1.156f,end,.159f,0x540e35,0xff3927,Gold);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Blade(new V(-.461f,.41f*s,.12f),new V(-.946f,.844f*s,.18f),
                    new V(-1.26f,.46f*s,.16f),new V(-1.402f,(.107f+.086f*Sin(phase))*s,.05f),.211f,
                    0x761145,0xff853a,Pearl);
                V u=new V(.852f,.52f*s,0).Unit;
                Eye(new V(-.324f,.289f*s,.547f),u,V.Cross(Z,u),Z,.313f,.572f,true);
                Blade(new V(-.18f,.14f*s,.524f),new V(.261f,.261f*s,.68f),
                      new V(.598f,.39f*s,.64f),new V(1.1f,.37f*s,.284f),.121f,0x96093b,0xff3d33,Gold);
            }
            Thread(new V(.643f,0,0),1.48f,0,.351f,0,.166f,Coral,0);
            Blade(new V(.023f,0,.52f),new V(.49f,0,.87f),new V(.805f,0,.68f),
                  new V(1.403f,Sin(phase)*.31f,.317f),.185f,0x6a062d,0xff352a,Papaya);
        }
    }
}
