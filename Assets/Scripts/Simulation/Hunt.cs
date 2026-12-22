using System;

namespace Genesis
{
    // All timers use simulation seconds. A saved wind-up retains its target
    // and remaining time, so loading a checkpoint cannot skip an attack.
    [Serializable] public sealed class Hunt
    {
        public Animal beast=new Animal {
            x=2,z=-13,yaw=-.3f,
            gene=new Gene { legs=6, color=3, pattern=1, length=1.22f, size=1.12f, height=.78f, tail=.76f }
        };
        public float health=100, vitality=100;
        public float alarm, roar, windup, cooldown, bite, hurt, stagger, absent, grace;
        public float targetX,targetZ, packX,packZ;
        public int packWood,packStone,kills;
        public bool siege;
        internal bool HasPack => packWood+packStone>0;

        public bool Valid()
        {
            return World.ValidAnimal(beast) && health>=0 && health<=100 && vitality>=0 && vitality<=100 &&
                alarm>=0 && alarm<=30 && roar>=0 && roar<=1 && windup>=0 && windup<=World.Warning && cooldown>=0 && cooldown<=2 &&
                bite>=0 && bite<=World.BiteTime && hurt>=0 && hurt<=1 && stagger>=0 && stagger<=1 &&
                absent>=0 && absent<=65 && (absent>0)==(vitality==0) && grace>=0 && grace<=10 &&
                packWood>=0 && packWood<=999 && packStone>=0 && packStone<=999 && kills>=0 && kills<1000000 &&
                packX*packX+packZ*packZ<46.1f*46.1f && targetX*targetX+targetZ*targetZ<46.1f*46.1f;
        }
    }

    public partial class World
    {
        public Hunt hunt=new Hunt();
        internal const float Warning=.94f, BiteTime=.82f, DangerRadius=1.62f;
        const float Strike=.49f;
        internal bool Fallen => hunt.health<=0;
        // Stop at muzzle reach so horns and jaws stay readable in profile.
        internal float ReachBite => 2.99f+animals[0].gene.size*(1.60f+.78f*animals[0].gene.length);
        internal float EnemyDistance => Sqrt(Dist2(hunt.beast.x-animals[0].x,hunt.beast.z-animals[0].z));
        internal bool BiteBlocked => Barrier(animals[0],hunt.beast.x,hunt.beast.z,true)>=0;
        internal bool Fighting => hunt.absent<=0 && hunt.alarm>0;
        internal float Splatter {get; private set;}
        internal V Impact {get; private set;}
        internal int ImpactColor {get; private set;}
        internal int EventNumber {get; private set;}
        internal string Report {get; private set;}="";
        void Announce(string text){Report=text;EventNumber++;}

        public string Roar()
        {
            if(!InField || Fallen || hunt.absent>0)return "No predator nearby";
            if(Fighting)return "Ashmaw is already hunting";
            CancelWork();
            hunt.alarm=30;
            hunt.roar=1;
            hunt.grace=0;
            Announce("Your roar drew Ashmaw's attention");
            return "";
        }

        public string Bite()
        {
            if(!InField || Fallen || hunt.absent>0)return "No predator nearby";
            if(hunt.bite>0)return "";
            if(EnemyDistance>ReachBite+.15f)return "Move closer to bite";
            if(BiteBlocked)return "A barrier blocks your bite";
            CancelWork();
            hunt.alarm=15;
            hunt.grace=0;
            hunt.roar=0;
            hunt.bite=BiteTime;
            return "";
        }

        internal int RepairTarget()
        {
            float best=25;
            int id=-1;
            for(int i=0;i<camp.buildings.Length;i++)
            {
                var b=camp.buildings[i];
                float d=Dist2(b.x-animals[0].x,b.z-animals[0].z);
                if(b.damage>0 && d<best){best=d;id=i;}
            }
            return id;
        }
        public string Repair()
        {
            int id=RepairTarget();
            if(!InField || Fallen || id<0)return "No damaged structure within 5 m";
            if(camp.wood<1 || camp.stone<1)return "Repair needs 1 wood and 1 stone";
            var b=camp.buildings[id];
            camp.wood--;camp.stone--;
            b.damage=0;
            Revision++;
            Announce(Recipes[b.kind]+" repaired");
            return "";
        }

