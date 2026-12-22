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
        readonly V[] pawStart = new V[8];
        readonly float[] timing = new float[8];
        readonly V[] leads = new V[8];
        readonly V[] liftOff = new V[8];
        readonly float[] cycles = new float[8];
        readonly float[] progress = new float[8];
        readonly V[] tangents = new V[12];
        int legs, eaten, floorRevision;
        float speed, load, breathClock, pantClock, biteAge=1, looking, feeding;
        readonly float[] weight = new float[8];
        float clock, effort, lean, size, length, height;
        V last;

        static float Sin(float t) => (float)Math.Sin(t);
        static float Cos(float t) => (float)Math.Cos(t);
        static float Limit(float n, float min, float max) => Math.Max(min, Math.Min(max, n));
        static V Mix(V a, V b, float t) => a + (b - a)*t;
        static float Terrain(World w, V point) => w.SurfaceHeight(point.x, point.z);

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
            if (legs == 0)
            {
                clock = Math.Abs(a.x*.41f + a.z*.79f) % 12f;
                breathClock = clock % Tau;
                pantClock = clock % Tau;
            }
            if(floorRevision!=w.FloorRevision)
            {
                floorRevision=w.FloorRevision;
                reset=true;
            }
            last = center;
            size = s;
            height = g.height;
            length = g.length;
            legs = g.legs;
            clock += dt;
            float response = reset ? 1 : 1 - (float)Math.Exp(-dt*10);
            // The hips push forward under acceleration. The shoulders absorb braking.
            float pace = a.speed/(s*(float)Math.Sqrt(height));
            float acceleration = dt > 0 && !reset ? (pace-speed)/dt : 0;
            speed = pace;
            load += (Limit(acceleration*.06f, -1, 1)-load)*response;
            effort += (Limit(pace*.39f + .13f*Math.Abs(a.turn), 0, 1) - effort)*response;
            lean += (Limit(a.turn*.25f, -1, 1) - lean)*response;
            pose.run += (Limit((pace-2.2f)/1.9f,0,1)-pose.run)*response;
            float run = pose.run;

            // Idle breaths are slower. Preserve phase on gait changes.
            breathClock = (breathClock + dt*(2.45f + 2.4f*effort + 2.8f*run)) % Tau;
            pose.breath = Sin(breathClock+.22f*Sin(clock*1.11f));
            float blinkTime = (clock + .27f*Sin(clock*1.3f)) % 4.7f;
            pose.blink = Limit(1 - Math.Abs(blinkTime - 3.1f)*12, 0, 1);
            if (!reset && a.eaten > eaten) biteAge=0;
            eaten = a.eaten;
            biteAge += dt;
            float bite = Limit(1-Math.Abs(biteAge-.21f)*4.5f,0,1);
            float biteLean = Limit(1-Math.Abs(biteAge-.22f)*2.5f,0,1);
            pantClock = (pantClock+dt*(6.5f+6*run)) % Tau;
            pose.jaw = Limit(.08f+.055f*pose.breath+run*(.32f+.16f*Sin(pantClock))
                             +bite+.24f*Limit(1-biteAge,0,1)*Sin(19*biteAge),0,1);
            pose.alert = Limit(.65f*Sin(.93f*clock)+.55f*Sin(2.13f*clock-.76f),0,1)*(1-effort);

            // Opposite hips and shoulders carry the load at a walk. At speed the
            // spine extends, the shoulders drop and the haunches drive both ends.
            bool player=w.InField && a==w.animals[0];
            float lap=player && w.Sip>0?Limit(Math.Min((1.8f-w.Sip)*1.75f,w.Sip*2.7f),0,1):0;
            lap=lap*lap*(3-2*lap);
            float chew=player?Sin(w.Chew*2.3271f):0;
            float cycle = a.phase;
            float bob = .019f*pose.breath - (.037f+.036f*run)*effort*Cos(2*cycle-.47f);
            float shift = (legs==2?.087f:.049f)*effort*Sin(cycle+.19f);
            // Counter-rotate the shoulder and pelvic girdles as weight passes
            // from one diagonal to the next. Feet stay fixed in world space.
            float twist=effort*(.044f+.022f*run)*Sin(cycle-.39f);
            float flexion = .051f*run*Cos(2*cycle+.62f);
            float bias = .046f*load + .028f*biteLean+.092f*lap;
            V origin = center + right*(s*(shift + .081f*lean));
            V hip = origin - forward*(s*length*((legs == 2 ? .3f : .8f)-bias-flexion));
            V chest = origin + forward*(s*length*(.8f+bias-flexion)) - right*(s*shift*1.5f);
            hip.y = Terrain(w, hip) + s*height*(1.285f + bob - .045f*load - .037f*run);
            chest.y = Terrain(w, chest) + s*height*(1.325f + bob + .027f*pose.breath + .045f*load
                          - .118f*run - .112f*biteLean - .32f*lap + .034f*effort*Sin(2*cycle));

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
                root+=forward*(side*(1-2*pair)*twist*s);
                V foot = Contact(i, rest, center, forward, a, w, dt, reset);
                // Compress the supporting shoulder, lift the one in recovery.
                float swing = Sin(Tau*.5f*progress[i]);
                weight[i] += (swing-weight[i])*response;
                root.y += s*height*(.068f*weight[i] - side*.072f*lean);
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
                float outwards = legs <= 4 ? .37f + 4*Math.Max(height-length,0) : 2.6f;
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
                float arch = Sin(t*Tau*.5f);
                v += right*(s*arch*(.072f*lean+.038f*effort*Sin(cycle-3*t)));
                v.y += s*(.079f+.029f*pose.breath+flexion*1.8f)*arch;
                pose.spine[i] = v;
            }
            Head(a,w,forward,right,response,bob,biteLean);
            if(lap>0 || chew>0)
            {
                float pulse=.5f+.5f*Sin(w.Sip*18);
                V change=forward*(s*(lap*.25f-chew*.12f));
                change.y=lap*(.52f+.095f*pulse-pose.head.y)+chew*.1f*Sin(clock*19);
                pose.head+=change;
                pose.neck+=change*.49f;
                pose.gaze+=change-new V(0,lap*.94f,0);
                pose.jaw=Limit(pose.jaw+lap*(.15f+.44f*pulse)+chew*(.44f+.32f*Sin(clock*19)),0,1);
            }
            if (a==w.animals[0] && w.Swing>0)
            {
                // Brace, cock the neck and snap down on contact.
                float t=w.Swing;
                float cock=Sin(Math.Min(1,t/.48f)*(float)Math.PI);
                float strike=Limit(1-Math.Abs(t-.55f)*4.5f,0,1);
                strike=strike*strike*(3-2*strike);
                V offset=forward*(s*(.33f*strike-.24f*cock));
                offset.y=s*(.22f*cock-.78f*strike);
                pose.neck+=offset*.48f;
                pose.head+=offset;
                pose.gaze+=offset;
                pose.gaze.y-=strike*1.1f*s;
                pose.jaw=Limit(pose.jaw+cock*.75f,0,1);
                pose.blink=Math.Max(pose.blink,strike*.82f);
            }
            if(w.InField && (a==w.animals[0] || a==w.hunt.beast))
            {
                bool enemy=a==w.hunt.beast;
                var h=w.hunt;
                float cock=enemy?Sin((h.windup/World.Warning)*(float)Math.PI):Limit((h.bite-.53f)*4,0,1);
                float strike=enemy?(h.windup>0?Limit(1-h.windup/.17f,0,1):Limit((h.cooldown-1.11f)*3.3f,0,1)):
                    Limit(1-Math.Abs(h.bite-.49f)*6,0,1);
                strike=strike*strike*(3-2*strike);
                float flinch=enemy?h.stagger:h.hurt;
                bool collapse=!enemy && w.Fallen;
                float roar=enemy?0:Sin(h.roar*(float)Math.PI);
                float brace=enemy?cock*.14f:cock*.066f;
                V settle=new V(0,s*(.13f*roar-brace-.1f*flinch),0);
                for(int i=0;i<pose.spine.Length;i++)pose.spine[i]+=settle*(i*.125f);
                pose.chest+=settle;
                V motion=forward*((.54f*strike-.21f*cock-.37f*flinch-.24f*roar)*s);
                motion.y=(.17f*cock-.44f*strike-.24f*flinch+.47f*roar)*s;
                pose.neck+=motion*.54f;
                pose.head+=motion;
                pose.gaze+=motion;
                pose.gaze.y+=s*(roar*1.6f-strike*.41f);
                pose.jaw=Limit(pose.jaw+cock*.96f+strike*.23f+roar*1.25f,0,1);
                if(collapse)
                {
                    V fallOffset=new V(0,.84f*s*g.height,0);
                    for(int i=0;i<pose.spine.Length;i++)pose.spine[i]-=fallOffset;
                    for(int i=0;i<g.legs;i++){pose.roots[i]-=fallOffset;pose.knees[i]-=fallOffset*.59f;}
                    pose.chest-=fallOffset;pose.hip-=fallOffset;pose.neck-=fallOffset*1.24f;pose.head-=fallOffset*1.54f;
                    pose.gaze-=fallOffset*2;pose.blink=1;
                }
            }
            Tail(g, w, cycle, forward, right, dt, reset);
        }

        void Head(Animal a, World w, V forward, V right, float response, float bob, float biteLean)
        {
            // Track fruit in front before reaching it. Keep the visual reaction
            // local to the skeleton so previewing a creature never consumes food.
            float aim = 0, lower = 0, nearest = 3.1f*size;
            bool dueling=w.InField && w.Fighting && (a==w.animals[0] || a==w.hunt.beast);
            if(dueling)
            {
                var other=a==w.animals[0]?w.hunt.beast:w.animals[0];
                var delta=new V(other.x-a.x,0,other.z-a.z);
                aim=Limit(V.Dot(delta,right)*.26f,-.5f,.5f);
            }
            else if (!w.autoWalk && effort>.02f)
            {
                foreach (Food f in w.food)
                {
                    if (f.cooldown > 0) continue;
                    V delta = new V(f.x-a.x,0,f.z-a.z);
                    float ahead = V.Dot(delta,forward);
                    float lateral = V.Dot(delta,right);
                    if (ahead<.1f || ahead>=nearest || Math.Abs(lateral)>1.3f*size) continue;
                    nearest=ahead;
                    aim=Limit(lateral/size,-1,1)*.43f;
                    lower=Limit(1.7f-ahead/(2*size),0,1);
                }
            }
            float idle = dueling?0:1-effort;
            float sniff = idle*Limit(1.35f*Sin(clock*1.55f-2),0,1);
            float scan = idle*(.16f*Sin(.84f*clock)+pose.alert*.22f*Cos(2.1f*clock));
            float lead=Limit(a.turn*.16f,-.37f,.37f)*(1-.65f*effort);
            looking += (scan+aim+.38f*lean+lead-looking)*response;
            feeding += (Math.Max(lower,biteLean)-feeding)*response;
            float dip = feeding*.68f + sniff*(.23f+.035f*Sin(14*clock)) + .205f*pose.run;
            float stretch = effort*.075f + .108f*pose.run + .083f*biteLean;
            pose.neck = pose.chest + forward*(size*(.22f+stretch)) + right*(size*.36f*looking);
            pose.neck.y += size*(.435f - .51f*dip - .07f*effort + .087f*pose.alert);
            pose.head = pose.neck + forward*((.26f+stretch*.56f)*size) + right*(size*.83f*looking);
            pose.head.y += size*(.26f - .49f*dip + .042f*Sin(1.9f*clock) - bob*.68f);
            pose.gaze = pose.head + forward*(2*size) + right*(size*(looking*3+.19f*lean));
            pose.gaze.y += size*(.14f*Sin(1.4f*clock)-.16f - 1.24f*feeding - sniff*.77f + pose.alert*.48f);
        }

        static V SlopeDirection(World w, V foot, V forward)
        {
            V step = forward*.12f;
            forward.y = (Terrain(w,foot+step)-Terrain(w,foot-step))/.24f;
            return forward.Unit;
        }

        V Contact(int i, V rest, V center, V forward, Animal a, World w, float dt, bool reset)
        {
            // A four-beat lateral walk converges to a diagonal trot. Longer
            // bodies use a travelling ripple between adjacent pairs of legs.
            float lag = legs == 4 ? .23f : .047f;
            float target = lag*(i/2)*(1-pose.run);
            float step = reset ? target : Limit(target-timing[i],-dt*.6f,dt*.6f);
            timing[i] = reset ? target : timing[i]+step;
            float u = a.phase/Tau + ((i + i/2) & 1)*.5f + timing[i];
            u -= (float)Math.Floor(u);
            float stride = Stride(a.gene);
            V offset = rest - center;
            V velocity = forward*a.speed + new V(offset.z, 0, -offset.x)*a.turn;
            float speed = velocity.Magnitude;
            V lead = velocity * (stride*(.265f+.033f*(1-pose.run)*Limit((length-.75f)*5,0,1)) / Math.Max(speed, size*.75f));
            if (reset)
            {
                leads[i] = lead;
                cycles[i] = u == 0 ? 1 : u;
                progress[i] = 1;
                rest.y = Terrain(w, rest);
                weight[i] = pose.toePitch[i] = 0;
                pose.pawForward[i] = SlopeDirection(w,rest,forward);
                return rest;
            }

            // Limit the horizontal target velocity during a direction reversal.
            V change = lead - leads[i];
            leads[i] += change * Math.Min(1, dt*6*size/Math.Max(.0001f, change.Magnitude));
            V foot = pose.feet[i];
            float dx = foot.x-rest.x, dz = foot.z-rest.z;
            // A tight pivot or a clipped stride can demand a recovery step.
            float error = (float)Math.Sqrt(dx*dx + dz*dz) / stride;
            bool crossing = u < cycles[i]-.5f;
            float advance = Limit(u - cycles[i] + (crossing ? 1 : 0),0,.4f);
            cycles[i] = u == 0 && speed <= .03f ? 1 : u;
            if (progress[i] >= 1 && ((crossing && speed > .03f) || error > .35f))
            {
                liftOff[i] = foot;
                pawStart[i] = pose.pawForward[i];
                progress[i] = 0;
            }
            if (progress[i] < 1)
            {
                // Drive the arc from phase, finishing the step even if motion stops.
                float duration = .409f+.068f*pose.run;
                float t = progress[i] + Math.Max(advance/duration, dt*2.8f);
                t = Limit(Math.Max(t, (error-.36f)*4), 0, 1);
                progress[i] = t;
                float smooth = t*t*(3-2*t);
                // Raise the wrist early, fold the paw, then reach and level it.
                float arc = 4*t*(1-t);
                float lift = (.102f+.066f*pose.run)*stride*arc*(1.19f-.38f*t);
                // Predict the remaining travel so the landing point stops moving
                // as the paw comes down, even though its shoulder moves on.
                float leadTime = duration*(1-t)*stride/Math.Max(speed, size*.75f);
                V forecast = velocity*(leadTime*(1-Math.Min(1,Math.Abs(a.turn)*.35f)));
                foot = Mix(liftOff[i], rest + leads[i]+forecast, smooth);
                foot.y = Terrain(w, foot) + lift;
                foot = AvoidFeet(i, foot, w, lift, dt);
                pose.toePitch[i] = arc*(1.36f*t-.83f);
                pose.pawForward[i] = Mix(pawStart[i],SlopeDirection(w,foot,forward),smooth).Unit;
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
                float wave = .29f*Sin(2.6f*clock-4*t) + effort*.46f*Sin(phase-4*t)
                             + .55f*pose.alert*Sin(7*clock-5*t);
                V target = right*(wave*t - lean*.27f) - forward;
                target.y = -.13f - (.53f-.35f*pose.run)*Sin(5*t) + .14f*t*Sin(3*clock-5*t)
                           + .28f*pose.alert*t + .105f*effort*Sin(phase-3*t);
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
