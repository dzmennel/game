using System;

namespace Genesis
{
    // Static scenery, generated once per seed. Keep its random stream independent
    // of food, mutations and movement so loading scenery cannot alter a save.
    public sealed class Habitat
    {
        public Geometry ground = new Geometry(), flora = new Geometry();
        public Geometry resources=new Geometry();
        public readonly Geometry grass=new Geometry(true);
        // Keep grass on its own random stream. The fourth skin coordinate stays
        // zero so ordinary terrain lighting applies. X stores tip flexibility.
        void Sow()
        {
            uint state=random;
            random=(uint)world.seed ^ 0x7f68bac1;
            grass.Clear();
            for(int i=0;i<4200;i++)
            {
                V root=Floor(Radial(Rand()*Tau)*(.6f+Rand()*34));
                float wave=Sin(root.x*1.14f+Cos(root.z*1.91f))+Cos(root.z*1.47f);
                float vigor=Clamp(.51f+.29f*wave);
                float height=(.12f+.43f*vigor)*(.58f+.68f*Rand());
                int tip=Mix(0x779c57,0xe6b663,Clamp(.24f+.61f*Rand()-.39f*vigor));
                bool draw=root.y>.08f && world.FloorAt(root.x,root.z)==null;
                for(int j=0;j<8;j++)
                {
                    var d=Radial(j*2.4f+Rand());
                    var p=root+d*(.075f+.25f*Rand())-Up*.037f;
                    float h=height*(.45f+.62f*Rand());
                    if(!draw)continue;
                    var side=V.Cross(Up,d)*(.012f+.051f*h);
                    var bend=p+Up*(h*.62f)+d*(h*.19f);
                    int k=grass.Add(p-side,0x243b2c);
                    grass.Add(p+side,0x30422c);
                    grass.Add(bend+side*.61f,0x567136);grass.Mark(.32f*h,0,0,0);
                    grass.Add(bend-side*.61f,0x667e42);grass.Mark(.32f*h,0,0,0);
                    grass.Add(p+Up*h+d*(h*.62f),tip);grass.Mark(h,0,0,0);
                    grass.Quad(k,k+1,k+2,k+3);grass.Tri(k+3,k+2,k+4);
                }
            }
            random=state;
        }
        int[] original, wild;
        int floorRevision;

