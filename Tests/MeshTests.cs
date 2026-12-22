using System;
using System.Collections.Generic;

namespace Genesis
{
    public static class MeshTests
    {
        static V Vertex(Geometry g,int i)
        {
            if (i<0 || i>=g.count) throw new Exception("Mesh index out of range");
            return new V(g.vertices[i*3],g.vertices[i*3+1],g.vertices[i*3+2]);
        }

        static void VerifyMesh(Geometry g,Animal a,bool high)
        {
            if (g.count<500 || g.count>(high?16000:3000) || g.indexCount%3!=0 || g.indexCount<3*g.count)
                throw new Exception("Unexpected creature geometry budget");
            for (int j=0;j<g.count*3;j++)
                if (!(g.colors[j]>=0 && g.colors[j]<=1)) throw new Exception("Invalid vertex color");

            V center=new V(a.x,0,a.z);
            for (int i=0;i<g.count;i++)
                if (!((Vertex(g,i)-center).Magnitude<12)) throw new Exception("Invalid vertex position");

            // A closed, consistently wound surface has exactly one reverse
            // half-edge for every oriented edge, even at the end caps.
            var edges=new HashSet<(int,int)>();
            double volume=0;
            for (int j=0;j<g.indexCount;j+=3)
            {
                int u=g.indices[j], v=g.indices[j+1], w=g.indices[j+2];
                V p=Vertex(g,u), q=Vertex(g,v), r=Vertex(g,w);
                V normal=V.Cross(q-p,r-p);
                if (!(normal.Magnitude>0)) throw new Exception("Degenerate skin triangle "+j/3);
                volume+=V.Dot(normal,p-center)/6;
                if (!edges.Add((u,v)) || !edges.Add((v,w)) || !edges.Add((w,u)))
                    throw new Exception("Duplicate triangle edge");
            }
            foreach (var (u,v) in edges)
                if (!edges.Contains((v,u))) throw new Exception("Open seam");
            if (!(volume>0)) throw new Exception("Inward facing skin");
        }

        public static void Run()
        {
            var mesh=new BioMesh();
            var world=World.Create(99);
            var rig=new Rig();
            var a=world.animals[0];
            int previousCount=0;
            foreach (int legs in new[]{2,4,6,8})
            {
                a.gene.legs=legs;
                foreach (float size in new[]{.7f,1.35f})
                {
                    a.gene.size=a.gene.height=size;
                    a.gene.tail=a.gene.length=2.05f-size;
                    for (int i=0;i<21;i++)
                    {
                        world.Step(1f/60,1,0,true);
                        rig.Step(a,world,1f/60);
                    }
                    rig.pose.blink=size<1 ? 0 : 1;
                    foreach (bool high in new[]{false,true})
                    {
                        mesh.Build(a,rig.pose,high);
                        VerifyMesh(mesh.geo,a,high);
                    }
                }
                if (mesh.geo.count<=previousCount) throw new Exception("Additional limbs missing");
                previousCount=mesh.geo.count;
            }

            var g=mesh.geo;
            var oldVertices=(float[])g.vertices.Clone();
            var oldColors=(float[])g.colors.Clone();
            a.gene.color=(a.gene.color+1)%Palette.Colors.Length;
            mesh.Build(a,rig.pose,true);
            int changed=0;
            for (int j=0;j<g.count*3;j++)
            {
                if (oldVertices[j]!=g.vertices[j]) throw new Exception("Color edit moved a vertex");
                if (oldColors[j]!=g.colors[j]) changed++;
            }
            if (changed<g.count/2) throw new Exception("Color edit did not reach skin");
            Articulation(mesh, a, rig.pose);
            for (int pattern=0;pattern<3;pattern++)
            {
                a.gene.pattern=pattern;
                mesh.Build(a,rig.pose,true);
                var markings=g.skin.AsSpan(0,4*g.count).ToArray();
                var surfaces=new HashSet<float>();
                for(int i=3;i<markings.Length;i+=4) surfaces.Add(markings[i]);
                int offset=pattern*16;
                if (!surfaces.IsSupersetOf(new float[]{pattern+1,4+offset,5+offset,6,7,10,11+offset}))
                    throw new Exception("Missing land material");
                for(int step=0;step<40;step++)
                {
                    world.Step(1f/60,1,step<20?1:-1,true);
                    rig.Step(a,world,1f/60);
                    mesh.Build(a,rig.pose,true);
                    if(!g.skin.AsSpan(0,4*g.count).SequenceEqual(markings))
                        throw new Exception("Skin slipped during locomotion");
                }
            }
        }

        static void Articulation(BioMesh mesh, Animal a, Pose p)
        {
            // Hosts retain the index buffer while the pose animates.
            var g=mesh.geo;
            p.jaw=0;
            p.toePitch[0]=0;
            mesh.Build(a,p,true);
            var triangles=g.indices.AsSpan(0,g.indexCount).ToArray();
            var markings=g.skin.AsSpan(0,4*g.count).ToArray();
            var rest=new V[g.count];
            for (int i=0;i<g.count;i++) rest[i]=Vertex(g,i);
            p.jaw=1;
            p.toePitch[0]=.6f;
            mesh.Build(a,p,true);
            VerifyMesh(g,a,true);
            if (rest.Length!=g.count || !g.indices.AsSpan(0,g.indexCount).SequenceEqual(triangles))
                throw new Exception("Animation changed creature topology");
            if (!g.skin.AsSpan(0,4*g.count).SequenceEqual(markings))
                throw new Exception("Jaw or toe marks slipped");
            int lowered=0, flexed=0;
            for (int i=0;i<g.count;i++)
            {
                V v=Vertex(g,i);
                if (rest[i].y-v.y>.12f*a.gene.size && (rest[i]-p.head).Magnitude<a.gene.size) lowered++;
                if ((v-rest[i]).Magnitude>.04f*a.gene.size && (rest[i]-p.feet[0]).Magnitude<.4f*a.gene.size) flexed++;
            }
            if (lowered<150 || flexed<50) throw new Exception("Jaw or claws failed to articulate");
        }
    }
}
