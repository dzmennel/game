using System;

namespace Genesis
{
    // Static scenery, generated once per seed. Keep its random stream independent
    // of food, mutations and movement so loading scenery cannot alter a save.
    public sealed class Habitat
    {
        public Geometry ground = new Geometry(), flora = new Geometry();
        const float Tau = (float)(2*Math.PI);
        static readonly V Up = new V(0,1,0);
        World world;
        uint random;
        float Rand()
        {
            random = unchecked(1664525u*random + 1013904223u);
            return (random >> 8) * (1f / 16777216f);
        }
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
        static float Clamp(float x) => Math.Max(0, Math.Min(1,x));
        static V Radial(float a) => new V(Cos(a),0,Sin(a));
        static int Mix(int a,int b,float t)
        {
            int f = (int)(Clamp(t)*256);
            int r = (a>>16)*(256-f)+(b>>16)*f;
            int g = ((a>>8)&255)*(256-f)+((b>>8)&255)*f;
            int l = (a&255)*(256-f)+(b&255)*f;
            return (r>>8)<<16 | (g&0xff00) | (l>>8);
        }
        V Floor(V p) => new V(p.x,world.Height(p.x,p.z),p.z);
        V Around(V p,float radius) => Floor(p+Radial(Tau*Rand())*(radius*Rand()));

        public void Build(World w)
        {
            random = (uint)w.seed ^ 0x8fa162e7;
            world = w;
            ground.Clear();
            flora.Clear();
            Meadow();
            Mountains();
            Groves();
            Understory();
        }

        // Rectilinear but nonuniform spacing keeps the banks and central lawn
        // close to World.Height without a change of topology or a chunk seam.
        static float Position(int i)
        {
            float d = Math.Max(0, Math.Abs(i)-44);
            return .39f*i + Math.Sign(i)*.0106f*d*d;
        }

        const int Half=90, Width=2*Half+1;
        void Meadow()
        {
            for (int row=-Half;row<=Half;row++)
            for (int col=-Half;col<=Half;col++)
            {
                float z=Position(row), x=Position(col);
                var v=Floor(new V(x,0,z));
                float haze=Clamp((x*x+z*z)/1300);
                float pattern = .5f+.19f*Sin(1.7f*x+Sin(z*2))*Cos(z*1.5f)
                    + .22f*Cos(x*.8f+Sin(.62f*z)) + .18f*Sin(z*.39f+x*.3f)+.18f*(Rand()-.5f);
                int shade=Mix(0x61aa76,0xc4dc69,pattern);
                shade=Mix(shade,0x3b9f82,haze*.68f);
                float bank=Math.Abs(x-World.Stream(z));
                int sand=Mix(0x388991,0xe4ce89,v.y*2+.94f);
                shade=Mix(sand,shade, (bank-2.18f)*1.65f+Rand()*.27f);
                int i=ground.Add(v,shade);
                if (row>-Half && col>-Half) ground.Quad(i-Width-1,i-1,i,i-Width);
            }
        }

        void Mountains()
        {
            // Offset peaks break the radial silhouette. Each horizontal loop is
            // welded all the way round and shares normals with the next slope.
            const int Steps=224;
            int first=ground.count;
            float phase=Rand()*Tau;
            for(int i=0;i<Steps;i++)
            {
                float a=i*Tau/Steps;
                float peak=7+8*Cos(7*a+phase)*Cos(7*a+phase)+4*Cos(31*a+phase)+Rand()*2;
                var dir=Radial(a);
                ground.Add(dir*50-Up*2,0x407d86);
                ground.Add(dir*(54+Rand()*4)+Up*(2+Rand()*2),0x3f869b);
                ground.Add(dir*(60+Rand()*4)+Up*(peak*.67f),0x6386ac);
                int summit=Mix(0x8497be,0xe7f8ff,(peak-11)/4);
                ground.Add(dir*(65+Rand()*4)+Up*(peak*.88f),summit);
                ground.Add(dir*(67+Rand()*5)+Up*peak,0xbadbea);
            }
            for(int i=0;i<Steps;i++)
            for(int j=0;j<4;j++)
            {
                int p=first+i*5+j,q=first+(i+1)%Steps*5+j;
                ground.Quad(p,q,q+1,p+1);
            }
        }

