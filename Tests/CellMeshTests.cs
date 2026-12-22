using System;

namespace Genesis
{
    public static class CellMeshTests
    {
        public static void Run()
        {
            var mesh = new CellMesh();
            var actor = new Cell { x = -26, y = 31, radius = 1.47f };
            // A paused actor must hold its exact pose. In a turn the tail
            // should lag far more than the skull, without a change of heading.
            var swimmer = new Cell { angle = (float)Math.PI, phase = 2, vx = 5 };
            mesh.Build(swimmer, new int[4], true);
            var neutral = mesh.geo.vertices.AsSpan(0, mesh.geo.count*3).ToArray();
            mesh.Build(swimmer, new int[4], true);
            if (!mesh.geo.vertices.AsSpan(0, neutral.Length).SequenceEqual(neutral))
                throw new Exception("Paused cell changed pose");
            swimmer.bank = .87f;
            mesh.Build(swimmer, new int[4], true);
            float swing = 0;
            for (int i = 0; i < neutral.Length; i += 3)
            {
                float shift = Math.Abs(mesh.geo.vertices[i+1]-neutral[i+1]);
                if (neutral[i] < -.5f && shift > .001f)
                    throw new Exception("Bank deformed the skull");
                if (neutral[i] > 2.4f) swing = Math.Max(shift,swing);
            }
            if (swing < 1) throw new Exception("Tail did not follow turn");
            int baseline = 0;
            foreach (var traits in new[] {
                new int[4], new[]{4,0,0,0}, new[]{0,4,0,0},
                new[]{0,0,4,0}, new[]{0,0,0,4}, new[]{1,1,1,1} })
            {
                for (int kind = 0; kind < 4; kind++)
                {
                    actor.kind = kind;
                    int[] indices = null;
                    float[] pose = null, markings = null;
                    for (int step = 0; step < 6; step++)
                    {
                        actor.phase = step;
                        actor.angle = step < 2 ? 2.8f : -step;
                        mesh.Build(actor, traits, kind == 0);
                        var g = mesh.geo;
                        if (g.count < 300 || g.count > (kind == 0 ? 10000 : 1000) ||
                            g.indexCount < 3*g.count || g.indexCount%3 != 0)
                            throw new Exception("Unexpected cell mesh budget");
                        for (int i = 0; i < g.count*3; i++)
                        {
                            float origin = i%3 == 0 ? actor.x : i%3 == 1 ? actor.y : 0;
                            if (!(Math.Abs(g.vertices[i]-origin) < 5*actor.radius &&
                                  g.colors[i] >= 0 && g.colors[i] <= 1))
                                throw new Exception("Invalid cell vertex");
                        }
                        var triangles = g.indices.AsSpan(0, g.indexCount);
                        foreach (int i in triangles)
                            if (i < 0 || i >= g.count) throw new Exception("Invalid cell index");
                        if (step == 0)
                        {
                            if (kind == 0)
                            {
                                if (baseline == 0) baseline = g.count;
                                else if (baseline >= g.count) throw new Exception("Missing adaptation");
                            }
                            indices = triangles.ToArray();
                            markings = g.skin.AsSpan(0,4*g.count).ToArray();
                            if (kind == 0)
                            {
                                int scales=0, fins=0;
                                for (int i=3;i<markings.Length;i+=4)
                                {
                                    if (markings[i]==8) scales++;
                                    if (markings[i]==9) fins++;
                                }
                                if (scales==0 || fins==0) throw new Exception("Missing ocean materials");
                            }
                            pose = g.vertices.AsSpan(0, 3*g.count).ToArray();
                        }
                        else if (!triangles.SequenceEqual(indices) || g.vertices.AsSpan(0, 3*g.count).SequenceEqual(pose))
                            throw new Exception("Topology changed or animation stalled");
                        else if (!g.skin.AsSpan(0,4*g.count).SequenceEqual(markings))
                            throw new Exception("Skin slipped during swimming");
                    }
                }
            }
        }
    }
}
