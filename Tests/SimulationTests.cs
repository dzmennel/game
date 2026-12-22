using System;

namespace Genesis
{
    public static class SimulationTests
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Run()
        {
            TerrainAndSeed();
            Movement();
            FoodAndGrowth();
            Mutations();
            Population();
            RejectBrokenState();
        }

        static void TerrainAndSeed()
        {
            World a = World.Create(827), b = World.Create(827), other = World.Create(-9);
            Check(a.Valid() && b.Valid() && other.Valid(), "generated invalid world");
            Check(Math.Abs(a.Height(0, 0) - 1) < .001f, "low spawn");
            Check(a.Height(18, 9) != other.Height(18, 9), "terrain ignored seed");
            Check(a.food[0].x != other.food[0].x, "patch ignored seed");
            for (int i = 0; i < a.food.Length; i++)
            {
                Food p = a.food[i];
                Check(b.food[i].x == p.x && b.food[i].z == p.z, "inconsistent seed");
                Check(a.Height(p.x, p.z) > 0, "submerged food");
            }
            for (int z = -46; z <= 46; z++)
                Check(a.Height(World.Stream(z), z) < 0, "disconnected channel");
        }

        static void Movement()
        {
            World walk = World.Create(3), sprint = World.Create(3);
            var player = walk.animals[0];
            walk.Step(1, 0, 1, false);
            sprint.Step(1, 0, 1, true);
            Check(player.z > 1.7f && player.z < 2.2f && player.x == 0, "walk distance");
            Check(sprint.animals[0].z > 2 * player.z, "sprint ineffective");
            Check(player.phase > 5, "gait stalled");
            walk.Step(2, -1, 0, false);
            Check(player.x < -2, "no steering");
            walk.Step(2, 0, 0, false);
            Check(player.speed == 0, "did not stop");

            var circle = World.Create(33);
            circle.autoWalk = true;
            circle.Step(5, 0, 0, false);
            Check(circle.animals[0].x > 6, "walk preview failed to turn");
            circle.Step(5, 0, 0, false);
            Check(circle.animals[0].x < 1, "walk preview failed to return");
            circle.Step(5, 0, 0, true);
            var subject = circle.animals[0];
            Check(subject.energy == 100 && subject.eaten == 0 && subject.gene.size == 1,
                "preview affected survival progression");
        }

        static void FoodAndGrowth()
        {
            var w = World.Create(77);
            Animal a = w.animals[0];
            a.energy = 35;
            var p = w.food[0];
            p.x = p.z = 0;
            w.Step(.05f, 0, 0, false);
            Check(a.eaten == 1 && a.energy > 58 && a.gene.size > 1, "pickup effects");
            Check(p.cooldown > 23 && a.growth == 0, "pickup state");
            w.Step(.25f, 0, 0, false);
            Check(a.eaten == 1, "double collection");
            p.cooldown = .01f;
            w.Step(.1f, 0, 0, false);
            Check(a.eaten == 2 && a.growth > 0, "regrowth failed");
            a.energy = 0;
            w.Step(.4f, 0, 1, true);
            Check(a.speed < 2.2f && a.energy == 0, "exhausted sprint");
        }

        static void Mutations()
        {
            World w = World.Create(27), twin = World.Create(27);
            Gene g = w.animals[0].gene, t = twin.animals[0].gene;
            for (int i = 0; i < 1000; ++i)
            {
                int legs = g.legs, color = g.color;
                float size = g.size, length = g.length, height = g.height, tail = g.tail;
                w.Mutate();
                twin.Mutate();
                Check(g.legs != legs || g.color != color || g.size != size || g.length != length ||
                      g.height != height || g.tail != tail, "mutation had no effect");
                Check(g.legs == t.legs && g.color == t.color && g.size == t.size && g.length == t.length &&
                      g.height == t.height && g.tail == t.tail, "nonrepeatable mutation");
                Check(w.Valid(), "mutation invalidated state");
            }
        }

        static void Population()
        {
            World w = World.Create(int.MinValue);
            for (int i = 0; i < 180; i++)
            {
                w.Step(1, 0, 1, true);
                Check(w.Valid(), "invalid population or out-of-bounds movement");
            }
            int grazers = 0;
            for (int i = 1; i < w.animals.Length; i++)
                if (w.animals[i].eaten > 0) grazers++;
            Check(grazers >= 6, "grazers not finding food");
            Check(Math.Abs(w.day - .42f) < .002f, "day did not cycle");
        }

        static void RejectBrokenState()
        {
            World w = World.Create(0);
            w.animals[0].gene.legs = 3;
            Check(!w.Valid(), "invalid limb count");
            w.animals[0].gene.legs = 4;
            w.animals[1].phase = float.NaN;
            Check(!w.Valid(), "nonfinite phase");
            w.animals[1].phase = 0;
            w.food[7] = null;
            Check(!w.Valid(), "missing patch");
        }
    }
}
