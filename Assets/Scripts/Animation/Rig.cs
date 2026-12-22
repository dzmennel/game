using System;

namespace Genesis
{
    /// Stateful world-space skeleton. Use one rig per animal, stepped after locomotion.
    public sealed class Rig
    {
        public readonly Pose pose = new Pose();
        public static float Stride(Gene g)
        {
            float natural = 1.9f * g.height;
            // Shorter, quicker strides reduce interference between adjacent limbs.
            float spacing = g.legs == 2 ? natural : (g.legs == 4 ? 1.90f : 1.45f) * g.length;
            return Math.Min(natural, Math.Max(1.15f, spacing)) * g.size;
        }

        public static float BoneLength(Gene g) => (.78f*g.height + (g.legs > 4 ? .065f : 0))*g.size;

        const float Tau = 6.2831853f;
        const float Swing = .44f;
        readonly V[] leads = new V[8];
        readonly V[] liftOff = new V[8];
        readonly float[] cycles = new float[8];
        readonly float[] progress = new float[8];
        readonly V[] tangents = new V[12];
        int legs;
        float clock, effort, lean, size, length, height;
        V last;

        static float Sin(float t) => (float)Math.Sin(t);
        static float Cos(float t) => (float)Math.Cos(t);
        static float Limit(float n, float min, float max) => Math.Max(min, Math.Min(max, n));
        static V Mix(V a, V b, float t) => a + (b - a)*t;
        static float Terrain(World w, V point) => w.Height(point.x, point.z);

