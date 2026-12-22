using System;

namespace Genesis
{
    // One static mesh per camp and a small separate batch for fire, impact
    // debris and construction previews. Both hosts use the same geometry.
    public sealed partial class CampMesh
    {
        public readonly Geometry built=new Geometry(), effects=new Geometry(), ghost=new Geometry();
        static readonly V Up=new V(0,1,0), X=new V(1,0,0), Z=new V(0,0,1);
        static float Sin(float a)=>(float)Math.Sin(a);
        static float Cos(float a)=>(float)Math.Cos(a);
        static V Radial(float a)=>new V(Cos(a),0,Sin(a));
        const int Bark=0x663827, Wood=0xab5e32, Cut=0xffc073, Cord=0xdfae67;
        Geometry g;
        V origin,right,front;
        V At(float x,float y,float z)=>origin+right*x+Up*y+front*z;
        readonly V[] ends=new V[2];
        readonly float[] widths=new float[2];
        void Pole(V a,V b,float r,int rgb,float taper=1,int sides=7)
        {
            ends[0]=a;ends[1]=b;
            widths[0]=r;widths[1]=r*taper;
            g.Tube(ends,widths,rgb,sides);
        }
        void Log(V a,V b,float r,int rgb)
        {
            Pole(a,b,r,rgb);
            var u=(b-a).Unit*.012f;
            Pole(a-u,a,r*.87f,Cut);
            Pole(b,b+u,r*.87f,Cut);
        }
        public Building hiddenRoof;
        public int doorFrame;
        public void Rebuild(World w)
        {
            hiddenRoof=w.Cutaway;
            doorFrame=w.DoorFrame;
            g=built;
            g.Clear();
            foreach(var b in w.camp.buildings)
            {
                if(b.kind==World.Roof && hiddenRoof!=null && hiddenRoof.x==b.x && hiddenRoof.z==b.z)continue;
                int first=g.count;
                Structure(w,b);
                float damage=(float)b.damage/Building.Strength(b.kind);
                if(damage==0)continue;
                for(int i=first;i<g.count;i++)
                {
                    int k=3*i;
                    g.colors[k+1]*=1-.7f*damage;
                    g.colors[k+2]*=1-.85f*damage;
                    g.vertices[k+1]-=damage*.16f*(1+Sin(9*g.vertices[k]+g.vertices[k+2]*3));
                }
            }
            for(int i=0;i<w.sites.Count;i++)
            {
                if(w.camp.cooldown[i]<=0 || w.CoveredSite(i))continue;
                var n=w.sites[i];
                if(n.stone)
                    for(int j=0;j<6;j++)
                        g.Oval(n.point+Radial(2.4f*j)*.42f,X*.21f,Up*.17f,Z*.16f,0x737685,5,3);
                else Log(n.point-Up*.26f,n.point+Up*.3f,n.radius,Bark);
            }
        }
        void Structure(World w,Building b)
        {
            origin=new V(b.x,w.Height(b.x,b.z),b.z);
            front=new V(Sin(b.yaw),0,Cos(b.yaw));
            right=V.Cross(Up,front);
            if(b.kind>=World.Foundation){Module(b);return;}
            if(b.kind==0)
            {
                for(int j=0;j<11;j++)
                {
                    float angle=j*6.283185f/11;
                    var d=Radial(angle);
                    g.Oval(origin+d*.63f+Up*.07f,d*.163f,Up*(.19f+.06f*Sin(j)),V.Cross(d,Up)*.22f,
                           j%2==0?0x756f72:0x9b8270,6,5);
                }
                for(int j=0;j<6;j++)
                    Log(origin+Up*.11f+Radial(j*1.047f)*.49f,origin+Up*.62f-Radial(j*1.047f)*.13f,.095f,j%2==0?Bark:Wood);
            }
            else if(b.kind==1)
            {
                // A split-log lean-to with crossed braces, a shingled roof and lashings.
                for(int sign=-1;sign<=1;sign+=2)
                {
                    for(int end=-1;end<=1;end+=2)
                    {
                        float x=sign*1.16f,z=end*.9f;
                        Log(At(x,-.45f,z),At(x,2.1f,z),.102f,Bark);
                        Log(At(x,1.9f,z),At(0,2.91f,z),.096f,Wood);
                        for(int k=0;k<3;k++)Pole(At(x,1.68f+.054f*k,z),At(x,1.72f+.054f*k,z),.116f,Cord);
                    }
                    Log(At(sign*1.16f,1.89f,-1.23f),At(sign*1.16f,1.89f,1.23f),.103f,Bark);
                    for(int j=0;j<5;j++)
                        Log(At(sign*1.16f,.12f+j*.225f,-1),At(sign*1.16f,.12f+j*.225f,1),.115f,j%2==0?Wood:Bark);
                    for(int j=0;j<8;j++)
                    {
                        float x=sign*j*.18f,y=2.94f-j*.148f;
                        for(int k=0;k<10;k++)
                        {
                            float z=k*.255f-1.275f;
                            int rgb=(k+3*j)%4==0?0xb15b30:(k+j)%3==0?0xedab53:0xcf7f39;
                            int i=g.Add(At(x,y,z),rgb);
                            g.Add(At(x+sign*.24f,y-.21f,z+.015f),0x6a3824);
                            g.Add(At(x+sign*.24f,y-.21f,z+.244f),0x854328);
                            g.Add(At(x,y,z+.257f),rgb);
                            if(sign>0)g.Quad(i,i+3,i+2,i+1);else g.Quad(i,i+1,i+2,i+3);
                        }
                    }
                }
                for(int i=0;i<8;i++)
                    Log(At(-1.25f,.07f+i*.232f,-.89f),At(1.25f,.07f+i*.232f,-.89f),.121f,i%2==0?Wood:Bark);
                Log(At(0,2.96f,-1.45f),At(0,2.96f,1.45f),.087f,Bark);
                for(int i=0;i<10;i++)Log(At(i*.22f-1,.04f,-.92f),At(i*.22f-1,.04f,1.18f),.116f,Wood);
            }
            else
            {
                for(int i=0;i<11;i++)
                {
                    float x=(i-5)*.23f,h=1.48f+Sin(i*1.71f)*.13f;
                    Pole(At(x,-.41f,0),At(x,h,0),.122f,i%2==0?Bark:Wood);
                    Pole(At(x,h,0),At(x,h+.33f,0),.122f,Cut,.04f);
                }
                for(int k=0;k<2;k++)
                {
                    float y=.43f+.74f*k;
                    Log(At(-1.32f,y,.13f),At(1.32f,y,.13f),.078f,Wood);
                    for(int i=-1;i<=1;i++)Pole(At(i-.07f,y-.13f,.195f),At(i+.07f,y+.13f,.195f),.033f,Cord);
                }
            }
        }
        void Ring(World w,V p,float r,int tint)
        {
            for(int i=0;i<36;i++)
            {
                V a=p+Radial(i*.174533f)*r,b=p+Radial((i+.89f)*.174533f)*r;
                a.y=w.SurfaceHeight(a.x,a.z)+.065f;
                b.y=w.SurfaceHeight(b.x,b.z)+.065f;
                Pole(a,b,.024f,tint,1,4);
            }
        }
        public void Animate(World w,Pose pose,bool playing)
        {
            float t=w.time;
            ghost.Clear();
            effects.Clear();
            if(playing && w.Blueprint>=0)
            {
                g=ghost;
                Structure(w,w.PreviewBuilding());
                bool valid=w.PlacementError()=="";
                for(int i=0;i<g.count*3;i+=3)
                {
                    g.colors[i]=valid?.28f:1;
                    g.colors[i+1]=valid?1:.21f;
                    g.colors[i+2]=valid?.82f:.13f;
                }
            }
            g=effects;
            foreach(var b in w.camp.buildings)
            {
                if(b.kind==World.Door)
                {
                    var normal=new V(Sin(b.yaw),0,Cos(b.yaw));
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var lamp=new V(b.x,World.Deck+2.48f,b.z)+normal*.45f+V.Cross(Up,normal)*(2.52f*sign);
                        Pole(lamp-Up*.153f,lamp+Up*.16f,.144f,Sin(t*7+sign)>.2f?0xffdc80:0xffba54,1,6);
                    }
                }
                if(b.kind!=0)continue;
                var p=new V(b.x,w.Height(b.x,b.z),b.z);
                if(b.cooking>0)
                {
                    for(int sign=-1;sign<=1;sign+=2)
                        Pole(p+X*(sign*.62f),p+X*(sign*.62f)+Up*1.35f,.047f,Bark);
                    var center=p+Up*1.21f;
                    Pole(center-X*.81f,center+X*.81f,.043f,0x687078);
                    V rot=Up*Cos(t*4)+Z*Sin(t*4);
                    for(int j=-1;j<=1;j++)
                        g.Oval(center+X*(j*.25f)+rot*.055f,X*.145f,rot*.205f,V.Cross(X,rot)*.17f,
                            b.cooking>3?0xb13229:0xab5724,8,6);
                }
                for(int i=0;i<9;i++)
                {
                    V dir=Radial(i*2.4f);
                    float height=.8f+.17f*Sin(9*t+i)+.09f*Sin(16*t-i);
                    Pole(p+Up*.21f+dir*.21f,p+Up*height+dir*.086f+X*(.064f*Sin(7*t+i)),.135f,
                        i%2==0?0xff6419:0xffda4a,.02f,5);
                    float u=(t*.68f+i*.315f)%1;
                    g.Oval(p+Up*(.6f+u*1.21f)+dir*(u*.35f)+X*(.14f*Sin(t*2+i)),X*.014f,Up*.043f,Z*.014f,0xffbc41,4,3);
                }
            }
            if(!playing)return;
            var h=w.hunt;
            if(w.Sip>0 && w.Sip<1.46f)
            {
                V q=pose.head+(pose.gaze-pose.head).Unit*.72f;
                for(int i=0;i<2;i++)
                {
                    float r=.12f+.78f*((t*1.6f+i*.5f)%1);
                    for(int j=0;j<25;j++)
                    {
                        V a=q+Radial(j*.251327f)*r,b=q+Radial((j+.86f)*.251327f)*r;
                        a.y=b.y=.028f;
                        Pole(a,b,.012f,0xb7e6ea,1,4);
                    }
                }
            }
            if(h.windup>0)
            {
                V target=new V(h.targetX,0,h.targetZ);
                float radius=h.siege?1.13f:World.DangerRadius;
                Ring(w,target,radius,0xff3f29);
                Ring(w,target,radius*h.windup/World.Warning,0xffb05a);
                for(int i=0;i<12;i++)
                {
                    V edge=target+Radial(i*.523599f)*radius;
                    edge.y=w.SurfaceHeight(edge.x,edge.z);
                    Pole(edge,edge+Up*(.12f+.25f*h.windup),.044f,0xff382a,.04f,4);
                }
            }
            if(h.HasPack)
            {
                V p=new V(h.packX,w.SurfaceHeight(h.packX,h.packZ)+.33f,h.packZ);
                g.Oval(p,X*.44f,Up*.34f,Z*.34f,0x985032);
                g.Oval(p+Up*.13f,X*.45f,Up*.09f,Z*.35f,0xffc15e);
                Pole(p,p+Up*1.6f,.027f,0xffc965,.18f);
                Ring(w,p,.68f,0xffbe4b);
            }
            if(w.Splatter>0)
            {
                float age=.52f-w.Splatter;
                for(int i=0;i<27;i++)
                {
                    V v=Radial(i*2.39f)*(1.6f+1.1f*Sin(7*i))+Up*(1.4f+1.6f*Cos(13*i));
                    V p=w.Impact+v*age-Up*(5*age*age);
                    float r=(.04f+.021f*Sin(i+1))*w.Splatter*2;
                    g.Oval(p,X*r,Up*r*1.7f,Z*r,w.ImpactColor,4,3);
                }
            }
            if(w.Working>=0)
            {
                var node=w.sites[w.Working];
                Ring(w,node.point,node.radius+.34f,node.stone?0x8be5ff:0xffbb60);
                var dir=(pose.gaze-pose.head).Unit;
                var side=V.Cross(Up,dir).Unit;
                float scale=w.animals[0].gene.size;
                V grip=pose.head+(dir*.66f-Up*.158f)*scale;
                V blade=grip+(dir*.42f+side*.29f+Up*(.2f-.39f*Sin(w.Swing*3.14f)))*scale;
                Pole(grip-side*.35f,blade,.047f,Wood);
                bool improved=node.stone?w.camp.pick:w.camp.axe;
                int metal=improved?0x98d9e3:0x817875;
                Pole(blade-Up*.08f,blade+Up*.09f,.1f,Cord);
                Pole(blade,blade-Up*.28f,.09f,metal,node.stone?.07f:1.55f,5);
                Pole(blade,blade+Up*.19f,.088f,metal,node.stone?.07f:1,5);
            }
            if(w.Chips>0)
            {
                var n=w.sites[w.LastHit];
                float age=.4f-w.Chips;
                for(int i=0;i<13;i++)
                {
                    var q=n.point+Up*(.65f+age*(2+Sin(i*19))-6*age*age)+Radial(i*2.4f)*(.23f+age*(2+Cos(i)));
                    float size=.045f*w.Chips/.4f;
                    g.Oval(q,Radial(t*17)*size,Up*size*2,Radial(t*17+1.57f)*size,n.stone?0xbce7ff:Cut,4,3);
                }
            }
        }
    }
}
