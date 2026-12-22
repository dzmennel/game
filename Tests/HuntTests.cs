using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Genesis
{
    static class HuntTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception(message);
        }
        static readonly JsonSerializerOptions Options=new JsonSerializerOptions {IncludeFields=true};
        static World Encounter()
        {
            var w=World.Create(7319);
            w.InField=true;
            w.hunt.beast.x=0;w.hunt.beast.z=4;w.hunt.beast.yaw=(float)Math.PI;
            return w;
        }
        static void Advance(World w,int frames)
        {
            for(int i=0;i<frames;i++)w.Step(1f/60,0,0,false);
        }
        static World Reload(World w,bool legacy=false)
        {
            var node=JsonNode.Parse(JsonSerializer.Serialize(Snapshot.Capture(w,"Scout"),Options));
            if(legacy)node["world"].AsObject().Remove("hunt");
            var snapshot=node.Deserialize<Snapshot>(Options);
            Check(snapshot.Valid(),"Hunt save rejected");
            snapshot.world.InField=true;
            return snapshot.world;
        }
        static void WarningAndDodge()
        {
            var w=Encounter();
            w.InField=false;
            Advance(w,100);
            Check(!w.Fighting && w.hunt.health==100 && w.hunt.beast.z==4,"Combat in editor");
            w.InField=true;
            Advance(w,9);
            Check(w.hunt.windup>0 && w.hunt.health==100,"Warning skipped");
            var copy=Reload(w);
            var old=Reload(w,true);
            Check(old.hunt.health==100 && !old.Fighting,"Missing default hunt");
            for(int i=0;i<53;i++)w.Step(1f/60,0,1,true);
            Check(w.hunt.health==100 && w.Report=="Attack evaded","Sprint did not dodge");
            Advance(copy,53);
            Check(copy.hunt.health==75 && copy.hunt.cooldown>0,"Saved strike lost");
            copy.hunt.health=float.NaN;
            Check(!copy.Valid(),"Invalid health");
            w=World.Create(9);
            w.InField=true;
            Check(w.Roar()=="" && w.Fighting && w.Roar()!="","Roar");
            Advance(w,450);
            Check(w.hunt.health<100,"Predator never reached caller");
            w=World.Create(12);
            w.InField=true;w.day=.82f;
            Advance(w,1);
            Check(w.Fighting,"Night hunt");
        }
        static void Fight(bool axe)
        {
            var w=Encounter();
            w.camp.axe=axe;
            w.animals[0].energy=45;
            for(int i=0;i<(axe?3:4);i++)
            {
                Check(w.hunt.vitality>0 && w.Bite()=="","Cannot bite");
                Advance(w,18);
                float left=w.hunt.vitality;
                Check(w.Bite()=="","Repeated input");
                Advance(w,32);
                Check(w.hunt.vitality==Math.Max(0,left-(axe?38:26)),"Bite timing or damage");
            }
            Check(w.hunt.kills==1 && w.hunt.absent>63 && w.animals[0].energy>70,"Kill reward");
            w=Reload(w);
            Check(w.supplies.meat==2,"Hunt reward lost on reload");
            Check(w.Bite()!="" && w.Roar()!="","Can attack absent predator");
            Advance(w,3900);
            Check(w.hunt.vitality==100 && w.hunt.absent==0 && w.Valid(),"Predator return");
        }
        static void Siege()
        {
            var w=Encounter();
            w.camp.buildings=new[]{new Building{kind=2,z=2}};
            Check(w.Bite()!="","Bite through wall");
            Advance(w,65);
            Check(w.hunt.health==100 && w.camp.buildings[0].damage==1,"Wall failed");
            w=Reload(w);
            Check(w.Repair()!="" && w.camp.buildings[0].damage==1,"Free repair");
            w.camp.wood=w.camp.stone=1;
            Check(w.Repair()=="" && w.camp.buildings[0].damage==0 &&
                w.camp.wood+w.camp.stone==0 && w.Repair()!="","Repair cost");
            Advance(w,875);
            Check(w.camp.buildings.Length==0 && w.hunt.health==100,"Siege duration "+w.camp.buildings.Length+" hp "+w.hunt.health);
            Advance(w,150);
            Check(w.hunt.health==75,"Predator failed to breach");
        }
        static void ShelterAndSupplies()
        {
            foreach(int kind in new[]{0,1})
            {
                var w=Encounter();
                w.camp.buildings=new[]{new Building{kind=kind,z=2,damage=Building.Strength(kind)-1}};
                Advance(w,63);
                Check(w.camp.buildings.Length==0 && w.hunt.health==100,"Structure survived a lethal hit");
                w.hunt.health=25;
                Advance(w,150);
                Check(w.Fallen,"No follow-up bite");
                w.Respawn();
                Check(w.animals[0].z==0,"Respawned in a destroyed shelter");
            }
            var rest=World.Create(1);
            rest.InField=true;
            rest.camp.buildings=new[]{new Building{kind=1,x=2}};
            rest.hunt.health=55;
            Advance(rest,60);
            Check(Math.Abs(rest.hunt.health-63)<.01f,"Shelter recovery");
            rest.camp.wood=998;
            rest.hunt.packWood=4;
            Advance(rest,3);
            Check(rest.camp.wood==999 && rest.hunt.packWood==3,"Overflow erased pack contents");
            rest.camp.buildings[0].damage=Building.Strength(1);
            Check(!rest.Valid(),"Invalid building accepted");
        }

        static void Death()
        {
            var w=Encounter();
            w.hunt.health=25;
            w.camp.wood=9;w.camp.stone=6;w.camp.axe=w.camp.pick=true;
            w.camp.buildings=new[]{new Building{kind=1,x=7}};
            Advance(w,65);
            Check(w.Fallen && w.camp.wood==5 && w.camp.stone==3,"Death cost");
            w=Reload(w);
            float time=w.time;
            Advance(w,60);
            Check(w.time==time && w.hunt.packWood==4 && w.hunt.packStone==3,"Fallen state changed");
            w.Respawn();
            Check(w.animals[0].x==7 && w.hunt.health==100 && w.hunt.grace==10 &&
                w.camp.axe && w.camp.pick && w.camp.buildings.Length==1,"Respawn or lost equipment");
            w.animals[0].x=w.animals[0].z=0;
            Advance(w,90);
            Check(!w.hunt.HasPack && w.camp.wood==9 && w.camp.stone==6 && !w.Fighting,"Pack recovery or protection");
        }
        public static void Run()
        {
            WarningAndDodge();
            Fight(false);Fight(true);
            Siege();ShelterAndSupplies();Death();
        }
    }
}
