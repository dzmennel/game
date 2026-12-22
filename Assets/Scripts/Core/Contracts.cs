using System;
namespace Genesis
{
    [Serializable] public struct V
    {
        public float x,y,z;
        public V(float x,float y,float z) { this.x=x; this.y=y; this.z=z; }
        public float Magnitude => (float)Math.Sqrt(x*x+y*y+z*z);
        public V Unit => Magnitude<1e-7f ? new V() : this/Magnitude;
        public static float Dot(V a,V b) => a.x*b.x+a.y*b.y+a.z*b.z;
        public static V Cross(V a,V b) => new V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static V operator /(V a,float b) => a*(1f/b);
        public static V operator -(V a) => new V(-a.x,-a.y,-a.z);
        public static V operator +(V a,V b) => new V(a.x+b.x,a.y+b.y,a.z+b.z);
        public static V operator -(V a,V b) => new V(a.x-b.x,a.y-b.y,a.z-b.z);
        public static V operator *(V a,float b) => new V(a.x*b,a.y*b,a.z*b);
    }
    [Serializable] public class Gene
    {
        public int legs=4,color,pattern; // 0 stripes, 1 spots, 2 marble
        public float size=1,length=1,height=1,tail=1;
        public bool Valid() =>
            legs >= 2 && legs <= 8 && legs % 2 == 0 && color >= 0 && color < 6 && pattern >= 0 && pattern < 3 &&
            size >= .7f && size <= 1.35f && height >= .7f && height <= 1.35f &&
            length >= .7f && length <= 1.35f && tail >= .7f && tail <= 1.35f;
    }
    [Serializable] public class Animal
    {
        public float x,z,yaw,speed,turn,phase,energy=100,growth=1;
        public Gene gene=new Gene();
        public int eaten;
    }
    [Serializable] public class Food { public float x,z,cooldown; }
    [Serializable] public partial class World
    {
        public int seed;
        public float time,day;
        public Animal[] animals;
        public Food[] food;
        public bool autoWalk;
    }
    [Serializable] public class Pose
    {
        public V hip,chest,neck,head,gaze;
        public V[] roots=new V[8],knees=new V[8],feet=new V[8],spine=new V[9],tail=new V[13];
        public float blink,breath,jaw,run,alert;
        public V[] pawForward=new V[8];
        public float[] toePitch=new float[8];
    }
}
