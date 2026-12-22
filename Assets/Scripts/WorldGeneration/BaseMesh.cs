using System;

namespace Genesis
{
    public sealed partial class CampMesh
    {
        const int Iron=0x354151, Brass=0xe0a14d, Dark=0x49271e, Pine=0xbd7140;
        static readonly int[] Timber={0x994929,0xb86535,0x904321,0xa75529,0xbc6835};
        static readonly int[] Rock={0x656571,0x786f69,0x585664,0x877b72};
        static readonly int[] Shingle={0x37767a,0x2a545d,0x47787b,0x305e68,0x3e6c6d,0x274551};
        void Face(V p,V u,V v,int rgb)
        {
            int k=g.Add(p-u-v,rgb);
            g.Add(p+u-v,rgb);g.Add(p+u+v,rgb);g.Add(p-u+v,rgb);
            g.Quad(k,k+1,k+2,k+3);
        }
        // Split the vertices along square-cut edges for crisp face normals.
        void TimberBox(float x,float y,float z,float width,float height,float depth,int rgb)
        {
            V p=At(x,y,z),u=right*(width*.5f),v=Up*(height*.5f),n=front*(depth*.5f);
            Face(p+n,u,v,rgb);Face(p-n,v,u,rgb);
            Face(p+v,n,u,rgb);Face(p-v,u,n,rgb);
            Face(p+u,v,n,rgb);Face(p-u,n,v,rgb);
        }
        void Module(Building b)
        {
            origin.y=World.Deck;
            if(b.kind==World.Foundation)
            {
                for(int i=0;i<16;i++)
                    TimberBox((i-7.5f)*.375f,-.085f,0,.367f,.17f,5.99f,Timber[(i*3)%5]);
                for(int j=0;j<4;j++)
                {
                    for(int i=0;i<8;i++)
                    {
                        float x=(i-3.5f)*.75f;
                        TimberBox(x,-.71f,2.77f,.738f,1.04f,.42f,Rock[(j+i*3)%4]);
                        TimberBox(x,-.23f,2.83f,.739f,.185f,.38f,Rock[(j+i)%4]);
                        Pole(At(x,-.05f,2.77f),At(x,.009f,2.77f),.032f,Iron,1,5);
                    }
                    TimberBox(0,-.078f,2.992f,6,.155f,.064f,Dark);
                    var old=right;right=front;front=old*(-1);
                }
                return;
            }
            if(b.kind==World.Roof){Gable();return;}
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*2.88f;
                TimberBox(x,1.68f,0,.29f,3.54f,.31f,Dark);
                for(int i=0;i<3;i++)
                    TimberBox(x,.28f+i*1.41f,0,.32f,.11f,.34f,Iron);
                if(b.kind==World.Door)
                {
                    TimberBox(2*s,1.65f,0,.22f,3.3f,.45f,Bark);
                    for(int i=0;i<10;i++)
                        TimberBox(s*2.44f,.16f+i*.32f,0,.92f,.315f,.195f,Timber[i%5]);
                    for(int i=0;i<2;i++)
                        TimberBox(2*s,.2f+i*2.84f,0,.25f,.18f,.49f,Brass);
                }
            }
            TimberBox(0,3.37f,0,6,.3f,.4f,Bark);
            TimberBox(0,3.22f,0,5.8f,.065f,.41f,Brass);
            if(b.kind==World.Door)
            {
                // Copper lanterns hang clear of the moving door leaves.
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*2.52f;
                    TimberBox(x,2.95f,.27f,.095f,.095f,.57f,Iron);
                    Pole(At(x,2.96f,.45f),At(x,2.7f,.45f),.032f,Brass);
                    Pole(At(x,2.64f,.45f),At(x,2.79f,.45f),.223f,Iron,.23f,6);
                    Pole(At(x,2.25f,.45f),At(x,2.34f,.45f),.153f,Brass,1.3f,6);
                    for(int i=0;i<4;i++)
                    {
                        V p=At(x,2.3f,.45f)+Radial(i*1.57f)*.146f;
                        Pole(p,p+Up*.36f,.019f,Iron,1,4);
                    }
                }
                TimberBox(0,.026f,0,3.8f,.055f,.53f,Bark);
                for(int i=-1;i<=1;i+=2)TimberBox(0,.063f,i*.24f,3.8f,.034f,.028f,Brass);
                // Three overlapping, iron-bound panels retract into each jamb.
                float slide=b.slide*b.slide*(3-2*b.slide);
                for(int s=-1;s<=1;s+=2)
                for(int panel=0;panel<3;panel++)
                {
                    float x=s*(.325f+.65f*panel+(1.95f-panel*.65f)*slide);
                    float z=.18f-panel*.126f;
                    for(int i=-1;i<=1;i++)
                        TimberBox(x+i*.216f,.032f+1.58f,z,.21f,3.16f,.115f,Timber[(panel+i+2)%5]);
                    for(int i=0;i<3;i++)
                    {
                        float y=.31f+i*1.29f;
                        TimberBox(x,y,z,.651f,.149f,.155f,Iron);
                        Pole(At(x,y,z-.09f),At(x,y,z+.09f),.045f,Brass,1,6);
                    }
                    if(panel!=0)continue;
                    TimberBox(x-s*.27f,1.61f,z,.091f,3.19f,.17f,Brass);
                    for(int face=-1;face<=1;face+=2)
                    {
                        float center=x-.065f*s;
                        for(int i=0;i<8;i++)
                        {
                            float t=i*.785398f;
                            Pole(At(center+.133f*Sin(t),1.49f+.16f*Cos(t),z+.135f*face),
                                At(center+.133f*Sin(t+.785398f),1.49f+.16f*Cos(t+.785398f),z+.135f*face),.028f,Brass);
                        }
                    }
                }
                return;
            }
            for(int i=0;i<10;i++)
            {
                float y=.16f+i*.32f;
                if(i==6 || i==7)
                {
                    for(int s=-1;s<=1;s+=2)
                        TimberBox(s*2.02f,y,0,1.67f,.315f,.205f,Timber[i%5]);
                }
                else TimberBox(0,y,0,5.65f,.315f,.21f,Timber[(i*3)%5]);
            }
            for(int i=-2;i<=2;i++)TimberBox(.46f*i,2.24f,0,.065f,.7f,.08f,Iron);
            for(int k=0;k<2;k++)TimberBox(0,1.93f+k*.64f,0,2.62f,.095f,.29f,Pine);
            for(int s=-1;s<=1;s+=2)
            {
                TimberBox(1.23f*s,1.59f,0,.145f,3.2f,.29f,Bark);
                for(int f=-1;f<=1;f+=2)
                {
                    Pole(At(1.24f*s,.25f,.16f*f),At(2.81f*s,2.97f,.16f*f),.098f,Pine,1,6);
                    Pole(At(.02f,.25f,.14f*f),At(1.24f*s,1.68f,.14f*f),.079f,Bark);
                }
            }
            TimberBox(0,.14f,0,5.8f,.21f,.31f,Dark);
        }

        void Gable()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<6;i++)
                    TimberBox(0,3.58f+i*.21f,s*2.921f,5.58f-i*.93f,.213f,.13f,Timber[(i*3)%5]);
                TimberBox(0,4.1f,s*2.98f,.15f,1.33f,.15f,Dark);
                for(int f=-1;f<=1;f+=2)
                {
                    Log(At(0,4.84f,f*3.04f),At(s*3.07f,3.46f,f*3.04f),.102f,Bark);
                    Pole(At(0,4.58f,f*3.055f),At(s*.56f,4.04f,f*3.055f),.048f,Brass);
                    Pole(At(0,3.56f,f*3.055f),At(s*.56f,4.04f,f*3.055f),.048f,Brass);
                }
                for(int row=0;row<10;row++)
                {
                    float x=(row+.5f)*.303f,y=4.94f-.45f*x;
                    for(int k=0;k<14+(row%2);k++)
                    {
                        float start=(k-.5f*(row%2))*.43f-3.01f;
                        float z1=Math.Max(-3.01f,start),z2=Math.Min(3.01f,start+.43f);
                        int color=Shingle[(row*7+k*5+k/3+row*k)%6];
                        V p=At(x*s,y,(z1+z2)*.5f),u=right*(s*.152f)-Up*.054f,v=front*((z2-z1)*.5f);
                        Face(p,v*s,u,color);
                        Face(p+u-Up*.024f,Up*.025f,v*s,0x21323c);
                    }
                }
                Log(At(s*3.01f,3.51f,-3.04f),At(s*3.01f,3.51f,3.04f),.091f,Dark);
            }
            Log(At(0,4.96f,-3.19f),At(0,4.96f,3.19f),.125f,Bark);
            for(int i=-3;i<=3;i++)
                Pole(At(0,4.96f,i-.053f),At(0,4.96f,i+.053f),.14f,Brass);
        }
    }
}
