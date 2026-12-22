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
        public readonly Geometry geo=new Geometry(true);
        const int Ink=0x080910, Teal=0x215863, Sea=0x132331, Ice=0x72fff4, Pearl=0xfde5b7;
        const int Coral=0xa81328, Papaya=0xdc6144, Gold=0xffad31, Lime=0xc9ff6a;
        static readonly V X=new V(1,0,0), Y=new V(0,1,0), Z=new V(0,0,1);
        static readonly float[] Axial={-1.002f,-.99f,-.96f,-.91f,-.84f,-.75f,-.64f,-.51f,-.36f,-.19f,0,.18f,.35f,.5f,.64f,.77f,.91f,1.05f,1.22f,1.4f,1.6f,1.8f,2,2.2f,2.39f,2.54f};
        static readonly float[] Radius={.027f,.137f,.244f,.361f,.473f,.578f,.672f,.753f,.814f,.852f,.856f,.828f,.768f,.685f,.582f,.475f,.363f,.273f,.201f,.148f,.119f,.099f,.079f,.061f,.044f,.013f};
        readonly V[] path=new V[40];
        readonly float[] widths=new float[40],depths=new float[40];
        readonly int[] pigment=new int[40];
        const float Tau=6.2831853f;
        int baseColor, crown, belly;
        float phase,inflate,breath,jaw,drive;
        const int Joints=80;
        readonly V[] curve=new V[Joints], normal=new V[Joints];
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
            breath=Sin(a.respiration);
            drive=Math.Min(1,(float)Math.Sqrt(a.vx*a.vx+a.vy*a.vy)*.19f);
            inflate=1+.022f*breath;
            jaw=.035f+.048f*(1+breath)+.36f*Sin(a.bite*3.14159f)+.22f*a.flinch;
            switch(a.kind)
            {
                case 1: Grazer(); break;
                case 2: Hunter(); break;
                default: Leviathan(a.kind==0?traits:null); break;
            }

            // Integrate a unit tangent field down the spine. The tail follows a
            // circular arc on turns instead of stretching off the back of the skull.
            float heading = a.angle + .045f*Sin(phase) + .21f*a.flinch*Sin(15*a.flinch);
            float x=-Cos(heading)*a.radius, y=-Sin(heading)*a.radius;
            curve[0]=new V();
            for(int j=0;j<Joints;j++)
            {
                // Past the peduncle the two caudal lobes pivot together.
                // Limiting curvature there keeps the membrane from folding over.
                float u=Math.Min(2.05f,j*.05f);
                float t=Math.Min(1,u*.48f);
                float turn=-a.bank*t*(1.55f-.3f*t);
                float whip=Sin(phase-2.95f*u)+.18f*Sin(2*phase-5.9f*u);
                float angle=turn+whip*t*(.39f+.37f*drive)+a.flinch*t*.54f*Sin(phase*2-4*u);
                normal[j]=new V(-Sin(angle),Cos(angle),0);
                if(j>0)curve[j]=curve[j-1]+new V(normal[j].y,-normal[j].x,0)*.05f;
            }
            var p=geo.vertices;
            for(int i=0;i<geo.count*3;i+=3)
            {
                float u=p[i], v=p[i+1];
                if(u>0)
                {
                    float station=Math.Min(Joints-1.001f,u*20);
                    int k=(int)station;
                    float f=station-k;
                    V local=(curve[k]+normal[k]*v)*(1-f)+(curve[k+1]+normal[k+1]*v)*f;
                    u=local.x;
                    v=local.y;
                }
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
                    if(vein || rows==6)geo.Mark((float)i/(rows-1),c,s,vein?9:6);
                }
                FinishRing(first,i,sides);
            }
            Cap(first,sides);
        }

        // Cubic leaf blade with a pointed tip and pulsing middle.
        void Blade(V a,V b,V c,V d,float width,int root,int mid,int tip)
        {
            int n=high?10:6;
            for(int i=0;i<n;i++)
            {
                float t=i/(float)(n-1), u=1-t;
                path[i]=a*(u*u*u)+b*(3*t*u*u)+c*(3*t*t*u)+d*(t*t*t);
                widths[i]=width*(.05f+u*(.3f+3.28f*t))*inflate;
                depths[i]=widths[i]*.38f;
                pigment[i]=Gradient(root,mid,tip,t);
            }
            Sweep(n,high?10:5,true);
            if(high && width>.18f)
            {
                for(int i=5;i<=9;i+=2)
                {
                    V tangent=(path[Math.Min(i+1,n-1)]-path[i-1]).Unit;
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

        void Body()
        {
            int first=geo.count, sides=high?48:10;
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
                V center=new V(x,0,0);
                for(int j=0;j<sides;j++)
                {
                    float t=j*Tau/sides, y=Cos(t), z=Sin(t);
                    int color=Mix(baseColor,crown,.18f+.74f*y*y);
                    color=Mix(color,belly,(-y-.26f)*2.1f);
                    float stripe=Sin(24*x+3*Sin(3*t)+1.9f*Sin(4*x+t));
                    float fleck=Sin(511*x-67*t)*Sin(19*t+33*x);
                    color=Mix(color,Ink,.19f+.27f*stripe+.13f*fleck);
                    color=Mix(color,0x378384,.25f*fleck+.22f*y);
                    color=Mix(color,0x501525,(-y-.44f)*.8f);
                    color=Mix(color,0x68d5cb,Math.Max(0,y-.92f)*4);
                    geo.Add(center+new V(0,r*y,r*z*.92f),color);
                    geo.Mark(x,z,y,8);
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
            return new V(x,y,z);
        }

        void Spot(float x,float y,float size,int color)
        {
            V c=Skin(x,y);
            V u=(Skin(x+.01f,y)-Skin(x-.01f,y)).Unit;
            V n=V.Cross(u,Skin(x,y+.01f)-Skin(x,y-.01f)).Unit;
            geo.Oval(c,u*size,V.Cross(n,u)*size,n*(.4f*size),color,9,6);
        }

        // A hinged mandible and two interlocking rows of recurved teeth.
        void Face()
        {
            V eye=Skin(-.555f,.14f)+Z*.025f;
            V u=new V(.83f,.18f,.54f).Unit;
            V n=V.Cross(u,Y).Unit;
            Eye(eye,u,V.Cross(n,u),n,.193f,.89f,true);
            Blade(eye-X*.22f+Y*.05f,eye-X*.08f+Y*.18f+Z*.09f,
                  eye+X*.22f+Y*.27f+Z*.18f,eye+X*.51f+Y*.37f, .059f,Ink,0x38727a,Sea);
            if(!high)return;
            const int count=22;
            for(int row=0; row<3; row++)
            {
                for(int i=0;i<count;i++)
                {
                    float t=i/(count-1f), h=(float)Math.Sin(t*3.14159f);
                    float gap=(.19f+jaw)*t;
                    V top=Muzzle(t);
                    path[i]=top-Y*(row==0?.5f*gap:row==1?0:gap)+Z*(row==0?0:.05f);
                    widths[i]=row==0?.035f+.54f*gap:.03f+.036f*h;
                    depths[i]=row==0?.10f:.085f;
                    pigment[i]=row==0?0x210611:Gradient(Sea,0x7d2630,0xa56951,t);
                }
                Sweep(count,10);
            }
            for(int row=0;row<2;row++)
            for(int i=0;i<12;i++)
            {
                float t=.105f+i*.077f+.033f*row;
                float length=(.06f+.13f*t+.16f*jaw)*(i%3==2?1.32f:.76f);
                V root=Muzzle(t)-Y*(row*t*(.19f+jaw))+Z*.11f;
                V d=Y*((row*2-1)*length);
                Fang(root,root+d+X*.052f,.015f+.017f*t,0x923c39,Pearl);
            }
            // Gill covers lift in sequence over the exposed red filaments.
            for(int i=0;i<4;i++)
            {
                float x=-.22f+.125f*i;
                float lift=.055f+.055f*Sin(breath*1.4f-.43f*i);
                for(int k=0;k<12;k++)
                {
                    float t=k/11f;
                    float h=Sin(t*Tau*.5f);
                    path[k]=Skin(x+.135f*h,.35f-.74f*t)+Z*(lift*h);
                    widths[k]=.016f+h*.033f;
                    depths[k]=.017f+.013f*h;
                    pigment[k]=Gradient(Ink,0xf23832,Coral,t);
                }
                Sweep(12,7);
            }
        }

        static V Muzzle(float t)
        {
            return new V(-.324f-.893f*t,-.197f-.087f*Sin(t*2.7f)+.062f*t,
                         .72f-.15f*t-.38f*t*t);
        }

        void Fang(V root,V end,float radius,int baseTint,int tip)
        {
            for(int j=0;j<6;j++)
            {
                float t=j*.2f;
                path[j]=root+(end-root)*t-X*(radius*2.3f*t*(1-t));
                widths[j]=depths[j]=radius*(1.04f-t*t);
                pigment[j]=Mix(baseTint,tip,t*1.35f);
            }
            Sweep(6,7);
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
                    case 5: radius=.685f; depth=.30f; tint=angry?0xff7310:0x2e7cbc; break;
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
                    geo.Add(c+u*(radius*x*r*(angry&&i>=6?.28f:1))+v*(radius*y*height)+n*(depth*height),rgb);
                    geo.Mark(i/8f,x,y,7);
                }
                FinishRing(first,i,sides);
            }
            Cap(first,sides);
            Bead(c+n*(.39f*height)+v*(.37f*height)-u*(r*.30f),.103f*height,0xfffffe);
            if(high) Bead(c+n*(.357f*height)-v*(.17f*height)+u*(r*.52f),.043f*height,Ice);
        }

        void Leviathan(int[] traits)
        {
            baseColor=Teal;
            crown=0x131b29;
            belly=0x725556;
            Body();
            Face();
            float flutter=.105f*Sin(phase-.6f);
            // The light organ sways on the end of a flexible illicium.
            int rows=high?22:7;
            for(int i=0;i<rows;i++)
            {
                float t=i/(rows-1f);
                path[i]=new V(-.38f-1.08f*t*t+flutter*t,.54f+.77f*Sin(t*2.32f)+.08f*Sin(phase-2*t)*t,.15f);
                widths[i]=depths[i]=.055f-.04f*t;
                pigment[i]=Gradient(Sea,Teal,Ice,t);
            }
            Sweep(rows,high?9:5);
            V tip=path[rows-1];
            Bead(tip,.094f+.013f*breath,Ice);
            if(high)Bead(tip+Z*.065f,.045f,0xeafffe);

            // Fins feather back on the power stroke and fan out during recovery.
            float stroke=Sin(phase-1.23f);
            V shoulder=new V(.05f,-.21f,.66f);
            V paddle=shoulder+new V(1.13f-.34f*stroke,-.42f-.39f*stroke,.08f+.23f*Cos(phase));
            Blade(shoulder,shoulder+new V(.41f,-.09f,.29f),paddle-X*.36f,paddle,
                  .147f,Sea,0x2b7581,0x802036);
            V fork=new V(2.03f,0,0);
            for(int side=-1;side<=1;side+=2)
            {
                V outward=Y*side;
                Blade(fork,fork+X*.46f+outward*.12f,fork+X*.71f+outward*.54f,
                    fork+X*(1.09f+.1f*side)+outward*(.74f+flutter*side),
                    .169f,Teal,0x733348,Coral);
                if(high)
                {
                    for(int i=0;i<3;i++)
                    {
                        V baseFin=fork+outward*.024f;
                        Thread(baseFin,1.22f-i*.12f,side*(.82f-.18f*i),.057f,i,.035f,Coral,0);
                    }
                }
            }
            if(high)
            {
                for(int i=0;i<13;i++)
                {
                    float x=-.35f+.16f*i;
                    int k=1;
                    while(Axial[k]<x)k++;
                    float r=Radius[k-1]+(Radius[k]-Radius[k-1])*(x-Axial[k-1])/(Axial[k]-Axial[k-1]);
                    V root=new V(x,r*inflate-.08f,0);
                    float h=.64f-.031f*i+.08f*Sin(i*2.8f)+flutter*.27f;
                    Fang(root,root+X*(.43f+.17f*drive)+Y*h,.119f-.004f*i,Sea,0xc3ac8c);
                    Spot(x,.60f*r,.036f+.013f*Cos(phase-.65f*i),Ice);
                    if(i>=5) Spot(x,.1f*r,.023f,Gold);
                }
                for(int i=0;i<6;i++)
                {
                    V root=new V(.2f+.17f*i,-.56f+.065f*i,0);
                    Fang(root,root+X*.41f-Y*(.46f-.046f*i),.07f,Coral,Pearl);
                }
                Thread(new V(.38f,-.39f,0),2.42f,-.69f,.235f,1,.045f,Coral,.038f);
                Thread(new V(.46f,.46f,0),2.32f,.53f,.16f,1.65f,.041f,Ice,.031f);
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
            geo.Oval(new V(),X*1.02f,Y*(.72f*inflate),Z*.674f,0x7949ab,12,8);
            for(int s=-1;s<=1;s+=2)
            {
                Blade(new V(.12f,.47f*s,.05f),new V(.3f,.97f*s,.09f),
                    new V(.68f,.76f*s,.05f),new V(1.26f,(.89f+.18f*Sin(phase))*s,0),.204f,0x391a68,0xae68cf,Pearl);
                Thread(new V(.68f,.147f*s,0),1.06f,.23f*s,.296f,.6f,.098f,0xfca3ff,.08f);
                Bead(new V(.317f,.304f*s,.55f),.145f,0xfdc2ff);
            }
            Eye(new V(-.429f,0,.6f),X,Y,Z,.298f,1,false);
            Blade(new V(.133f,0,.619f),new V(.316f,.159f,.68f),
                  new V(.882f,.08f,.55f),new V(1.127f,Sin(phase)*.22f,.219f),.179f,0x543b91,0x985794,Pearl);
        }

        void Hunter()
        {
            geo.Oval(new V(),X*1.04f,Y*(.85f*inflate),Z*.591f,0x8c1232,14,9);
            for(int i=-4;i<=4;i++)
            {
                float angle=.554f*i;
                V radial=new V(Cos(angle),Sin(angle),0);
                V anchor=radial*.58f;
                V end=radial*(1.3f+.1f*Cos(phase+i))+X*.29f;
                Blade(anchor,radial*.804f,radial*1.156f,end,.159f,0x2a0a18,0xc5291d,0xc89869);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Blade(new V(-.461f,.41f*s,.12f),new V(-.946f,.844f*s,.18f),
                    new V(-1.26f,.46f*s,.16f),new V(-1.402f,(.107f+.45f*jaw+.06f*Sin(phase))*s,.05f),.211f,
                    0x4f1427,0xa44031,Pearl);
                Fang(new V(-1.11f,.43f*s,.07f),new V(-1.02f,(jaw*.3f+.08f)*s,.15f),.094f,Coral,Pearl);
                Fang(new V(-.93f,.42f*s,.1f),new V(-.87f,(jaw*.23f+.13f)*s,.15f),.069f,Coral,Pearl);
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
