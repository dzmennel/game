using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Genesis
{
    static class ProvisionTests
    {
        static void Check(bool state,string text)
        {
            if(!state)throw new Exception(text);
        }
        static readonly JsonSerializerOptions Opt=new JsonSerializerOptions{IncludeFields=true};
        static World RoundTrip(World w,bool legacy=false)
        {
            var root=JsonSerializer.SerializeToNode(Snapshot.Capture(w,"River"),Opt);
            if(legacy)root["world"].AsObject().Remove("supplies");
            var snapshot=root.Deserialize<Snapshot>(Opt);
            Check(snapshot.Valid(),"Invalid provisions snapshot");
            snapshot.world.InField=true;
            return snapshot.world;
        }
        public static void Run()
        {
            var w=World.Create(7319);
            w.Step(5,0,0,false);
            Check(w.supplies.food==100 && w.supplies.water==100,"Editor hunger");
            w=RoundTrip(w,true);
            Check(w.supplies.food==100 && w.supplies.water==100,"Old world migration");
            var a=w.animals[0];
            w.supplies.water=25;
            Check(w.Drink()!="","Drank out of range");
            a.x=-7.1f;a.z=0;a.yaw=-(float)Math.PI/2;
            foreach(var p in w.food)p.cooldown=20;
            Check(w.Drink()=="","River unavailable");
            var rig=new Rig();
            rig.Step(a,w,0);
            float head=rig.pose.head.y;
            for(int i=0;i<60;i++)
            {
                w.Step(1f/60,0,0,false);
                rig.Step(a,w,1f/60);
            }
            Check(rig.pose.head.y<head-.5f && w.supplies.water<25,"Lapping pose or premature refill");
            w.Step(1,0,0,false);
            Check(w.Sip==0 && w.supplies.water>99,"Drink timing");
            w.supplies.water=30;
            w.Drink();
            w.Step(.5f,-1,0,true);
            Check(w.Sip==0 && w.supplies.water<30,"Sprinting while drinking");
            w=World.Create(44);
            w.InField=true;
            w.supplies.food=25;
            w.food[0].x=w.food[0].z=0;
            w.Step(.1f,0,0,false);
            Check(w.supplies.food>46,"Sunfruit did not feed");
            w.camp.wood=2;
            w.supplies.meat=1;
            Check(w.Cook()!="" && w.camp.wood==2,"Cooked without fire");
            w.camp.buildings=new[]{new Building{kind=0,x=3}};
            Check(w.Cook()=="" && w.Cook()!="" && w.camp.wood==1 && w.Salvage()!="","Cooking cost or removal");
            w.Step(3,0,0,false);
            w=RoundTrip(w);
            Check(w.supplies.meals==0 && w.camp.buildings[0].cooking>2.9f,"Timer lost");
            w.Step(3.1f,0,0,false);
            Check(w.supplies.meals==1 && w.Eat()=="" && w.Eat()!="" && w.supplies.food==100,"Meal balance");
            w.camp.buildings[0].cooking=-1;
            Check(!w.Valid(),"Negative timer accepted");
            w.camp.buildings[0].cooking=0;
            w.supplies.food=0;w.supplies.water=0;
            w.hunt.health=1;w.camp.wood=8;
            w.Step(1,0,0,false);
            Check(w.Fallen && w.hunt.packWood==4,"Dehydration bypassed by camp");
            w.Respawn();
            Check(w.supplies.water==75 && w.supplies.food==75,"Respawn provisions");
            w.supplies.meat=100;
            Check(!w.Valid(),"Bad meat count");
        }
    }
}