        public void Respawn()
        {
            if(!Fallen)return;
            var a=animals[0];
            a.x=a.z=a.yaw=a.turn=a.speed=0;
            foreach(var b in camp.buildings)
            {
                if(b.kind!=1)continue;
                a.x=b.x+1.48f*Sin(b.yaw);
                a.z=b.z+1.48f*Cos(b.yaw);
                a.yaw=b.yaw;
            }
            var home=Home();
            if(home!=null){a.x=home.x;a.z=home.z;a.yaw=0;}
            supplies.food=supplies.water=75;
            Sip=Chew=0;
            a.energy=80;
            hunt.health=100;
            hunt.grace=10;
            hunt.hurt=hunt.alarm=hunt.windup=hunt.cooldown=hunt.bite=0;
            hunt.siege=false;
            Splatter=0;
            Announce("Back on your feet · 10 seconds of safety");
        }

        // Test the segment to the target against each obstacle's horizontal
        // footprint. A fence is a capsule. A fire or hut can draw a siege bite.
        int Barrier(Animal from,float x,float z,bool fencesOnly)
        {
            float dx=x-from.x,dz=z-from.z;
            float distance=Sqrt(dx*dx+dz*dz);
            if(distance<.001f)return -1;
            dx/=distance;dz/=distance;
            int id=-1;
            float closest=distance+1;
            for(int i=0;i<camp.buildings.Length;i++)
            {
                var b=camp.buildings[i];
                if(b.kind==Foundation || b.kind==Roof || fencesOnly && !Panel(b.kind))continue;
                float bx=b.x-from.x,bz=b.z-from.z;
                float t=0,rx=Cos(b.yaw),rz=-Sin(b.yaw);
                if(Panel(b.kind))
                {
                    float cross=rx*dz-rz*dx;
                    t=Math.Abs(cross)<.0001f?0:Limit((bz*dx-bx*dz)/cross,-Extent(b),Extent(b));
                    if(b.open && Math.Abs(t)<1.92f)t=t<0?-1.92f:1.92f;
                }
                float px=bx+t*rx,pz=bz+t*rz;
                float forward=px*dx+pz*dz;
                float width=Panel(b.kind)?.38f:b.kind==1?1.26f:.68f;
                if(forward<=0 || forward>distance || forward>=closest || Math.Abs(px*dz-pz*dx)>width)continue;
                id=i;closest=forward;
            }
            return id;
        }
        void Burst(float x,float z,int color)
        {
            Impact=new V(x,SurfaceHeight(x,z)+1.08f,z);
            ImpactColor=color;Splatter=.52f;
        }
        void EnemyStrike()
        {
            var h=hunt;
            var a=animals[0];
            if(h.siege)
            {
                for(int i=0;i<camp.buildings.Length;i++)
                {
                    var b=camp.buildings[i];
                    if(b.kind==Foundation || b.kind==Roof || Dist2(b.x-h.targetX,b.z-h.targetZ)>.01f)continue;
                    Burst(b.x,b.z,0xffb25d);
                    b.damage++;
                    if(b.damage>=Building.Strength(b.kind))
                    {
                        RemoveBuilding(i);
                        Announce(Recipes[b.kind]+" destroyed");
                    }
                    else
                    {
                        Revision++;
                        Announce(Recipes[b.kind]+" damaged · T to repair");
                    }
                    return;
                }
                return;
            }
            if(Dist2(a.x-h.targetX,a.z-h.targetZ)>DangerRadius*DangerRadius ||
                Barrier(h.beast,a.x,a.z,true)>=0)
            {
                Announce("Attack evaded");
                return;
            }
            CancelWork();
            h.health=Math.Max(0,h.health-25);
            h.hurt=.58f;
            Burst(a.x,a.z,0xde1732);
            if(Fallen)Defeat();
        }
        void Defeat()
        {
            var h=hunt;
            var a=animals[0];
            CancelWork();
            Sip=Chew=0;
            a.speed=a.turn=0;
            h.bite=0;
            int wood=camp.wood/2,stone=camp.stone/2;
            if(wood+stone>0)
            {
                // A second death moves outstanding supplies into the latest pack.
                wood=Math.Min(999-h.packWood,wood);stone=Math.Min(999-h.packStone,stone);
                h.packWood+=wood;h.packStone+=stone;
                camp.wood-=wood;camp.stone-=stone;
                h.packX=a.x;h.packZ=a.z;
            }
            Announce("Defeated");
        }

