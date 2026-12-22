using System;

namespace Genesis
{
    public sealed partial class Ocean
    {
        public void Step(float dt, float dx, float dy, bool sprint)
        {
            if (!(dt > 0 && dt <= 10 && Square(dx,dy) < float.PositiveInfinity)) return;
            int count = (int)Math.Ceiling(dt*60);
            for (int i = 0; i < count && !choice && !dead && !complete; ++i)
                Tick(dt/count, dx, dy, sprint);
        }

        void Tick(float dt, float dx, float dy, bool sprint)
        {
            time += dt;
            hurt = Math.Max(0, hurt-dt);
            foreach (var f in food) f.cooldown = Math.Max(0, f.cooldown-dt);

            Cell p = cells[0];
            bool boost = sprint && Square(dx,dy) > .001f;
            float speed = 4*(1+.18f*traits[0]);
            if (boost) speed *= 1 + .65f*Clamp(energy/12, 0, 1);
            energy = Clamp(energy + dt*((boost ? -22 : 12) + traits[3]*5), 0, 100);
            health = Math.Min(100, health + dt*1.5f*traits[3]);
            Swim(p, dx, dy, speed, dt);
            Feed(p, p.radius+.27f+traits[2]*.55f);
            if (choice) return;

            for (int i = 1; i < cells.Length; ++i)
            {
                Cell c = cells[i];
                if (c.cooldown > 0)
                {
                    c.cooldown = Math.Max(0, c.cooldown-dt);
                    if (c.cooldown == 0)
                    {
                        float angle = Draw()*Tau;
                        c.x = 42*Cos(angle);
                        c.y = 42*Sin(angle);
                        c.vx = c.vy = 0;
                    }
                    continue;
                }
                if (c.kind == 1)
                {
                    Graze(c, dt);
                    if (Within(p.x-c.x, p.y-c.y, p.radius+1) && p.bite<.12f) p.bite=.74f;
                    if (Within(p.x-c.x, p.y-c.y, p.radius+.45f*c.radius))
                    {
                        c.cooldown = 8;
                        p.bite=1;
                        Collect(2);
                    }
                }
                else if (c.kind == 2) Hunt(c, dt);
                else
                {
                    // Young cells swim in a loose orbit and share their food.
                    float angle = time*.85f + (i-FirstChild)*Tau/offspring;
                    float r = p.radius + 1;
                    float x = p.x + Cos(angle)*r - c.x, y = p.y + Sin(angle)*r - c.y;
                    Swim(c, x, y, Math.Min(13, Root(Square(x,y))*3), dt);
                    Feed(c, .85f);
                }
                if (choice || dead) return;
            }
        }

        void Feed(Cell c, float reach)
        {
            foreach (var f in food)
            {
                if (f.cooldown > 0 || !Within(f.x-c.x, f.y-c.y, reach)) continue;
                f.cooldown = 12;
                c.bite=Math.Max(.54f,c.bite);
                Collect(1);
                if (choice) return;
            }
        }

        void Graze(Cell c, float dt)
        {
            // First evade the nearest large cell, then seek a local food patch.
            Cell threat = cells[0];
            float best = Square(c.x-threat.x, c.y-threat.y);
            for (int i = FirstHunter; i < FirstChild; ++i)
            {
                float d = Square(c.x-cells[i].x, c.y-cells[i].y);
                if (d >= best) continue;
                best = d;
                threat = cells[i];
            }
            if (best < 36)
            {
                Swim(c, c.x-threat.x, c.y-threat.y, 2.6f, dt);
                return;
            }
            best = 144;
            SporeFood target = null;
            // Keep the introductory trail intact if the player takes time to explore.
            for (int i = level == 0 ? 5 : 0; i < food.Length; ++i)
            {
                var f = food[i];
                if (f.cooldown > 0) continue;
                float d = Square(f.x-c.x, f.y-c.y);
                if (d >= best) continue;
                best = d;
                target = f;
            }
            if (target == null) Roam(c,dt);
            else
            {
                Swim(c, target.x-c.x, target.y-c.y, 1.75f, dt);
                if (Within(target.x-c.x, target.y-c.y, c.radius+.23f)) target.cooldown = 12;
            }
        }

