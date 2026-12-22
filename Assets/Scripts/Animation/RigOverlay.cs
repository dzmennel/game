namespace Genesis
{
    public sealed class RigOverlay
    {
        public readonly Geometry overlay = new Geometry();
        readonly V[] bone = new V[2];
        readonly float[] thickness = new float[2];
        void Segment(V from,V to)
        {
            bone[0]=from; bone[1]=to;
            overlay.Tube(bone, thickness, 0x5af9e4, 5);
        }
        void Joint(V point,float r)
        {
            overlay.Oval(point,new V(r,0,0),new V(0,r,0),new V(0,0,r),0xffda66,8,5);
        }
        public void Build(Pose p,Gene g)
        {
            overlay.Clear();
            thickness[0]=thickness[1]=g.size*.016f;
            for(int i=1;i<p.spine.Length;i++) Segment(p.spine[i-1],p.spine[i]);
            for(int i=1;i<p.tail.Length;i++) Segment(p.tail[i-1],p.tail[i]);
            Segment(p.chest,p.neck);
            Segment(p.neck,p.head);
            Joint(p.head,.062f*g.size);
            for(int i=0;i<g.legs;i++)
            {
                int index=g.legs==2?0:(i/2)*(p.spine.Length-1)/(g.legs/2-1);
                Segment(p.spine[index],p.roots[i]);
                Segment(p.roots[i],p.knees[i]);
                Segment(p.knees[i],p.feet[i]);
                Joint(p.roots[i],.04f*g.size);
                Joint(p.knees[i],.052f*g.size);
                Joint(p.feet[i],.046f*g.size);
            }
        }
    }
}
