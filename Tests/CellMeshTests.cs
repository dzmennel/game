using System;

namespace Genesis
{
    public static class CellMeshTests
    {
        public static void Run()
        {
            var mesh = new CellMesh();
            var actor = new Cell { x = -26, y = 31, radius = 1.47f };
            int baseline = 0;
            foreach (var traits in new[] {
                new int[4], new[]{4,0,0,0}, new[]{0,4,0,0},
                new[]{0,0,4,0}, new[]{0,0,0,4}, new[]{1,1,1,1} })
            {
                for (int kind = 0; kind < 4; kind++)
                {
                    actor.kind = kind;
                    int[] indices = null;
                    float[] pose = null;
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
                            pose = g.vertices.AsSpan(0, 3*g.count).ToArray();
                        }
                        else if (!triangles.SequenceEqual(indices) || g.vertices.AsSpan(0, 3*g.count).SequenceEqual(pose))
                            throw new Exception("Topology changed or animation stalled");
                    }
                }
            }
        }
    }
}