        void Hunt(Cell c, float dt)
        {
            Cell p = cells[0];
            float range = 8 + 2*difficulty;
            Cell target = null;
            float nearest = range*range;
            for (int i = 0; i < FirstHunter; ++i)
            {
                Cell prey = cells[i];
                if (prey.cooldown > 0 || (i == 0 && (time < 6 || hurt > 0))) continue;
                float d = Square(prey.x-c.x, prey.y-c.y);
                if (d >= nearest) continue;
                nearest = d;
                target = prey;
            }
            if (target == null)
            {
                Roam(c,dt);
                return;
            }

            Swim(c, target.x-c.x, target.y-c.y, 3.05f + difficulty*.55f, dt);
            float dx = target.x-c.x, dy = target.y-c.y;
            if (!Within(dx, dy, .86f*(target.radius+c.radius))) return;
            c.bite=1;
            if (target != p)
            {
                target.cooldown = 8;
                return;
            }

            health = Math.Max(0, health - (difficulty == 0 ? 13 : difficulty == 1 ? 21 : 30)
                                         / (1+.35f*traits[1]));
            dead = health == 0;
            hurt = Invulnerable;
            p.flinch=1;
            woundX=p.x;
            woundY=p.y;
            float recoil = 7 / Math.Max(.01f, Root(Square(dx,dy)));
            p.vx = dx*recoil;
            p.vy = dy*recoil;
            c.vx = -p.vx;
            c.vy = -p.vy;
        }

        void Roam(Cell c, float dt)
        {
            float angle = c.angle + .11f*Sin(c.phase*.5f + c.radius*9);
            Swim(c, Cos(angle)-c.x*.026f, Sin(angle)-c.y*.026f, 1.45f, dt);
        }

        void Swim(Cell c, float dx, float dy, float speed, float dt)
        {
            // A short power stroke and a longer glide. Steering input still wins
            // over drift, and the zero-mean pulse leaves cruising speed intact.
            float thrust = Sin(c.phase*2);
            speed *= 1 + .105f*thrust;
            float scale = speed / Math.Max(.001f, Root(Square(dx,dy)));
            float currentX = .16f*Sin(.17f*c.y + time*.63f);
            float currentY = .16f*Cos(.18f*c.x + time*.52f);
            c.vx += (dx*scale + currentX - c.vx)*dt*8;
            c.vy += (dy*scale + currentY - c.vy)*dt*8;
            c.x += c.vx*dt;
            c.y += c.vy*dt;
            Constrain(c);
            float velocity = Root(Square(c.vx,c.vy));
            float yawRate=0;
            if (velocity > .27f)
            {
                float delta = ((float)Math.Atan2(c.vy,c.vx)-c.angle)%Tau;
                if (delta > Math.PI) delta -= Tau;
                if (delta < -Math.PI) delta += Tau;
                yawRate = Clamp(delta*10,-8.6f,8.6f);
                c.angle = (c.angle + yawRate*dt)%Tau;
            }
            c.bank += (yawRate/8.6f - c.bank)*(1-(float)Math.Exp(-dt*7));
            c.phase = (c.phase + dt*(1.95f + 1.57f*velocity))%Tau;
            c.respiration = (c.respiration + dt*(2.45f+.21f*velocity))%Tau;
            c.bite = Math.Max(0,c.bite-dt*3.1f);
            c.flinch = Math.Max(0,c.flinch-dt*1.9f);
        }

        static void Constrain(Cell c)
        {
            float edge = Radius-c.radius;
            if (Within(c.x,c.y,edge)) return;
            float f = edge / Root(Square(c.x,c.y));
            c.x *= f;
            c.y *= f;
        }
    }
}