        public void Step(Animal a, World w, float dt)
        {
            Gene g = a.gene;
            float s = g.size;
            float stride = Stride(g);
            V center = new V(a.x, 0, a.z);
            V forward = new V(Sin(a.yaw), 0, Cos(a.yaw));
            V right = new V(forward.z, 0, -forward.x);
            // Growth and live slider adjustments should not cancel a swing or
            // unpin the standing feet. Replant only after a substantial rebuild.
            float moved = (last-center).Magnitude;
            bool idle = dt == 0 || (a.speed == 0 && Math.Abs(a.turn) < .01f && effort < .01f);
            bool idleEdit = idle && (size != s || length != g.length || height != g.height);
            bool reset = idleEdit || legs != g.legs || moved > stride || (dt == 0 && moved > 0) ||
                         Math.Abs(size-s) > .04f || Math.Abs(length-g.length) > .04f ||
                         Math.Abs(height-g.height) > .04f;
            if (legs == 0) clock = Math.Abs(a.x*.41f + a.z*.79f) % 12f;
            last = center;
            size = s;
            height = g.height;
            length = g.length;
            legs = g.legs;
            clock += dt;
            float response = reset ? 1 : 1 - (float)Math.Exp(-dt*10);
            effort += (Limit(Math.Abs(a.speed)/s*.6f, 0, 1) - effort)*response;
            lean += (Limit(a.turn*.25f, -1, 1) - lean)*response;
            pose.breath = Sin(3.1f*clock);
            float blinkTime = (clock + .27f*Sin(clock*1.3f)) % 4.7f;
            pose.blink = Limit(1 - Math.Abs(blinkTime - 3.1f)*12, 0, 1);

            // Biased pelvis for the biped puts its mass over its only pair of feet.
            float bob = .017f*pose.breath + .043f*effort*Cos(2*a.phase);
            float shift = .043f*effort*Sin(a.phase);
            V origin = center + right*(s*(shift + .06f*lean));
            V hip = origin - forward*(s*length*(legs == 2 ? .3f : .8f));
            V chest = origin + forward*(s*length*.8f) - right*(s*shift*1.5f);
            hip.y = Terrain(w, hip) + s*height*(1.3f + bob);
            chest.y = Terrain(w, chest) + s*height*(1.34f + bob + .022f*pose.breath);

            // First establish all contacts. Lower the torso as a unit if a downhill
            // foothold would otherwise require extending a bone beyond its length.
            float bone = BoneLength(g);
            float drop = 0;
            for (int i = 0; i < legs; ++i)
            {
                float side = (i & 1) == 0 ? -1 : 1;
                float pair = legs == 2 ? 0 : (i/2) / (legs*.5f - 1);
                V root = Mix(hip, chest, pair) + right*(side*.32f*s);
                float flare = legs > 4 ? .11f*height : .25f*Math.Max(height-length, 0);
                float lane = legs <= 4 ? 0 : (i/2 % 2 == 0 ? -.14f : .14f);
                V rest = root + right*(side*(.13f + flare + lane)*s)
                         + forward*((2*pair - 1)*flare*s);
                V foot = Contact(i, rest, center, forward, a, w, dt, reset);
                pose.roots[i] = root;
                pose.feet[i] = foot;
                float dx = root.x - foot.x, dz = root.z - foot.z;
                float reach = (float)Math.Sqrt(Math.Max(0, 3.97f*bone*bone - dx*dx - dz*dz));
                drop = Math.Max(drop, root.y - foot.y - reach);
            }
            hip.y -= drop;
            chest.y -= drop;
            for (int i = 0; i < legs; ++i)
            {
                pose.roots[i].y -= drop;
                // Two-bone IK: knee on the intersection circle of two spheres,
                // pole projected onto its plane. Crowded limbs fold out to the side.
                V axis = pose.feet[i] - pose.roots[i];
                V normal = axis.Unit;
                float bend = legs == 2 ? 1 : 1 - 2*(i/2)/(legs*.5f - 1);
                if (legs > 4) bend *= -1.45f;
                float outwards = legs <= 4 ? .22f + 4*Math.Max(height-length,0) : 2.6f;
                V pole = forward*bend + right*((i & 1) == 0 ? -outwards : outwards);
                V flex = (pole - normal*V.Dot(pole, normal)).Unit;
                float radius = (float)Math.Sqrt(Math.Max(0, bone*bone - .25f*V.Dot(axis,axis)));
                pose.knees[i] = pose.roots[i] + axis*.5f + flex*radius;
            }

            pose.hip = hip;
            pose.chest = chest;
            for (int i = 0; i < pose.spine.Length; ++i)
            {
                float t = i*.125f;
                V v = Mix(hip, chest, t) + right*(s*shift*Sin(t*Tau));
                v.y += s*(.06f+.02f*pose.breath)*Sin(t*Tau*.5f);
                pose.spine[i] = v;
            }
            float scan = .26f*lean + .12f*Sin(1.7f*clock)*(1 - effort);
            pose.neck = chest + forward*(s*(.22f+.08f*effort)) + right*(s*.4f*scan);
            pose.neck.y += s*(.45f - .08f*effort);
            pose.head = pose.neck + forward*(.26f*s) + right*(s*scan);
            pose.head.y += s*(.26f + .046f*Sin(1.9f*clock) - bob*.5f);
            pose.gaze = pose.head + forward*(2*s) + right*(s*(scan*3+.1f*Sin(4.4f*clock)));
            pose.gaze.y += s*(.18f*Sin(1.4f*clock) - .16f);
            Tail(g, w, a.phase, forward, right, dt, reset);
        }