        // Bake a soft patch of cool occlusion where a plant or rock meets
        // the ground. Limit writes to the overlapping rows and columns.
        void Shade(V p,float radius,float density)
        {
            int x0=-Half, z0=-Half;
            while(x0<Half && Position(x0)<p.x-radius) ++x0;
            while(z0<Half && Position(z0)<p.z-radius) ++z0;
            for(int z=z0;z<=Half && Position(z)<p.z+radius;z++)
            for(int x=x0;x<=Half && Position(x)<p.x+radius;x++)
            {
                float dx=Position(x)-p.x, dz=Position(z)-p.z;
                float f=density*Clamp(1-(dx*dx+dz*dz)/(radius*radius));
                int i=((z+Half)*Width+(x+Half))*3;
                ground.colors[i]*=1-f;
                ground.colors[i+1]*=1-f*.63f;
                ground.colors[i+2]*=1-f*.25f;
            }
        }

        void Pebble(V p,float r)
        {
            var u=Radial(Tau*Rand());
            Shade(p, r*1.6f+.25f, .37f);
            int tint=Mix(0x59707e,0xb8bdab,Rand());
            flora.Oval(p,u*r,Up*r*(.46f+.32f*Rand()),V.Cross(u,Up)*r*.77f,tint,7,4);
        }

        void Crown(V p,float r,int c)
        {
            var u=Radial(Tau*Rand());
            flora.Oval(p,u*r,Up*(r*(.52f+.19f*Rand())),V.Cross(u,Up)*r*.88f,c,8,5);
        }

        void Tree(V p,float h)
        {
            var side=Radial(Rand()*Tau);
            Shade(p,h*.58f,.33f);
            Shade(p,h*.21f,.5f);
            var elbow=p+(Up*.32f+side*.045f)*h;
            var fork=p+(Up*.54f-side*.023f)*h;
            var top=p+(Up*.82f+side*.05f)*h;
            flora.Tube(new[]{p-Up*.35f,elbow,fork,top},
                new[]{.066f*h,.036f*h,.028f*h,.013f*h},0x695055,6);
            bool gold=Rand()<.14f;
            int dark=gold?0xc96b48:0x176868;
            int sun=gold?0xffcb62:0x87c960;
            Crown(top,.31f*h,Mix(dark,sun,.42f));
            for(int i=0;i<5;i++)
            {
                var dir=Radial(i*2.4f+Rand()*.3f);
                var join=elbow+(fork-elbow)*(.21f+i*.18f);
                var tip=p+(dir*(.22f+Rand()*.12f)+Up*(.57f+.067f*i))*h;
                flora.Tube(new[]{join,join+(tip-join)*.64f-Up*(.035f*h),tip},
                    new[]{.021f*h,.016f*h,.008f*h},0x735555,5);
                float r=(.15f+.09f*Rand())*h;
                Crown(tip,r,Mix(dark,sun,i*.14f));
                if (i%2==0) Crown(tip+Up*(r*.43f)-dir*(r*.26f),r*.74f,Mix(dark,sun,.33f+i*.12f));
            }
            Crown(top+Up*(.158f*h),.18f*h,sun);
        }

        void Groves()
        {
            // Leave a window over the stream, framing it with two copses.
            Tree(Floor(new V(-15,0,.2f)),5.8f);
            Tree(Floor(new V(-18,0,1.8f)),4.5f);
            Tree(Floor(new V(-14,0,-16)),6.3f);
            Tree(Floor(new V(-16,0,-18)),4.5f);
            for (int i=0;i<18;i++)
            {
                var p=Radial((i+Rand())*Tau/18)*(24+Rand()*24);
                for (int j=0;j<3;j++)
                {
                    var loc=Around(p,5);
                    if(loc.y>.35f) Tree(loc,3.2f+Rand()*4);
                }
            }
            for(int i=0;i<29;i++)
            {
                V pos=Floor(Radial(i*2.4f)*(16+Rand()*26));
                if(i<12) pos=Around(new V(-14.2f,0,-i*1.7f),1.3f);
                if(pos.y<.26f) continue;
                Shade(pos,2.2f,.36f);
                for(int j=0;j<5;j++)
                {
                    var shrub=Around(pos,1.5f);
                    int leaf=Mix(0x227758,0x79b54f,Rand());
                    float r=Rand()*.68f+.36f;
                    Crown(shrub+Up*r*.12f,r,leaf);
                    Crown(shrub+Up*r*.49f,r*.59f,Mix(leaf,0xa4d14c,.43f));
                }
            }
            for (int i=0;i<64;i++)
            {
                var p=Floor(Radial(Tau*Rand())*(6+Rand()*39));
                if (i%2==0)
                {
                    float z=(Rand()-.5f)*85;
                    p=Floor(new V(World.Stream(z)+(i%4==0?-2:2),0,z));
                }
                float r=.18f+Rand()*.64f;
                Pebble(p,r);
                Pebble(Around(p,r*1.8f),r*.54f);
                Pebble(Around(p,r*2),r*.35f);
            }
        }

