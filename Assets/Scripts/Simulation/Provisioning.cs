using System;

namespace Genesis
{
    [Serializable] public sealed class Supplies
    {
        public float water=100,food=100;
        public int meat,meals;
        internal bool Valid()=>water>=0 && water<=100 && food>=0 && food<=100 &&
            meat>=0 && meat<=99 && meals>=0 && meals<=99;
    }

    public partial class World
    {
        public Supplies supplies=new Supplies();
        internal float Sip {get; private set;}
        internal float Chew {get; private set;}
        internal float RiverDistance=>Math.Abs(animals[0].x-Stream(animals[0].z));
        internal bool AtWater=>RiverDistance<=2.25f;
        internal bool Starving=>supplies.water<=0 || supplies.food<=0;
        internal Building Hearth()
        {
            var a=animals[0];
            float best=16;
            Building result=null;
            foreach(var b in camp.buildings)
            {
                if(b.kind!=0)continue;
                float d=Dist2(b.x-a.x,b.z-a.z);
                if(d<best && Barrier(a,b.x,b.z,true)<0){result=b;best=d;}
            }
            return result;
        }
        public string Drink()
        {
            if(!InField || Fallen || !AtWater)return "Stand at the river to drink";
            if(Sip>0 || Chew>0 || hunt.bite>0)return "Finish the current action";
            CancelWork();
            Sip=1.8f;
            return "";
        }
        public string Cook()
        {
            var fire=Hearth();
            if(!InField || Fallen || fire==null)return "Stand within 4 m of a campfire";
            if(fire.cooking>0)return "A meal is already cooking";
            if(supplies.meat==0 || camp.wood==0)return "Cooking needs 1 meat and 1 wood";
            if(supplies.meals>=99)return "Meal storage full";
            supplies.meat--;camp.wood--;
            fire.cooking=6;
            return "";
        }
        public string Eat()
        {
            if(!InField || Fallen || supplies.meals==0)return "Cook meat on a campfire first";
            if(Chew>0 || Sip>0 || hunt.bite>0)return "Finish the current action";
            CancelWork();
            Chew=1.35f;
            supplies.meals--;
            supplies.food=Math.Min(100,supplies.food+60);
            hunt.health=Math.Min(100,hunt.health+15);
            animals[0].energy=Math.Min(100,animals[0].energy+35);
            Announce("Meal eaten · +60 food · +15 health · +35 energy");
            return "";
        }
        void Sustain(float dt,bool sprint)
        {
            if(Fallen)return;
            var a=animals[0];
            float exertion=Limit(a.speed/4,0,1.3f)*(sprint?1:.6f)+(Working>=0?.4f:0);
            supplies.water=Math.Max(0,supplies.water-dt*(.39f+.32f*exertion));
            supplies.food=Math.Max(0,supplies.food-dt*(.26f+.22f*exertion+(Cold?.13f:0)));
            Chew=Math.Max(0,Chew-dt);
            if(Sip>0)
            {
                if(!AtWater || a.speed>.9f || Working>=0 || hunt.hurt>.5f || hunt.bite>0)Sip=0;
                else
                {
                    float sign=a.x<Stream(a.z)?1:-1;
                    float angle=sign*Tau*.25f-a.yaw;
                    float turn=Limit((float)Math.Atan2(Sin(angle),Cos(angle)),-5*dt,5*dt);
                    a.yaw=(a.yaw+turn)%Tau;
                    a.phase+=Math.Abs(turn)*2;
                    Sip=Math.Max(0,Sip-dt);
                    if(Sip==0)
                    {
                        supplies.water=100;
                        Announce("Drank fresh water");
                    }
                }
            }
            foreach(var fire in camp.buildings)
            {
                if(fire.cooking<=0 || supplies.meals==99)continue;
                fire.cooking=Math.Max(0,fire.cooking-dt);
                if(fire.cooking==0)
                {
                    supplies.meals++;
                    Announce("Roast ready · Z to eat");
                }
            }
            if(Starving)
            {
                hunt.health=Math.Max(0,hunt.health-2*dt);
                if(Fallen)Defeat();
            }
        }
    }
}