        V Contact(int i, V rest, V center, V forward, Animal a, World w, float dt, bool reset)
        {
            // Adjacent pairs alternate sides, producing trot and tripod patterns.
            float u = a.phase/Tau + ((i + i/2) & 1)*.5f;
            u -= (float)Math.Floor(u);
            float stride = Stride(a.gene);
            V offset = rest - center;
            V velocity = forward*a.speed + new V(offset.z, 0, -offset.x)*a.turn;
            float speed = velocity.Magnitude;
            V lead = velocity * (stride*.265f / Math.Max(speed, size*.75f));
            if (reset)
            {
                leads[i] = lead;
                cycles[i] = u == 0 ? 1 : u;
                progress[i] = 1;
                rest.y = Terrain(w, rest);
                return rest;
            }

            // Limit the horizontal target velocity during a direction reversal.
            V change = lead - leads[i];
            leads[i] += change * Math.Min(1, dt*6*size/Math.Max(.0001f, change.Magnitude));
            V foot = pose.feet[i];
            float dx = foot.x-rest.x, dz = foot.z-rest.z;
            // A tight pivot or a clipped stride can demand a recovery step.
            float error = (float)Math.Sqrt(dx*dx + dz*dz) / stride;
            bool crossing = u < cycles[i];
            float advance = u - cycles[i] + (crossing ? 1 : 0);
            cycles[i] = u == 0 && speed <= .03f ? 1 : u;
            if (progress[i] >= 1 && ((crossing && speed > .03f) || error > .35f))
            {
                liftOff[i] = foot;
                progress[i] = 0;
            }
            if (progress[i] < 1)
            {
                // Drive the arc from phase, finishing the step even if motion stops.
                float t = progress[i] + Math.Max(advance/Swing, dt*2.8f);
                t = Limit(Math.Max(t, (error-.36f)*4), 0, 1);
                progress[i] = t;
                foot = Mix(liftOff[i], rest + leads[i], t*t*(3-2*t));
                float lift = .115f*stride*4*t*(1-t);
                foot.y = Terrain(w, foot) + lift;
                foot = AvoidFeet(i, foot, w, lift, dt);
            }
            return foot;
        }

        // Project only the swinging foot away from occupied landing positions.
        // As it lifts, let it pass over its neighbors rather than sidestepping.
        V AvoidFeet(int i, V foot, World w, float lift, float dt)
        {
            float radius = size*.205f;
            bool corrected = false;
            for (int j = 0; j < legs; ++j)
            {
                if (j == i) continue;
                V other = pose.feet[j];
                V delta = foot - other;
                float radius2 = radius*radius - delta.y*delta.y;
                delta.y = 0;
                float d2 = V.Dot(delta,delta);
                if (d2 >= radius2) continue;
                V before = pose.feet[i] - other;
                before.y = 0;
                V direction = (delta + before*.6f).Unit;
                float y = foot.y;
                foot = other + direction*(float)Math.Sqrt(radius2);
                foot.y = y;
                corrected = true;
            }
            // Bound both the detour and the return to the normal arc.
            V shift = foot - pose.feet[i];
            shift.y = 0;
            float limit = 19*dt*size;
            if (V.Dot(shift,shift) > limit*limit)
                foot = pose.feet[i] + shift.Unit*limit;
            else if (!corrected) return foot;
            foot.y = Terrain(w, foot) + lift;
            return foot;
        }

        void Tail(Gene g, World w, float phase, V forward, V right, float dt, bool reset)
        {
            pose.tail[0] = pose.hip;
            float segment = size*g.tail*2.1f/tangents.Length;
            for (int i = 0; i < tangents.Length; ++i)
            {
                float t = (i+.5f)/tangents.Length;
                float wave = .25f*Sin(2.6f*clock-4*t) + effort*.21f*Sin(phase-4*t);
                V target = right*(wave*t - lean*.27f) - forward;
                target.y = -.13f - .53f*Sin(5*t) + .12f*t*Sin(3*clock-5*t);
                // More lag towards the tip. Filtering directions preserves length.
                float blend = reset ? 1 : 1 - (float)Math.Exp(-dt*(21-16*t));
                V dir = Mix(tangents[i], target.Unit, blend).Unit;
                V start = pose.tail[i];
                V end = start + dir*segment;
                float floor = Terrain(w, end) + .075f*size;
                if (end.y < floor)
                {
                    float y = Limit((floor-start.y)/segment, -1, 1);
                    dir.y = 0;
                    dir = dir.Unit*(float)Math.Sqrt(1-y*y);
                    dir.y = y;
                }
                tangents[i] = dir;
                pose.tail[i+1] = start + dir*segment;
            }
        }
    }
}
