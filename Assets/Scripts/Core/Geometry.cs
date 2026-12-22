using System;
namespace Genesis
{
    public static class Palette
    {
        public static readonly int[] Colors = {0x397d78,0x44638b,0x805581,0xa5443c,0xc17b35,0x687d43};
    }
    public sealed class Geometry
    {
        public float[] vertices = new float[3072], colors = new float[3072];
        // Rest-pose coordinates for skin shading. Circular coordinates avoid
        // interpolating across a cylindrical UV seam when a joint turns.
        public float[] skin;
        public Geometry(bool textured=false)
        {
            skin=textured ? new float[4096] : Array.Empty<float>();
        }
        public void Mark(float station,float cosine,float sine,int kind)
        {
            int k=(count-1)*4;
            skin[k]=station;
            skin[k+1]=cosine;
            skin[k+2]=sine;
            skin[k+3]=kind;
        }
        public int[] indices = new int[6144];
        public int count, indexCount;
        public void Clear() { count = indexCount = 0; }
        public int Add(V p,int rgb)
        {
            int i = count*3;
            if (i == vertices.Length)
            {
                Array.Resize(ref vertices,i*2);
                Array.Resize(ref colors,i*2);
                if (skin.Length!=0) Array.Resize(ref skin,skin.Length*2);
            }
            vertices[i]=p.x; vertices[i+1]=p.y; vertices[i+2]=p.z;
            colors[i]=(rgb>>16&255)/255f; colors[i+1]=(rgb>>8&255)/255f; colors[i+2]=(rgb&255)/255f;
            if (skin.Length!=0)
            {
                int k=count*4;
                skin[k]=skin[k+1]=skin[k+2]=skin[k+3]=0;
            }
            return count++;
        }
        public void Tri(int a,int b,int c)
        {
            if (indexCount==indices.Length) Array.Resize(ref indices,indexCount*2);
            indices[indexCount++]=a; indices[indexCount++]=b; indices[indexCount++]=c;
        }
        public void Quad(int a,int b,int c,int d){ Tri(a,b,c); Tri(a,c,d); }
        public void Oval(V center,V axisX,V axisY,V axisZ,int rgb,int slices=12,int rings=8,int surface=0)
        {
            int bottom=Add(center-axisY,rgb);
            if(surface!=0) Mark(0,0,0,surface);
            for(int j=1;j<rings;j++)
            {
                double phi=Math.PI*(j/(double)rings-.5);
                V row=center+axisY*(float)Math.Sin(phi);
                float r=(float)Math.Cos(phi);
                for(int i=0;i<slices;i++)
                {
                    double t=i*2*Math.PI/slices;
                    float x=(float)Math.Cos(t), z=(float)Math.Sin(t);
                    Add(row+(axisX*x+axisZ*z)*r,rgb);
                    if(surface!=0) Mark((float)j/rings,x,z,surface);
                }
                for(int i=0;i<slices;i++)
                {
                    int a=count-slices+i,b=count-slices+(i+1)%slices;
                    if(j==1) Tri(bottom,a,b);
                    else Quad(a-slices,a,b,b-slices);
                }
            }
            int top=Add(center+axisY,rgb);
            if(surface!=0) Mark(1,0,0,surface);
            for(int i=0;i<slices;i++) Tri(top,top-slices+(i+1)%slices,top-slices+i);
        }
        public void Tube(V[] centers,float[] radii,int rgb,int sides=10)
        {
            V x=new V(1,0,0);
            int start=count;
            for(int j=0;j<centers.Length;j++)
            {
                V z=(centers[Math.Min(j+1,centers.Length-1)]-centers[Math.Max(j-1,0)]).Unit;
                V y=V.Cross(z,x).Unit;
                if(y.Magnitude<.5f) y=V.Cross(z,new V(0,1,0)).Unit;
                x=V.Cross(y,z);
                for(int i=0;i<sides;i++)
                {
                    double t=i*2*Math.PI/sides;
                    Add(centers[j]+(x*(float)Math.Cos(t)+y*(float)Math.Sin(t))*radii[j],rgb);
                }
                if(j==0) continue;
                for(int i=0;i<sides;i++)
                {
                    int a=count-sides+i,b=count-sides+(i+1)%sides;
                    Quad(a-sides,b-sides,b,a);
                }
            }
            for(int i=1;i<sides-1;i++)
            {
                Tri(start,start+i+1,start+i);
                Tri(count-sides,count-sides+i,count-sides+i+1);
            }
        }
    }
}
