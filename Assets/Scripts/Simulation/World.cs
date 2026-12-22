using System;

namespace Genesis
{
    public partial class World
    {
        public int rng;
        const int Population = 8, Patches = 45;
        const float MapRadius = 46, Tau = (float)(2 * Math.PI);

        // Keep the random cursor in the snapshot so mutations resume in sequence.
        float Next()
        {
            rng = unchecked(rng * 1664525 + 1013904223);
            return ((uint)rng >> 8) * (1f / 16777216);
        }

        static float Limit(float value, float low, float high) => Math.Min(high, Math.Max(low, value));
        static float Sin(float x) => (float)Math.Sin(x);
        static float Cos(float x) => (float)Math.Cos(x);
        static float Sqrt(float x) => (float)Math.Sqrt(x);

        public static float Stream(float z) => -9 + 2 * Sin(z * .12f) - .9f * Sin(z * .24f);

        public float Height(float x, float z)
        {
            // Isolate the river bed from hill noise so its channel stays connected.
            float bank = Limit(Math.Abs(x - Stream(z)) / 4.8f, 0, 1);
            float ramp = bank * bank * (3 - 2 * bank);
            float envelope = Limit((x*x + z*z) / 400, 0, 1);
            float phase = (seed & 65535) * .0031f;
            float hills = .52f * Sin(.15f*x + phase) * Cos(.12f*z - phase)
                        + .24f * Cos(.21f*x + .17f*z + (seed >> 16) * .007f);
            return -.52f + 1.52f * ramp + hills * envelope * ramp * ramp;
        }

        public static World Create(int seed)
        {
            var w = new World
            {
                seed = seed, rng = seed, day = .42f,
                animals = new Animal[Population], food = new Food[Patches]
            };
            w.animals[0] = new Animal();
            for (int i = 1; i < Population; ++i)
            {
                var a = new Animal();
                w.Spawn(i < 4 ? 8 : 16, i < 4 ? 15 : 35, out a.x, out a.z);
                a.yaw = w.Next() * Tau;
                a.energy = 40 + 60 * w.Next();
                a.gene.color = 1 + (i - 1) % 5;
                a.gene.pattern = (i + (int)((uint)seed % 3)) % 3;
                a.gene.legs = 2 + 2 * (i % 4);
                a.gene.size = .73f + .32f * w.Next();
                a.gene.height = .8f + .4f * w.Next();
                a.gene.length = .8f + .4f * w.Next();
                a.gene.tail = .75f + .55f * w.Next();
                w.animals[i] = a;
            }
            for (int i = 0; i < Patches; ++i)
            {
                var patch = new Food();
                w.Spawn(i < 8 ? 3 : 9, i < 8 ? 9 : 42, out patch.x, out patch.z);
                w.food[i] = patch;
            }
            return w;
        }

        void Spawn(float min, float max, out float x, out float z)
        {
            float r = Sqrt(min * min + Next() * (max * max - min * min));
            float angle = Next() * Tau;
            x = Sin(angle) * r;
            z = Cos(angle) * r;
            if (Height(x, z) < .25f) x = -x;
        }

        static float Vary(float value, float delta)
        {
            float result = value + delta;
            return result < .7f || result > 1.35f ? value - delta : result;
        }

        public void Mutate()
        {
            var g = animals[0].gene;
            float change = (.08f + .14f * Next()) * (Next() < .5f ? 1 : -1);
            switch ((int)(Next() * 6))
            {
                case 0: g.legs = g.legs == 2 ? 4 : g.legs == 8 ? 6 : g.legs + Math.Sign(change) * 2; break;
                case 1: g.size = Vary(g.size, change); break;
                case 2: g.height = Vary(g.height, change); break;
                case 3: g.length = Vary(g.length, change); break;
                case 4: g.tail = Vary(g.tail, change); break;
                default:
                    // Keep the old pigment roll and cursor. Its fractional part
                    // chooses one of the two alternate markings.
                    float pigment = Next() * 5;
                    g.color = (g.color + 1 + (int)pigment) % 6;
                    g.pattern = (g.pattern + (pigment - (int)pigment < .5f ? 1 : 2)) % 3;
                    break;
            }
        }

        internal static bool ValidAnimal(Animal a) => a?.gene?.Valid()==true &&
                    a.x*a.x + a.z*a.z <= 46.01f * 46.01f && Math.Abs(a.yaw) <= Tau &&
                      a.speed >= 0 && a.speed <= 8 && Math.Abs(a.turn) <= 8 &&
                      a.phase >= 0 && a.phase < float.PositiveInfinity && a.eaten >= 0 &&
                      a.energy >= 0 && a.energy <= 100 && a.growth >= 0 && a.growth <= 1;

        public bool Valid()
        {
            if (!ValidCamp() || animals == null || animals.Length != Population || food == null || food.Length != Patches ||
                !(day >= 0 && day < 1 && time >= 0 && time < float.PositiveInfinity)) return false;
            if(hunt==null)hunt=new Hunt();
            if(supplies==null)supplies=new Supplies();
            if(!hunt.Valid() || !supplies.Valid())return false;
            foreach (var a in animals) if(!ValidAnimal(a))return false;
            foreach (var p in food)
                if (p == null || !(p.x*p.x + p.z*p.z <= MapRadius*MapRadius && p.cooldown >= 0 && p.cooldown <= 24))
                    return false;
            return true;
        }
    }
}
