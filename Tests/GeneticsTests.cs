using System;
using System.Text.Json;

namespace Genesis
{
    public static class GeneticsTests
    {
        static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
        static string Encode<T>(T v) => JsonSerializer.Serialize(v, Json);
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Genetics: " + message);
        }

        public static void Run()
        {
            PreviewAndCommit();
            Inheritance();
            LongLineage();
        }

        static void PreviewAndCommit()
        {
            var w = World.Create(732);
            w.Step(.6f, 1, 0, true);
            var player = w.animals[0];
            var partner = w.animals[2];
            string before = Encode(w);
            Gene chosen = w.PreviewChild(2, 1, out int hidden);
            Check(chosen.Valid() && Encode(chosen) == Encode(w.PreviewChild(2, 1)), "preview drift");
            Check(Encode(chosen) != Encode(w.PreviewChild(2, 2)), "identical siblings");
            w.PreviewChild(2, 1).size = 0;
            Check(Encode(w) == before, "preview mutated world");
            void Reject(int mate, int variant)
            {
                try { w.Succeed(mate, variant); }
                catch (ArgumentOutOfRangeException) { return; }
                throw new Exception("Accepted invalid cross");
            }
            Reject(0, 1);
            Reject(8, 0);
            Reject(2, -1);
            Reject(2, 3);
            Check(Encode(w) == before, "invalid cross changed world");

            w.autoWalk = true;
            string original = Encode(player.gene);
            w.Succeed(2, 1);
            var e = w.lineage[0];
            Check(w.generation == 1 && w.ValidLineage() && e.hiddenColor == hidden &&
                  Encode(player.gene) == Encode(chosen) && Encode(e.child) == Encode(chosen) &&
                  Encode(e.parent) == original && Encode(e.mate) == Encode(partner.gene), "wrong child");
            Check(!w.autoWalk && player.energy == 100 && player.eaten == 0 &&
                  player.speed == 0 && player.turn == 0 && player.phase == 0, "newborn state");
            string frozen = Encode(e);
            player.gene.color = (player.gene.color + 1) % 6;
            partner.gene.color = (partner.gene.color + 1) % 6;
            Check(Encode(e) == frozen, "gene edits propagated to lineage");
        }

        static void Inheritance()
        {
            int dominant = 0, recessive = 0;
            for (int seed = 0; seed < 64; ++seed)
            {
                var w = World.Create(seed);
                w.animals[0].gene.color = 1;
                w.animals[1].gene.color = 4;
                w.animals[2].gene.color = 5;
                w.Succeed(1, 0);
                Check(w.animals[0].gene.color == 1 && w.lineage[0].hiddenColor == 4,
                      "first-generation dominance");
                var next = w.PreviewChild(2, 0, out int hidden);
                Check(hidden == 5, "carrier colour");
                if (next.color == 1) ++dominant;
                if (next.color == 4) ++recessive;
                w.animals[0].gene.color = 2;
                Check(w.PreviewChild(2, 0).color == 2, "direct colour override");
            }
            Check(dominant > 0 && recessive > 0 && dominant + recessive == 64, "allele transmission");
        }

        static void LongLineage()
        {
            World w = World.Create(621);
            for (int n = 1; n <= 500; n++)
            {
                w.Step(.2f, 0, 1, false);
                if (n % 3 == 0) w.Mutate();
                w.Succeed(1 + n % 7, n % 3);
                Check(w.Valid() && w.ValidLineage() && w.generation == n, "invalid succession");
                Check(w.lineage.Length == Math.Min(n, 12) && w.lineage[0].generation == n,
                      "history order or retention");
            }
            w.lineage[1].time = w.time + 1;
            Check(!w.ValidLineage(), "accepted future ancestor");
            w.lineage[1].time = w.lineage[0].time;
            w.lineage[0].hiddenColor = 6;
            Check(!w.ValidLineage(), "accepted invalid hidden colour");
        }
    }
}
