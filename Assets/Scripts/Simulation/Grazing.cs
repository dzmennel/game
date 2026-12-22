using System;

namespace Genesis
{
    public partial class World
    {
        public void Step(float dt, float dx, float dz, bool sprint)
        {
            if (!(dt > 0 && dt <= 10)) return;
            int count = (int)Math.Ceiling(dt * 30);
            dt /= count;
            for (int tick = 0; tick < count; tick++)
            {
                if(InField && Fallen)return;
                time += dt;
                day = (day + dt / 180) % 1;
                foreach (Food f in food)
                {
                    f.cooldown=Math.Max(0,f.cooldown-dt);
                    if(f.cooldown==0 && FloorAt(f.x,f.z)!=null)f.cooldown=.25f;
                }
                float moveX=dx,moveZ=dz;
                Work(dt,ref moveX,ref moveZ);
                Move(animals[0], dt, moveX, moveZ, sprint && Working<0, autoWalk);
                if(InField){Combat(dt);Sustain(dt,sprint);}
                for (int i = 1; i < animals.Length; ++i)
                {
                    var a = animals[i];
                    Forage(a, i, out float x, out float z);
                    Move(a, dt, x, z, false, false);
                }
            }
        }

        // Blend hunger-driven foraging and roaming with local separation and alignment.
        void Forage(Animal a, int index, out float x, out float z)
        {
            float angle = time * .095f + 2.4f * index;
            x = 19 * Sin(angle) - a.x;
            z = 19 * Cos(angle) - a.z;
            if (a.energy < 84)
            {
                float best = float.MaxValue;
                foreach (var f in food)
                {
                    if (f.cooldown > 0) continue;
                    float dx = f.x - a.x, dz = f.z - a.z;
                    float score = dx*dx + dz*dz;
                    if (score >= best) continue;
                    best = score;
                    x = dx;
                    z = dz;
                }
            }

            float inv = 1 / Math.Max(.1f, Sqrt(x*x + z*z));
            x *= inv;
            z *= inv;
            foreach (var other in animals)
            {
                if (a == other) continue;
                float dx = other.x - a.x, dz = other.z - a.z;
                float d2 = dx*dx + dz*dz;
                // Keep equilibrium distance below the combined feeding reach.
                // Otherwise two small grazers can deadlock over the same patch.
                float spacing = 1.4f * (a.gene.size + other.gene.size);
                if (d2 < spacing * spacing)
                {
                    float push = 2 * (1 - d2 / (spacing * spacing)) / Math.Max(.1f, Sqrt(d2));
                    x -= dx * push;
                    z -= dz * push;
                }
                else if (d2 < 64 && a.energy > 65)
                {
                    x += .16f * Sin(other.yaw) + .015f * dx;
                    z += .16f * Cos(other.yaw) + .015f * dz;
                }
            }
        }

        void Move(Animal a, float dt, float dx, float dz, bool sprint, bool circle, bool predator=false)
        {
            Gene g = a.gene;
            bool active = circle || dx*dx + dz*dz > .0001f;
            float error = active ? (float)Math.Atan2(dx, dz) - a.yaw : 0;
            error %= Tau;
            if (error > Math.PI) error -= Tau;
            if (error < -Math.PI) error += Tau;

            float scale = g.size * Sqrt(g.height);
            bool run = sprint && (circle || a.energy > 0);
            float target = predator ? (run ? 3.48f : 1.65f) : (run ? 4.4f : 2.1f) * scale;
            if (!circle) target *= active ? Math.Max(0, Cos(error)) : 0;
            float angular = circle ? a.speed / 3.5f : Limit(8 * error, -3.8f, 3.8f);
            a.turn += (angular - a.turn) * Math.Min(1, 16 * dt);
            a.yaw = (a.yaw + a.turn * dt) % Tau;
            a.speed += (target - a.speed) * Math.Min(1, 9 * dt);
            if (a.speed < .001f) a.speed = 0;
            float x = a.x + Sin(a.yaw) * a.speed * dt;
            float z = a.z + Cos(a.yaw) * a.speed * dt;
            if(!circle) BlockFence(a,ref x,ref z);
            float radius = Sqrt(x*x + z*z);
            if (radius > MapRadius)
            {
                x *= MapRadius / radius;
                z *= MapRadius / radius;
            }
            float mx = x - a.x, mz = z - a.z;
            float distance = Sqrt(mx*mx + mz*mz);
            a.x = x;
            a.z = z;
            // Turning in place must also step the feet.
            float arc = Math.Abs(a.turn) * dt * (.45f + .5f * g.length) * g.size;
            a.phase += (Math.Max(distance, arc) + .5f * Math.Min(distance, arc)) * Tau / Rig.Stride(g);

            // Gait previews should not exhaust the subject or alter selected size.
            if (circle || predator) return;
            a.energy = Math.Max(0, a.energy - (.2f * dt + distance * (run ? 1.8f : .47f)));
            foreach (var f in food)
            {
                if (f.cooldown > 0) continue;
                float fx = f.x - a.x, fz = f.z - a.z;
                if (fx*fx + fz*fz > 1.21f * g.size * g.size) continue;
                f.cooldown = 24;
                a.energy = Math.Min(100, a.energy + 24);
                if(InField && a==animals[0])
                {
                    hunt.health=Math.Min(100,hunt.health+8);
                    supplies.food=Math.Min(100,supplies.food+22);
                    supplies.water=Math.Min(100,supplies.water+4);
                }
                ++a.eaten;
                a.growth += .2f;
                if (a.growth >= 1)
                {
                    g.size = Math.Min(1.35f, g.size + .025f);
                    a.growth = 0;
                }
            }
        }
    }
}
