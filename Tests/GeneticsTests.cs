using System;
using System.Text.Json;
using System.Text.Json.Nodes;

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
            Markings();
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

        static void Markings()
        {
            var w = World.Create(-7);
            int seen = 0;
            for (int i = 1; i < w.animals.Length; i++)
                seen |= 1 << w.animals[i].gene.pattern;
            Check(seen == 7, "missing wild markings");

            var player = w.animals[0].gene;
            var twin = World.Create(w.seed);
            seen = 0;
            for (int i = 0; i < 128; i++)
            {
                w.Mutate();
                twin.Mutate();
                Check(player.pattern == twin.animals[0].gene.pattern, "nonrepeatable markings");
                seen |= 1 << player.pattern;
            }
            Check(seen == 7, "mutation omitted a marking");
            player.pattern = 1;
            for (int i = 1; i < w.animals.Length; i++) w.animals[i].gene.pattern = 2;
            seen = 0;
            for (int i = 1; i < w.animals.Length; i++)
                for (int variant = 0; variant < 3; variant++)
                    seen |= 1 << w.PreviewChild(i, variant).pattern;
            Check(seen == 6, "markings should come from either parent");

            var chosen = w.PreviewChild(1, 0).pattern;
            w.Succeed(1, 0);
            var history = w.lineage[0];
            Check(history.parent.pattern == 1 && history.mate.pattern == 2 &&
                  history.child.pattern == chosen && w.animals[0].gene.pattern == chosen,
                  "lost markings on succession");
            var snapshot = Snapshot.Capture(w, "Pattern test");
            var copy = JsonSerializer.Deserialize<Snapshot>(Encode(snapshot), Json);
            Check(copy.Valid() && copy.world.lineage[0].child.pattern == chosen, "marking round trip");
            var old = JsonNode.Parse(Encode(snapshot));
            foreach (var animal in old["world"]["animals"].AsArray())
                animal["gene"].AsObject().Remove("pattern");
            foreach (var member in new[] { "parent", "mate", "child" })
                old["world"]["lineage"][0][member].AsObject().Remove("pattern");
            var legacy = old.Deserialize<Snapshot>(Json);
            Check(legacy.Valid() && legacy.world.animals[0].gene.pattern == 0 &&
                  legacy.world.lineage[0].child.pattern == 0, "legacy markings should default to stripes");
            history.parent.pattern = -1;
            Check(!w.ValidLineage(), "invalid ancestor markings");
            w.animals[0].gene.pattern = 3;
            Check(!w.Valid(), "invalid player markings");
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
