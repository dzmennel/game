using System;
namespace Genesis
{
    public static class HabitatTests
    {
        static V At(Geometry mesh,int idx)
        {
            int i=3*mesh.indices[idx];
            if(i<0 || i>=mesh.count*3) throw new Exception("Habitat index out of bounds");
            return new V(mesh.vertices[i],mesh.vertices[i+1],mesh.vertices[i+2]);
        }

        static void Check(Geometry mesh,World simulation)
        {
            if(mesh.indexCount==0 || mesh.indexCount%3!=0) throw new Exception("Incomplete scenery");
            for(int i=0;i<mesh.indexCount;i+=3)
            {
                V a=At(mesh,i), b=At(mesh,i+1), c=At(mesh,i+2);
                V normal=V.Cross(b-a,c-a);
                if(!(normal.Magnitude>0 && normal.Magnitude<float.PositiveInfinity))
                    throw new Exception("Invalid habitat triangle "+i);
                if(simulation==null) continue;
                var center=(a+b+c)/3;
                if(center.x*center.x+center.z*center.z>46*46) continue;
                if(normal.y<=0) throw new Exception("Inverted ground");
                if(Math.Abs(center.y-simulation.Height(center.x,center.z))>.06f)
                    throw new Exception("Ground mesh and foot height diverged at "+center.x+","+center.z);
            }
        }

        public static void Run()
        {
            var env=new Habitat();
            foreach(int seed in new[]{7319, 175, -9876543, int.MaxValue})
            {
                var w=World.Create(seed);
                int before=w.rng;
                env.Build(w);
                if(w.rng!=before) throw new Exception("Scenery affected simulation RNG");
                Check(env.ground,w);
                Check(env.flora,null);
                int n=env.flora.count;
                if(n>165000 || env.flora.indexCount>480000) throw new Exception("Forest mesh budget exceeded");
                bool tall=false;
                for(int i=0;i<n;i++)
                {
                    float x=env.flora.vertices[3*i],z=env.flora.vertices[3*i+2];
                    float height=env.flora.vertices[3*i+1]-w.Height(x,z);
                    if(height>5) tall=true;
                    if(x*x+z*z<9 && height>1) throw new Exception("Opening clearing obstructed");
                }
                if(!tall) throw new Exception("Forest canopy missing");
                float[] positions=(float[])env.flora.vertices.Clone();
                float[] colors=(float[])env.flora.colors.Clone();
                env.Build(w);
                if(n!=env.flora.count) throw new Exception("Scenery accumulated on reload");
                for(int i=0;i<n*3;i++)
                    if(positions[i]!=env.flora.vertices[i] || colors[i]!=env.flora.colors[i]) throw new Exception("Scenery changed after reload");
            }
        }
    }
}
