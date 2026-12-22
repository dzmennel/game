using System;

namespace Genesis
{
    public sealed partial class Ocean
    {
        const int FirstHunter = 16, FirstChild = 21, FoodCount = 300;
        const float Tau = (float)(Math.PI * 2);
        const float Invulnerable = 1.4f;
        static readonly int[] Milestones = { 5, 12, 21, 32 };
        static float Sin(float x) => (float)Math.Sin(x);
        static float Cos(float x) => (float)Math.Cos(x);
        static float Root(float x) => (float)Math.Sqrt(x);
        static float Clamp(float x, float min, float max) => Math.Min(max, Math.Max(x, min));
        static float Square(float x, float y) => x*x + y*y;
        static bool Within(float x, float y, float reach) => Square(x,y) <= reach*reach;
        static float Body(int mass) => .83f + .02f*mass;

        // Save the cursor as well as the seed, since eaten grazers respawn elsewhere.
        float Draw()
        {
            rng = unchecked(1664525 * rng + 1013904223);
            return ((uint)rng >> 8) * (1f / 16777216);
        }

        void Scatter(float min, float max, float clearance, out float x, out float y)
        {
            do
            {
                float r = Root(min*min + (max*max - min*min)*Draw());
                float angle = Draw()*Tau;
                x = Cos(angle)*r;
                y = Sin(angle)*r;
            }
            while (Within(x-Clamp(x,0,19), y, clearance));
        }

        public static Ocean Create(int seed, int difficulty)
        {
            if (difficulty < 0 || difficulty > 2) throw new ArgumentOutOfRangeException(nameof(difficulty));
            var w = new Ocean
            {
                seed = seed, rng = seed, difficulty = difficulty,
                food = new SporeFood[FoodCount], cells = new Cell[FirstChild]
            };
            w.cells[0] = new Cell { radius = Body(0) };
            for (int i = 1; i < FirstChild; ++i)
            {
                bool hunter = i >= FirstHunter;
                var c = new Cell
                {
                    kind = hunter ? 2 : 1,
                    radius = hunter ? 1.25f + .3f*w.Draw() : .46f + .21f*w.Draw(),
                    phase = Tau*w.Draw(), angle = Tau*w.Draw()
                };
                w.Scatter(hunter ? 16 : 8, 43, hunter ? 15 : 6, out c.x, out c.y);
                w.cells[i] = c;
            }
            for (int i = 0; i < w.food.Length; ++i)
            {
                var f = new SporeFood();
                // Five spores mark a safe introductory path in the initial heading.
                if (i < 5) f.x = 3 + i*4;
                else w.Scatter(2, 44, 2.35f, out f.x, out f.y);
                w.food[i] = f;
            }
            return w;
        }

        public int Target() => Milestones[Math.Min(level, 3)];

        void Collect(int amount)
        {
            biomass = Math.Min(32, biomass + amount);
            cells[0].radius = Body(biomass);
            energy = Math.Min(100, energy + 8*amount);
            choice = biomass >= Target();
        }

        public bool Evolve(int trait)
        {
            if (trait < 0 || trait >= 4 || !choice || complete || dead) return false;
            ++traits[trait];
            ++level;
            ++offspring;
            choice = false;
            complete = level == 4;
            Cell p = cells[0];
            float angle = p.angle + level*2.4f;
            var child = new Cell
            {
                kind = 3, radius = .47f, angle = p.angle, phase = angle % Tau,
                x = p.x + Cos(angle)*1.9f, y = p.y + Sin(angle)*1.9f
            };
            Constrain(child);
            Array.Resize(ref cells, FirstChild + offspring);
            cells[cells.Length-1] = child;
            health = Math.Min(100, health + 15);
            energy = 100;
            return true;
        }

        // The lab retains a physical trace of every primordial adaptation.
        public Gene Descendant()
        {
            int dominant = 0;
            for (int i = 1; i < 4; ++i)
                if (traits[i] > traits[dominant]) dominant = i;
            return new Gene
            {
                legs = 2 + 2*Math.Min(3, traits[2] + traits[1]),
                color = dominant,
                size = .95f + traits[1]*.09f,
                length = .94f + traits[2]*.09f,
                tail = .94f + traits[0]*.09f,
                height = .94f + traits[3]*.09f
            };
        }

        public bool Valid()
        {
            if (version != 1 || difficulty < 0 || difficulty > 2 ||
                !(time >= 0 && time < float.PositiveInfinity && health >= 0 && health <= 100 &&
                  energy >= 0 && energy <= 100 && hurt >= 0 && hurt <= Invulnerable) ||
                !Within(woundX,woundY,Radius+.001f) || level < 0 || level > 4 || offspring != level ||
                dead != (health == 0) || complete != (level == 4) || (dead && (choice || complete)) ||
                biomass < (level == 0 ? 0 : Milestones[level-1]) || biomass > Math.Min(32, Target()+1) ||
                choice != (!complete && biomass >= Target()) ||
                traits == null || traits.Length != 4 || food == null || food.Length != FoodCount ||
                cells == null || cells.Length != FirstChild + offspring) return false;

            int total = 0;
            foreach (int n in traits)
            {
                if (n < 0 || n > 4) return false;
                total += n;
            }
            if (total != level) return false;
            foreach (var f in food)
                if (f == null || !Within(f.x, f.y, Radius) || !(f.cooldown >= 0 && f.cooldown <= 12))
                    return false;
            for (int i = 0; i < cells.Length; ++i)
            {
                var c = cells[i];
                int kind = i == 0 ? 0 : i < FirstHunter ? 1 : i < FirstChild ? 2 : 3;
                if (c == null || c.kind != kind || !Within(c.x, c.y, Radius+.001f) ||
                    !(Math.Abs(c.bank)<=1 && c.bite>=0 && c.bite<=1 && Math.Abs(c.respiration)<=Tau &&
                      c.flinch>=0 && c.flinch<=1) || !Within(c.vx,c.vy,20) || !(Math.Abs(c.angle) <= Tau && Math.Abs(c.phase) <= Tau &&
                    c.cooldown >= 0 && c.cooldown <= (kind == 1 ? 8 : 0))) return false;
                switch (kind)
                {
                    case 0: if (!(Math.Abs(c.radius-Body(biomass)) < .001f)) return false; break;
                    case 1: if (!(c.radius >= .46f && c.radius <= .671f)) return false; break;
                    case 2: if (!(c.radius >= 1.25f && c.radius <= 1.551f)) return false; break;
                    case 3: if (!(Math.Abs(c.radius-.47f) < .001f)) return false; break;
                }
            }
            return true;
        }
    }
}
