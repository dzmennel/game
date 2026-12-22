using System;

namespace Genesis
{
    public static class MotionTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("BioMotion: " + message);
        }

        public static void Run()
        {
            IdleAndResize();
            Feeding();
            GaitTransition();
            CrowdedLegs();
            ContactStress();
            for (int legs = 2; legs <= 8; legs += 2)
            {
                Traverse(legs, 1, 1, 1, 60);
                Traverse(legs, .7f, .7f, 1.35f, 30);
                Traverse(legs, 1.35f, 1.35f, .7f, 60);
            }
        }

        static void Feeding()
        {
            var w = World.Create(29);
            var a = w.animals[0];
            foreach (Food f in w.food) f.cooldown = 20;
            w.food[0] = new Food { x = .6f, z = 2.8f };
            var rig = new Rig();
            rig.Step(a, w, 0);
            Pose p = rig.pose;
            float aim = 0, dip = 0, opening = 0, rest = p.head.y;
            for (int i = 0; i < 180; i++)
            {
                w.Step(1f/60,0,1,false);
                rig.Step(a,w,1f/60);
                if (a.eaten == 0)
                {
                    aim = Math.Max(aim,p.gaze.x);
                    dip = Math.Max(dip,rest-p.head.y);
                }
                else opening = Math.Max(opening,p.jaw);
            }
            Check(aim>.45f && dip>.38f, "failed to track food");
            Check(a.eaten==1 && opening>.85f && p.jaw<.16f, "missing bite or recovery");
        }

        static void GaitTransition()
        {
            var w = World.Create(31);
            foreach (Food f in w.food) f.cooldown = 20;
            var a = w.animals[0];
            var rig = new Rig();
            rig.Step(a,w,0);
            var p = rig.pose;
            float walkLift = 0, runLift = 0, fold = 0, extend = 0;
            int independent = 0, diagonal = 0;
            for (int i = 0; i < 480; i++)
            {
                w.Step(1f/60,0,1,i>=240);
                rig.Step(a,w,1f/60);
                if (i%240<120) continue; // Wait for the gait to settle.
                int mask = 0;
                for (int j = 0; j < 4; j++)
                {
                    V foot = p.feet[j];
                    float lift = foot.y - w.Height(foot.x,foot.z);
                    if (lift>.01f) mask |= 1<<j;
                    if (i<240) walkLift = Math.Max(walkLift,lift);
                    else runLift = Math.Max(runLift,lift);
                    Check(Math.Abs(p.pawForward[j].Magnitude-1)<.001f, "invalid paw direction");
                    Check(lift>0 || p.toePitch[j]==0, "rolled paw during support");
                    fold = Math.Min(fold,p.toePitch[j]);
                    extend = Math.Max(extend,p.toePitch[j]);
                }
                if (i<240 && mask!=0 && (mask&(mask-1))==0) independent++;
                if (i>=240 && (mask==6 || mask==9)) diagonal++;
            }
            Check(independent>15 && diagonal>75, "walk and trot timing");
            Check(runLift>walkLift*1.35f && fold<-.25f && extend>.08f, "swing mechanics");
        }

        static void IdleAndResize()
        {
            var w = World.Create(7);
            var a = w.animals[0];
            var r = new Rig();
            r.Step(a, w, 0);
            Pose p = r.pose;
            V tip = p.tail[12], gaze = p.gaze, foot = p.feet[0];
            float wag = 0, blink = 0, gazeChange = 0, breath = 0;
            for (int frame = 0; frame < 300; ++frame)
            {
                r.Step(a, w, 1f/60);
                Check((p.feet[0]-foot).Magnitude == 0, "idle foot sliding");
                wag = Math.Max(wag, (p.tail[12]-tip).Magnitude);
                gazeChange = Math.Max(gazeChange, (p.gaze-gaze).Magnitude);
                blink = Math.Max(blink, p.blink);
                breath = Math.Max(breath, p.breath);
            }
            Check(wag > .1f && gazeChange > .1f && blink > .7f && breath > .95f, "idle layers");
            a.gene.legs = 8;
            a.gene.size = 1.35f;
            r.Step(a, w, 0);
            Check(p.feet[7].x > p.feet[6].x && p.feet[7].z > p.feet[1].z, "rebuild after editing");
            VerifyPose(p, a.gene, w);
            // The inspector may reuse a stationary model at a new location.
            V old = p.feet[7];
            a.x += .2f;
            r.Step(a, w, 0);
            Check(Math.Abs(p.feet[7].x-old.x-.2f) < .0001f, "stale inspector stance");
            VerifyPose(p, a.gene, w);
        }

        // Keep adjacent knee and foot centers separated, even on short bodies.
        static void CrowdedLegs()
        {
            float[] sizes = { .7f, 1, 1.35f };
            for (int n = 4; n <= 8; n += 2)
            foreach (float h in sizes)
            foreach (float l in sizes)
            {
                World w = World.Create(9);
                Animal a = w.animals[0];
                a.gene = new Gene { legs = n, height = h, length = l };
                foreach (Food f in w.food) f.cooldown = 20;
                var rig = new Rig();
                Pose p = rig.pose;
                for (int frame = 0; frame < 220; ++frame)
                {
                    rig.Step(a, w, 1f/60);
                    for (int i = 0; i < n-2; ++i)
                    {
                        Check((p.knees[i+2]-p.knees[i]).Magnitude > .15f, "adjacent knees");
                        Check((p.feet[i+2]-p.feet[i]).Magnitude > .23f, "adjacent feet");
                    }
                    w.Step(1f/60, 0, 1, true);
                }
            }
        }

        enum Route { Growth, Pivot, Bank, Reversal }

        static void ContactStress()
        {
            const float dt = 1f/60;
            float[] dimensions = { .7f, 1, 1.35f };
            int close = 0, pairs = 0;
            foreach (Route route in Enum.GetValues(typeof(Route)))
            for (int n = 2; n <= 8; n += 2)
            foreach (float height in dimensions)
            foreach (float length in dimensions)
            {
                World w = World.Create(81);
                foreach (Food f in w.food) f.cooldown = 20;
                Animal a = w.animals[0];
                if (route == Route.Pivot) a.x = -7; // Turn on the sloping bank.
                var g = new Gene { legs = n, size = .95f, height = height, length = length, tail = 1.35f };
                a.gene = g;
                var rig = new Rig();
                rig.Step(a, w, 0);
                var previous = new V[n];
                Pose p = rig.pose;
                for (int k = 0; k < 360; ++k)
                {
                    Array.Copy(p.feet, previous, n);
                    float angle = 0;
                    if (route == Route.Pivot) angle = 4*(k*dt);
                    if (route == Route.Bank) angle = -1.57f;
                    if (route == Route.Reversal) angle = k%92 < 46 ? -1.5f : 1.5f;
                    w.Step(dt, (float)Math.Sin(angle), (float)Math.Cos(angle), route != Route.Pivot);
                    if (route == Route.Growth && k%30 == 15) g.size += .025f;
                    rig.Step(a, w, dt);
                    VerifyPose(p, g, w);
                    for (int i = 0; i < n; ++i)
                    {
                        V f = p.feet[i], old = previous[i];
                        float step = (f-old).Magnitude/g.size;
                        Check(step < .42f, "foot teleport");
                        if (f.y == w.Height(f.x, f.z) && old.y == w.Height(old.x, old.z))
                            Check(step < .0001f, "planted foot moved");
                        if (route == Route.Growth) continue;
                        for (int j = 0; j < i; ++j)
                        {
                            ++pairs;
                            if ((f-p.feet[j]).Magnitude < .17f*g.size) ++close;
                        }
                    }
                }
            }
            // A tight pivot may briefly bring two feet together. Avoid prolonged
            // overlap without solving that by sliding a supporting foot.
            Check(pairs == 486000 && close < pairs/2000, $"close feet {close}/{pairs}");
        }

        // Sprint across both river banks, turn sharply, walk and come to rest.
        static void Traverse(int legs, float size, float height, float length, int fps)
        {
            World w = World.Create(1234);
            Animal a = w.animals[0];
            a.gene = new Gene { legs = legs, size = size, height = height, length = length, tail = 1.35f };
            a.yaw = -(float)Math.PI/2;
            foreach (Food f in w.food) f.cooldown = 20;
            var rig = new Rig();
            rig.Step(a, w, 0);
            Pose p = rig.pose;
            var previous = new V[legs];
            float dt = 1f/fps;
            int pinned = 0, lifted = 0;
            for (int k = 0; k < 11*fps; ++k)
            {
                Array.Copy(p.feet, previous, legs);
                V head = p.head;
                float t = k*dt;
                float dx = t < 6 ? -1 : t < 8 ? 1 : 0;
                w.Step(dt, dx, t >= 8 && t < 9 ? 1 : 0, t < 6);
                rig.Step(a, w, dt);
                VerifyPose(p, a.gene, w);
                Check((head-p.head).Magnitude < dt*18*size, "head discontinuity");
                for (int i = 0; i < legs; ++i)
                {
                    V f = p.feet[i];
                    float displacement = (f-previous[i]).Magnitude;
                    Check(displacement < dt*32*size, "foot discontinuity");
                    if (t > 10.7f) Check(displacement == 0, "foot still moving after stop");
                    if (k >= 6*fps) continue;
                    if (displacement == 0 && f.y == w.Height(f.x, f.z)) ++pinned;
                    if (f.y > w.Height(f.x, f.z) + .05f*size) ++lifted;
                }
            }
            Check(pinned > 2*fps*legs && lifted > fps*legs, "missing contact or swing phase");
        }

        static void VerifyPose(Pose p, Gene g, World w)
        {
            Check((p.spine[0]-p.hip).Magnitude < .001f && (p.spine[8]-p.chest).Magnitude < .001f,
                "disconnected spine");
            for (int i = 0; i < g.legs; ++i)
            {
                V f = p.feet[i];
                Check(f.y >= w.Height(f.x, f.z) - .0001f, "submerged foot");
                float bone = Rig.BoneLength(g);
                Check(Math.Abs((p.knees[i]-p.roots[i]).Magnitude-bone) < .001f, "thigh length");
                Check(Math.Abs((f-p.knees[i]).Magnitude-bone) < .001f, "shin length");
            }
            for (int i = 1; i < p.tail.Length; ++i)
            {
                float d = (p.tail[i]-p.tail[i-1]).Magnitude;
                Check(Math.Abs(d - 2.1f*g.size*g.tail/12) < .001f, "tail length");
                Check(p.tail[i].y >= w.Height(p.tail[i].x, p.tail[i].z), "tail penetration");
            }
        }
    }
}
