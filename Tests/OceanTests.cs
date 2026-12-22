using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Genesis
{
    public static class OceanTests
    {
        const float Frame = 1f/60;
        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
        static string Save(Ocean w) => JsonSerializer.Serialize(w, Options);
        static Ocean Copy(Ocean w) => JsonSerializer.Deserialize<Ocean>(Save(w), Options);

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Ocean: " + message);
        }

        public static void Run()
        {
            IntroAndReplay();
            Survival();
            Interactions();
            LegacyPose();
            TurningAndImpacts();
            BrokenSaves();
            for (int difficulty = 0; difficulty < 3; ++difficulty)
                PlayCampaign(17, difficulty);
        }

        static Ocean Intro(int seed = 81, int difficulty = 1)
        {
            var w = Ocean.Create(seed, difficulty);
            Check(w.Valid() && !w.Evolve(0), "invalid starting state");
            w.Step(6, 1, 0, false);
            Check(w.time >= 4 && w.time < 6 && w.health == 100 && w.biomass == 5 &&
                  w.choice && w.Valid() && w.cells[0].radius > .83f, "intro path");
            return w;
        }

        static void IntroAndReplay()
        {
            var w = Intro();
            string saved = Save(w);
            Check(saved == Save(Intro()) && saved != Save(Intro(-81)), "deterministic seed");
            Check(!w.Evolve(-1) && !w.Evolve(4), "accepted invalid trait");
            w.Step(2, 1, 0, true);
            Check(saved == Save(w), "choice failed to pause");
            var restored = Copy(w);
            foreach (var state in new[] { w, restored })
            {
                Check(state.Evolve(0) && !state.Evolve(1), "spent upgrade twice");
                Check(state.cells.Length == 22 && state.cells[21].kind == 3, "offspring missing");
                state.Step(1, 0, 1, true);
                Check(state.energy < 100 && state.cells[0].vy > 7, "sprint or flagella");
                state.Step(1, 0, 0, false);
                Check(state.Valid(), "invalid restored state");
            }
            Check(Save(w) == Save(restored), "save round trip changed simulation");
        }

        static void Survival()
        {
            var w = Intro(432, 2);
            var armored = Copy(w);
            w.Evolve(3);
            armored.Evolve(1);
            foreach (var state in new[] { w, armored })
            {
                var p = state.cells[0];
                state.time = 7;
                var hunter = state.cells[16];
                hunter.x = p.x + .4f;
                hunter.y = p.y;
                state.Step(Frame, 0, 0, false);
                Check(state.hurt > 1 && state.health < 100, "hunter attack");
                float hp = state.health;
                state.Step(.25f, 0, 0, false);
                Check(state.health >= hp, "invulnerability window");
            }
            Check(w.health > 70 && armored.health > w.health, "photosynthesis or armor");
            w.hurt = 0;
            w.health = 1;
            w.cells[16].x = w.cells[0].x;
            w.cells[16].y = w.cells[0].y;
            w.Step(Frame, 0, 0, false);
            Check(w.dead && w.Valid() && w.health == 0, "death");
            string frozen = Save(w);
            w.Step(2, -1, 0, false);
            Check(!w.Evolve(1) && Save(w) == frozen, "advanced after death");
        }

        static void Interactions()
        {
            var w = Intro();
            w.Evolve(2);
            var p = w.cells[0];
            foreach (var f in w.food) f.cooldown = 12;
            var patch = w.food[10];
            patch.x = p.x + 1.55f;
            patch.y = p.y;
            patch.cooldown = 0;
            w.Step(Frame, 0, 0, false);
            Check(w.biomass == 6 && patch.cooldown == 12, "filter");
            patch.cooldown = Frame;
            patch.x = w.cells[21].x;
            patch.y = w.cells[21].y;
            w.Step(Frame, 0, 0, false);
            Check(w.biomass == 7, "offspring feeding");

            var prey = w.cells[1];
            prey.x = p.x; prey.y = p.y;
            w.Step(Frame, 0, 0, false);
            Check(w.biomass == 9 && prey.cooldown == 8, "prey consumption");
            prey.x = w.cells[16].x;
            prey.y = w.cells[16].y;
            prey.cooldown = 0;
            w.Step(Frame, 0, 0, false);
            Check(w.biomass == 9 && prey.cooldown == 8, "predator ignored grazer");
            w.Step(8.1f, 0, 0, false);
            Check(prey.cooldown == 0 && w.Valid(), "grazer did not respawn");
        }

        // Keyboard-only journey. No state edits, teleports or free upgrades.
        static void PlayCampaign(int seed, int difficulty)
        {
            var w = Intro(seed, difficulty);
            int[] milestones = { 5, 12, 21, 32 };
            for (int i = 0; i < 300 && !w.dead && !w.complete; ++i)
            {
                Check(w.Target() == milestones[w.level] && w.Valid(), "threshold");
                if (w.choice)
                {
                    w = Copy(w);
                    Check(w.Evolve(difficulty) && w.traits[difficulty] == w.level &&
                          w.offspring == w.level, "repeated evolution");
                    continue;
                }
                float x = 0, y = 0, best = float.MaxValue;
                foreach (var f in w.food)
                {
                    if (f.cooldown > 0) continue;
                    float dx = f.x - w.cells[0].x, dy = f.y - w.cells[0].y;
                    float d = dx*dx + dy*dy;
                    if (d >= best) continue;
                    best = d;
                    x = dx;
                    y = dy;
                }
                int horizontal = Math.Abs(x) < .5f*Math.Abs(y) ? 0 : Math.Sign(x);
                int vertical = Math.Abs(y) < .5f*Math.Abs(x) ? 0 : Math.Sign(y);
                w.Step(.3f, horizontal, vertical, false);
            }
            Check(w.complete && w.Valid() && w.level == 4 && w.biomass == 32 &&
                  w.Descendant().Valid() && w.Descendant().color == difficulty, "campaign");
            var final = Save(w);
            w.Step(5, 0, -1, true);
            Check(!w.Evolve(0) && final == Save(w), "advanced beyond final mutation");
        }

        static void LegacyPose()
        {
            var w=Intro();
            var legacy=JsonNode.Parse(Save(w));
            legacy.AsObject().Remove("woundX");
            legacy.AsObject().Remove("woundY");
            foreach(var cell in legacy["cells"].AsArray())
                foreach(string field in new[]{"bite","bank","flinch","respiration"})
                    cell.AsObject().Remove(field);
            var loaded=legacy.Deserialize<Ocean>(Options);
            Check(loaded.Valid() && loaded.choice && loaded.Evolve(0),"1.2 save migration");
            loaded.Step(.3f,0,1,false);
            Check(loaded.cells[0].respiration>0 && loaded.Valid(),"legacy motion failed to restart");
        }

        static void TurningAndImpacts()
        {
            var w=Ocean.Create(9,1);
            Cell p=w.cells[0];
            float peak=0;
            for(int i=0;i<40;i++)
            {
                float heading=p.angle;
                w.Step(Frame,0,1,false);
                Check(Math.Abs(p.angle-heading)<.15f,"angular snap");
                peak=Math.Max(peak,p.bank);
            }
            Check(peak>.38f && p.bank<.12f && p.respiration>0,"turn momentum or breathing");
            var buffer=new float[Ocean.BurstCapacity*3];
            Check(w.Bursts(buffer,0)==0,"spurious blood at spawn");
            var hunter=w.cells[16];
            hunter.x=p.x;
            hunter.y=p.y;
            w.time=7;
            w.Step(Frame,0,0,false);
            Check(p.flinch>0 && hunter.bite>0 && w.Bursts(buffer,0)>0,"missing bite response");
            float x=buffer[0],y=buffer[1];
            w.Step(.4f,1,0,true);
            Check(w.Bursts(buffer,0)>0 && buffer[0]==x && buffer[1]==y && buffer[2]>.2f &&
                Math.Abs(p.x-x)>.1f,"wound trail followed player");
            Check(Copy(w).Valid(),"impact state failed to reload");
            w.Step(1.05f,1,0,true);
            Check(p.flinch==0 && w.hurt==0,"impact failed to subside");
        }

        static void BrokenSaves()
        {
            var w = Intro();
            w.Evolve(0);
            void Reject(Action<Ocean> damage)
            {
                var bad = Copy(w);
                damage(bad);
                Check(!bad.Valid(), "accepted corrupt save");
            }
            Reject(o => o.version++);
            Reject(o => o.cells = null);
            Reject(o => o.cells[0].bite=1.5f);
            Reject(o => o.cells[0].bank=float.NaN);
            Reject(o => o.woundX=87);
            Reject(o => o.cells[1].kind = 2);
            Reject(o => o.cells[0].vx = float.NaN);
            Reject(o => o.cells[0].radius = 1.5f);
            Reject(o => o.cells[21] = null);
            Reject(o => o.traits[0]++);
            Reject(o => o.level = int.MaxValue);
            Reject(o => o.food[0].y = float.PositiveInfinity);
            Reject(o => o.dead = true);
            Reject(o => o.complete = true);
            Reject(o => o.choice = true);
        }
    }
}