        public bool RefreshPlots()
        {
            if(floorRevision==world.FloorRevision)return false;
            floorRevision=world.FloorRevision;
            Sow();
            // Keep the seed geometry intact so vegetation returns on dismantling.
            flora.indexCount=0;
            var v=flora.vertices;
            for(int i=0;i<wild.Length;i+=3)
            {
                int k=wild[i]*3;
                if(world.FloorAt(v[k],v[k+2])!=null)continue;
                flora.Tri(wild[i],wild[i+1],wild[i+2]);
            }
            return true;
        }
        void EnterDeposit(V p,float radius,bool stone)
        {
            world.sites.Add(new Deposit {point=p,radius=radius,stone=stone,start=resources.indexCount});
            (flora,resources)=(resources,flora);
        }
        void LeaveDeposit()
        {
            (flora,resources)=(resources,flora);
            world.sites[world.sites.Count-1].end=resources.indexCount;
        }
        public void RefreshResources()
        {
            resources.indexCount=0;
            for(int i=0;i<world.sites.Count;i++)
            {
                if(world.camp.cooldown[i]>0)continue;
                var n=world.sites[i];
                Array.Copy(original,n.start,resources.indices,resources.indexCount,n.end-n.start);
                resources.indexCount+=n.end-n.start;
            }
        }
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
            w.sites.Clear();
            resources.Clear();
            ground.Clear();
            flora.Clear();
            Meadow();
            Mountains();
            Groves();
            Understory();
            // The starter pair and inner groves have their own random stream.
            random=(uint)w.seed ^ 0x7d501a95;
            Tree(Floor(new V(-4.1f,0,1.8f)),5.9f);
            Pebble(Floor(new V(.16f,0,-4.3f)),1.28f);
            for(int i=0;i<18;i++)
            {
                var p=Floor(Radial(i*Tau/18)*(10+Rand()*5));
                if(p.y<.46f)continue;
                if(i%2==0) Tree(p,4.7f+Rand()*2.2f);
                else Pebble(p,.96f+Rand()*.5f);
            }
            wild=(int[])flora.indices.Clone();
            Array.Resize(ref wild,flora.indexCount);
            floorRevision=-1;
            RefreshPlots();
            original=(int[])resources.indices.Clone();
            RefreshResources();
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
                int shade=Mix(0x285254,0x98a464,pattern);
                shade=Mix(shade,0x266c6d,haze*.68f);
                float bank=Math.Abs(x-World.Stream(z));
                int sand=Mix(0x174455,0xb19b76,v.y*2+.94f);
                shade=Mix(sand,shade, (bank-2.18f)*1.65f+Rand()*.27f);
                int i=ground.Add(v,shade);
                if (row>-Half && col>-Half) ground.Quad(i-Width-1,i-1,i,i-Width);
            }
        }

        void Mountains()
        {
            // Offset peaks break the radial silhouette. Each horizontal loop is
            // welded all the way round and shares normals with the next slope.
            const int Steps=468;
            int first=ground.count;
            float phase=Rand()*Tau;
            for(int i=0;i<Steps;i++)
            {
                float a=i*Tau/Steps;
                float peak=6+7*Cos(7*a+phase)*Cos(7*a+phase)+2.8f*Cos(21*a+phase)+1.4f*Cos(42*a)+Rand()*1.8f;
                var dir=Radial(a);
                ground.Add(dir*50-Up*2,0x152732);
                ground.Add(dir*(54+Rand()*4)+Up*(2+Rand()*2),0x243b53);
                ground.Add(dir*(60+Rand()*4)+Up*(peak*.67f),0x3a5369);
                int summit=Mix(0x354655,0xc7d7e2,(peak-10+Rand()*2)/3);
                ground.Add(dir*(65+Rand()*4)+Up*(peak*.88f),summit);
                ground.Add(dir*(67+Rand()*5)+Up*peak,Mix(0x627889,0xffe6d3,(peak-8)/4));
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
            bool mine=r>=.83f && p.y>.04f;
            if(mine)EnterDeposit(p,r,true);
            var u=Radial(Tau*Rand());
            Shade(p, r*1.6f+.25f, .37f);
            int tint=Mix(0x283344,0x8c8584,Rand());
            float height=.46f+.32f*Rand();
            if(!mine)flora.Oval(p,u*r,Up*r*height,V.Cross(u,Up)*r*.77f,tint,7,4);
            if(mine)
            {
                V side=V.Cross(u,Up);
                for(int j=0;j<5;j++)
                {
                    V dir=Radial(j*2.39f);
                    float size=j==0?.93f:.49f;
                    V root=j==0?p:p+dir*(r*.69f);
                    V axis=(Up+dir*.21f).Unit;
                    int color=j==0?Mix(tint,0x8294aa,.6f):Mix(0x404c63,0x9ca5ae,j*.16f);
                    int start=flora.count;
                    flora.Oval(root,u*r*size,axis*r*size*(height+.17f),side*r*size*.84f,color,8,6);
                    for(int i=start;i<flora.count;i++)
                    {
                        float lighter=.83f+.29f*Sin(i*13.4f)+.29f*(flora.vertices[3*i+1]-p.y);
                        for(int k=0;k<3;k++)flora.colors[i*3+k]=Clamp(flora.colors[i*3+k]*lighter);
                    }
                }
                for(int j=0;j<4;j++)
                {
                    float f=j*.84f;
                    V q=p+(u*Cos(f)+side*Sin(f))*(.48f*r);
                    V axis=(Up+u*(.29f*Cos(f))+side*(.43f*Sin(f))).Unit;
                    float h=r*(j==2?.99f:.73f);
                    flora.Tube(new[]{q,q+axis*h*.76f,q+axis*h},new[]{.23f*r,.18f*r,.015f},j%2==0?0x97c6d3:0x6f91aa,5);
                }
                LeaveDeposit();
            }
        }

        // Layered crowns made of drooping, notched boughs. Each tier rotates
        // independently. Lower boughs die back to expose the bent trunk.
        void Tree(V p,float h)
        {
            EnterDeposit(p,h*.045f,false);
            var side=Radial(Rand()*Tau);
            Shade(p,h*.47f,.46f);
            Shade(p,h*.13f,.64f);
            var elbow=p+(Up*.29f+side*.029f)*h;
            var fork=p+(Up*.56f-side*.012f)*h;
            var top=p+(Up*.92f+side*.015f)*h;
            flora.Tube(new[]{p-Up*.3f,elbow,fork,top},
                new[]{.045f*h,.024f*h,.016f*h,.004f*h},0x74422f,8);
            for(int j=0;j<6;j++)
            {
                var outwards=Radial(j*Tau/6);
                flora.Tube(new[]{p+outwards*h*.12f-Up*.09f,p+outwards*h*.036f+Up*.13f,elbow},
                    new[]{.012f*h,.029f*h,.01f*h},j%2==0?0x532c23:0x965138,5);
            }
            bool amber=Rand()<.15f;
            int shade=amber?0x672c36:0x102c38;
            int light=amber?0xf08d4b:Mix(0x578452,0x52aea0,Rand());
            float width=.145f+Rand()*.095f;
            float phase=Rand()*Tau;
            int layers=h>4?8:5;
            for(int i=0;i<layers;i++)
            {
                float t=i/(layers-1f);
                V root=elbow+(top-elbow)*t;
                int apex=flora.Add(root+Up*(h*(.22f-.091f*t)),Mix(shade,light,.61f+.39f*t));
                int baseId=flora.Add(root-Up*.059f*h,shade);
                int start=flora.count;
                int sides=h>4?24:16;
                phase+=.45f;
                for(int j=0;j<sides;j++)
                {
                    float a=phase+(j+.24f*Sin(j+phase))*Tau/sides;
                    float reach=(j%2==0?1:.41f)*(.71f+.54f*Rand());
                    V dir=Radial(a);
                    V branch=dir*width*(1-.746f*t)*reach;
                    V tip=root+(branch-Up*(.019f+.059f*Rand()+(j%2==0?.021f:0)))*h;
                    int tint=Mix(shade,light,(.34f+.4f*t)*(.72f+.47f*Rand()));
                    flora.Add(root+(branch*.57f+Up*.025f)*h,tint);
                    flora.Add(tip,Mix(shade,tint,j%2==0?.87f:.18f));
                }
                // Give each bough a fine, irregular fringe. Preserve the seed
                // cursor so resource locations in existing worlds stay put.
                if(h>4 && i%2==0)
                for(int j=0;j<sides;j+=2)
                {
                    int k=3*(start+j*2+1);
                    V tip=new V(flora.vertices[k],flora.vertices[k+1],flora.vertices[k+2]);
                    V arm=tip-root;
                    V normal=V.Cross(arm,Up).Unit;
                    for(int f=0;f<6;f++)
                    {
                        float along=.48f+.084f*f;
                        var pos=root+arm*along;
                        var outwards=normal*((f%2==0?1:-1)*(.034f+.012f*Sin(j+f+i))*h);
                        int idx=flora.Add(pos+Up*(h*.042f),Mix(shade,light,.32f));
                        flora.Add(pos+arm*.22f,shade);
                        flora.Add(pos+outwards+arm*.24f-Up*(h*(.04f+.03f*Cos(f+j))),Mix(shade,light,.53f+.35f*Sin(j+f)));
                        flora.Tri(idx,idx+1,idx+2);
                    }
                }
                // Short split spurs under the tips break up the lower silhouette.
                if (h>4 && i<4)
                {
                    float a=phase+1.6f;
                    V axis=Radial(a), cross=V.Cross(axis,Up);
                    V branch=root+(axis*width*.73f-Up*.063f)*h;
                    int l=flora.Add(root+cross*.023f*h,shade);
                    int r=flora.Add(root-cross*.023f*h,shade);
                    int tip=flora.Add(branch+axis*.035f*h,shade);
                    int forkTip=flora.Add(branch+(axis*.026f-Up*.069f+cross*.011f)*h,shade);
                    flora.Tri(l,tip,r);
                    flora.Tri(r,tip,forkTip);
                }
                for(int j=0;j<sides;j++)
                {
                    int a=start+2*j, b=start+2*((j+1)%sides);
                    flora.Tri(apex,b,a);
                    flora.Quad(a,b,b+1,a+1);
                    flora.Tri(baseId,a+1,b+1);
                }
            }
            LeaveDeposit();
        }

        // Tiny conifers form the distant tree line at a fraction of the
        // near-tree budget. The uneven skirts break up the horizon.
        void DistantFir(V p,float h)
        {
            int tint=Mix(0x183341,0x336565,Rand());
            for(int k=0;k<3;k++)
            {
                int top=flora.Add(p+Up*h*(.53f+.24f*k),Mix(tint,0x719990,.26f*k));
                for(int j=0;j<8;j++)
                    flora.Add(p+(Radial(j*Tau/8+k)*(.21f-.052f*k)+Up*(.205f*k+.092f*Rand()))*h,tint);
                for(int j=0;j<8;j++)
                    flora.Tri(top,top+1+(j+1)%8,top+1+j);
            }
        }

        void Groves()
        {
            // Frame the stream without competing with the animal's silhouette.
            Tree(Floor(new V(-15,0,.2f)),7.35f);
            Tree(Floor(new V(-18,0,1.8f)),5.4f);
            Tree(Floor(new V(-15,0,-1.7f)),4.36f);
            Tree(Floor(new V(-14,0,-16)),8.34f);
            Tree(Floor(new V(-16,0,-18)),5.5f);
            Tree(Floor(new V(-17,0,-15.7f)),4.1f);
            for (int i=0;i<18;i++)
            {
                var p=Radial((i+Rand())*Tau/18)*(23+Rand()*14);
                for (int j=0;j<4;j++)
                {
                    var loc=Around(p,5);
                    if(loc.y>.35f) Tree(loc,2.1f+Rand()*5.4f);
                }
            }
            for(int i=0;i<470;i++)
            {
                float a=(i+Rand())*Tau/470;
                V p=Floor(Radial(a)*(38+Rand()*14));
                DistantFir(p,2.8f+Rand()*4.6f+2.6f*Sin(9*a));
            }
            for(int i=0;i<30;i++)
            {
                V pos=Floor(Radial(i*2.4f)*(16+Rand()*26));
                if(i<11) pos=Around(new V(-14.2f,0,-i*1.7f),1.3f);
                if(pos.y<.26f) continue;
                Shade(pos,2.2f,.36f);
                float r=.45f+Rand()*.95f;
                Pebble(pos,r);
                for(int j=0;j<3;j++)
                {
                    var shrub=Around(pos,1.6f);
                    Fern(shrub,.47f+Rand()*.63f);
                    Pebble(Around(shrub,.81f),r*.43f);
                }
            }
            for (int i=0;i<72;i++)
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
            for(int i=0;i<70;i++)
            {
                float z=(Rand()-.5f)*82;
                var p=Floor(new V(World.Stream(z)+(i%2==0?-1:1)*(1.8f+.64f*Rand()),0,z));
                for(int j=0;j<6;j++)
                {
                    V root=Around(p,.67f);
                    float h=.35f+.55f*Rand();
                    Tuft(root,h*.56f);
                    if(j%2==1) continue;
                    V tip=root+(Up+Radial(Rand()*Tau)*.2f)*h;
                    flora.Tube(new[]{root-Up*.052f,tip},new[]{.013f,.009f},0x839667,3);
                    flora.Oval(tip,Radial(0)*.026f,Up*.093f,Radial(Tau*.25f)*.026f,0xf5ab79,5,3);
                }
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
                int green=Mix(0x147164,0x54a27f,Rand());
                float reach=s*(.7f+Rand()*.38f);
                V end=p+(d*(1.1f-j*.07f)+Up*(.26f+j*.095f))*reach;
                V mid=p+(end-p)*.52f+Up*reach*.29f;
                V width=side*.16f*reach;
                int a=flora.Add(p-Up*.04f,0x112f37);
                int l=flora.Add(mid-width,green), r=flora.Add(mid+width,green);
                int b=flora.Add(mid+Up*.07f*reach,Mix(green,0x76deac,.46f));
                int c=flora.Add(end,Mix(green,0xa5d572,.68f));
                flora.Tri(a,b,l);
                flora.Tri(a,r,b);
                flora.Tri(l,b,c);
                flora.Tri(b,r,c);
            }
        }

        void Tuft(V p,float h)
        {
            int green=Mix(0x345f56,0x89a256,Rand());
            for(int j=0;j<6;j++)
            {
                V d=Radial(j*2.4f+Rand()*.26f), side=V.Cross(d,Up);
                V root=p+d*h*.24f-Up*.036f;
                V tip=p+(Up*(.73f+.58f*Rand())+d*(.42f+.45f*Rand())+new V(.32f,0,0))*h;
                V edge=side*h*.094f;
                int l=flora.Add(root-edge,green);
                int r=flora.Add(root+edge,green);
                int t=flora.Add(tip,Mix(green,0xffce81,.63f));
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

        static readonly int[] Petals={0xe45937,0xf59638,0xc0545c,0x8edee2};
        void Understory()
        {
            for(int j=0;j<2480;j++)
            {
                float distance=1.25f+Rand()*(j<830?10:45);
                V p=Floor(Radial(Rand()*Tau)*distance);
                if(p.y<.03f) continue;
                float h=.13f+.19f*Rand();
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
                    Flower(p,.18f+.3f*Rand(),Petals[i%4==0?1:sign<0?0:3]);
                }
            }
        }
    }
}