        // A rosette of swept leaves. Cross products point up and toward
        // the centre so that the overlapping leaves read from all azimuths.
        void Fern(V p,float s)
        {
            Shade(p,s+.16f,.4f);
            for(int j=0;j<10;j++)
            {
                V d=Radial(j*2.4f+Rand()*.2f), side=V.Cross(d,Up);
                int green=Mix(0x239764,0x76c44d,Rand());
                float reach=s*(.7f+Rand()*.38f);
                V end=p+(d*(1.1f-j*.07f)+Up*(.26f+j*.095f))*reach;
                V mid=p+(end-p)*.52f+Up*reach*.29f;
                V width=side*.16f*reach;
                int a=flora.Add(p-Up*.04f,0x19593e);
                int l=flora.Add(mid-width,green), r=flora.Add(mid+width,green);
                int b=flora.Add(mid+Up*.07f*reach,Mix(green,0xdef77d,.46f));
                int c=flora.Add(end,Mix(green,0xc8ef4b,.68f));
                flora.Tri(a,b,l);
                flora.Tri(a,r,b);
                flora.Tri(l,b,c);
                flora.Tri(b,r,c);
            }
        }

        void Tuft(V p,float h)
        {
            int green=Mix(0x58aa54,0xbcd94a,Rand());
            for(int j=0;j<6;j++)
            {
                V d=Radial(j*2.4f+Rand()*.26f), side=V.Cross(d,Up);
                V root=p+d*h*.24f-Up*.036f;
                V tip=p+(Up*(.62f+.48f*Rand())+d*(.42f+.45f*Rand()))*h;
                V edge=side*h*.16f;
                int l=flora.Add(root-edge,green);
                int r=flora.Add(root+edge,green);
                int t=flora.Add(tip,Mix(green,0xeeff91,.63f));
                flora.Tri(l,r,t);
            }
        }

        void Flower(V p,float h,int tint)
        {
            V front=Radial(.53f+Rand()*2.45f-1.22f), side=V.Cross(front,Up);
            V n=(Up+front*(.45f+Rand()*.79f)).Unit, v=V.Cross(n,side);
            V tip=p+(Up+front*.18f)*h;
            flora.Tube(new[]{p-Up*.035f,tip},new[]{.009f,.006f},0x589e3c,3);
            float r=h*.32f;
            int core=flora.Add(tip+n*(.29f*r),0xffe273);
            for(int j=0;j<6;j++)
            {
                float a=j*Tau/6;
                V d=side*Cos(a)+v*Sin(a), width=V.Cross(n,d)*r*.39f;
                V mid=tip+(d*.62f+n*.27f)*r;
                int b=flora.Add(tip+(d*.36f+n*.14f)*r,0xffae20);
                int l=flora.Add(mid-width,tint);
                int t=flora.Add(tip+(d+n*.42f)*r,Mix(tint,0xffffff,.5f));
                int q=flora.Add(mid+width,tint);
                flora.Quad(b,l,t,q);
                flora.Tri(core,b,core+1+4*((j+1)%6));
            }
        }

        static readonly int[] Petals={0xfb5085,0xffc01d,0xb876ff,0xfff6ce};
        void Understory()
        {
            for(int j=0;j<2960;j++)
            {
                float distance=1.25f+Rand()*(j<950?10:45);
                V p=Floor(Radial(Rand()*Tau)*distance);
                if(p.y<.03f) continue;
                float h=.10f+.15f*Rand();
                if(distance<3) h*=.58f;
                Tuft(p,h);
                if(j%13==0 && distance>4) Fern(p,.27f+.32f*Rand());
                if(j%18==0 && distance>3)
                {
                    int color=Petals[(int)(Rand()*Petals.Length)];
                    for(int k=0;k<4;k++)
                        Flower(Around(p,.52f),.17f+.18f*Rand(),color);
                }
            }
            foreach(int sign in new[]{-1,1})
            {
                V toward=new V(.85f,0,.526f), right=new V(.526f,0,-.85f)*sign;
                V corner=Floor(toward*2.22f+right*1.94f);
                Fern(corner,.52f);
                Fern(Around(corner,.62f),.32f);
                Pebble(corner-right*.31f,.21f);
                for(int i=0;i<19;i++)
                {
                    var p=Around(corner-toward*.37f,.63f);
                    Flower(p,.2f+.21f*Rand(),Petals[i%4==0?3:sign<0?0:1]);
                }
            }
        }
    }
}