        void PlayerStrike()
        {
            var h=hunt;
            var enemy=h.beast;
            if(h.absent>0 || EnemyDistance>ReachBite+.15f || BiteBlocked)
            {
                Announce("Bite missed");
                return;
            }
            h.stagger=.36f;
            h.vitality=Math.Max(0,h.vitality-(camp.axe?38:26));
            Burst(enemy.x,enemy.z,0xb91228);
            if(h.vitality>0)return;
            h.windup=h.alarm=0;
            h.kills=Math.Min(999999,h.kills+1);
            h.absent=65;
            supplies.meat=Math.Min(99,supplies.meat+2);
            h.health=Math.Min(100,h.health+20);
            animals[0].energy=Math.Min(100,animals[0].energy+30);
            Announce("Ashmaw slain · +2 meat · +20 health · +30 energy");
        }

        void Combat(float dt)
        {
            var h=hunt;
            var a=animals[0];
            var enemy=h.beast;
            Splatter=Math.Max(0,Splatter-dt);
            h.hurt=Math.Max(0,h.hurt-dt);
            h.stagger=Math.Max(0,h.stagger-dt);
            h.grace=Math.Max(0,h.grace-dt);
            h.cooldown=Math.Max(0,h.cooldown-dt);
            h.alarm=Math.Max(0,h.alarm-dt);
            h.roar=Math.Max(0,h.roar-dt);
            if(h.HasPack && Dist2(a.x-h.packX,a.z-h.packZ)<2.25f)
            {
                int wood=Math.Min(999-camp.wood,h.packWood),stone=Math.Min(999-camp.stone,h.packStone);
                if(wood+stone>0)
                {
                    h.packWood-=wood;camp.wood+=wood;
                    h.packStone-=stone;camp.stone+=stone;
                    Announce("Supplies recovered");
                }
            }
            if(Recovery>0 && !Fighting && !Starving)h.health=Math.Min(100,h.health+Recovery*dt);
            if(h.bite>0)
            {
                float old=h.bite;
                h.bite=Math.Max(0,h.bite-dt);
                if(old>Strike)
                {
                    float yaw=(float)Math.Atan2(enemy.x-a.x,enemy.z-a.z);
                    float delta=yaw-a.yaw;
                    float turn=Limit((float)Math.Atan2(Sin(delta),Cos(delta)),-11*dt,11*dt);
                    a.yaw=(a.yaw+turn)%Tau;
                    a.phase+=Math.Abs(turn)*2;
                    if(h.bite<=Strike)PlayerStrike();
                }
            }
            if(h.absent>0)
            {
                h.absent=Math.Max(0,h.absent-dt);
                if(h.absent==0)
                {
                    enemy.x=a.x>=0?-13:13;enemy.z=-12;
                    enemy.speed=enemy.turn=0;
                    h.vitality=100;
                }
                return;
            }
            if(h.windup>0)
            {
                h.windup=Math.Max(0,h.windup-dt);
                if(h.windup==0){EnemyStrike();h.cooldown=1.42f;}
                return;
            }
            float distance=EnemyDistance;
            bool night=day<.25f || day>=.75f;
            if(h.grace<=0 && (night || distance<6.5f))h.alarm=Math.Max(h.alarm,6);
            bool chasing=Fighting;
            float tx=chasing?a.x:13*Sin(time*.115f),tz=chasing?a.z:-13*Cos(time*.115f);
            int obstruction=chasing?Barrier(enemy,tx,tz,false):-1;
            if(obstruction>=0)
            {
                var b=camp.buildings[obstruction];
                tx=b.x;tz=b.z;
            }
            float dx=tx-enemy.x,dz=tz-enemy.z;
            float range=Sqrt(dx*dx+dz*dz);
            if(chasing && range<(obstruction<0?ReachBite-.12f:2.55f))
            {
                enemy.speed=enemy.turn=0;
                float delta=(float)Math.Atan2(dx,dz)-enemy.yaw;
                delta=(float)Math.Atan2(Sin(delta),Cos(delta));
                float turn=Limit(delta,-6*dt,6*dt);
                enemy.yaw=(enemy.yaw+turn)%Tau;
                enemy.phase+=Math.Abs(turn)*2;
                if(Math.Abs(delta)<.15f && h.cooldown<=0 && h.stagger<=0)
                {
                    h.windup=Warning;
                    h.siege=obstruction>=0;
                    h.targetX=tx;h.targetZ=tz;
                }
            }
            else Move(enemy,dt,dx,dz,chasing,false,true);
        }
    }
}
