using System;
using System.Text.Json;

namespace Genesis
{
    static class BaseTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception(message);
        }
        static World Start()
        {
            var w=World.Create(7319);
            w.InField=true;
            w.camp.wood=w.camp.stone=100;
            return w;
        }
        static void Build(World w,int kind,int rotations=0)
        {
            Check(w.Select(kind)=="","Cannot select "+kind);
            for(int i=0;i<rotations;i++)w.Rotate();
            string error=w.Place();
            Check(error=="" && w.Valid(),World.Recipes[kind]+" "+error);
        }
        static void Advance(World w,int n,float z=0)
        {
            for(int i=0;i<n;i++)w.Step(1f/60,0,z,true);
        }
        static World Cabin()
        {
            var w=Start();
            Build(w,World.Foundation);
            Build(w,World.Door);
            for(int i=0;i<3;i++)Build(w,World.Wall);
            Build(w,World.Roof);
            return w;
        }
        static void Planning()
        {
            var w=Start();
            new Habitat().Build(w);
            var c=w.camp;
            w.Select(World.Wall);
            Check(w.Place()!="" && c.wood==100,"Unsupported wall charged");
            Build(w,World.Foundation);
            Check(w.SurfaceHeight(0,0)==World.Deck,"No deck contact");
            w.Select(World.Roof);
            Check(w.Place()!="" && c.stone==96,"Unsupported roof");
            Build(w,World.Door);
            Build(w,World.Wall,1);
            Build(w,World.Roof,1);
            Check(!w.Enclosed(w.CurrentTile),"Open frame treated as home");
            Check(w.Salvage()!="","Floor removed despite attachments");
            w.NextSalvage();
            Check(w.Salvage()!="","Last roof support removed");
            w.NextSalvage();w.NextSalvage();
            Check(w.Salvage()=="" && c.buildings.Length==3 && c.wood==87,"Roof salvage");
            w.Select(World.Foundation);
            Check(w.Place()!="","Built over a boulder");
            int rock=w.Nearest(true);
            c.cooldown[rock]=.03f;
            Check(w.Place()=="","Cannot build over a cleared site");
            Advance(w,120);
            Check(c.cooldown[rock]>0,"Rock grew through deck");
            w.animals[0].x=World.Stream(0);
            w.Select(World.Foundation);
            Check(w.Place()!="","Built in river");
        }

        static void Rooms()
        {
            var w=Start();
            var a=w.animals[0];
            // Two adjoining floors share an open edge. Both need a roof.
            Build(w,World.Foundation);
            Build(w,World.Foundation);
            Build(w,World.Door);
            Build(w,World.Wall);Build(w,World.Wall);
            Build(w,World.Roof);
            Check(!w.Enclosed(w.CurrentTile),"Unfinished extension sealed");
            a.z=-6;
            for(int i=0;i<3;i++)Build(w,World.Wall);
            Build(w,World.Roof);
            Check(w.Enclosed(w.CurrentTile),"Two rooms failed to seal");
            a.z=0;
            w.ToggleDoor();
            Check(!w.Enclosed(w.FloorAt(0,-6)),"Open door retained warmth");
            w.ToggleDoor();
            w.hunt.health=0;
            w.Respawn();
            Check(a.z==-6 && a.x==0,"Base respawn missed the newest enclosed floor");
        }
        static void MovementAndSave()
        {
            var w=Cabin();
            var c=w.camp;
            Check(c.wood==79 && c.stone==90 && c.buildings.Length==6,"Cabin costs");
            w.Select(World.Door);
            Check(w.Place()!="","Overlapping edge");
            w.Select(World.Roof);
            Check(w.Place()!="","Double roof");
            w.CancelWork();
            w.day=.9f;
            w.hunt.grace=10;
            Advance(w,2);
            Check(w.Recovery==10 && !w.Cold && w.Home()!=null,"No heat");
            float before=w.supplies.food;
            Advance(w,60);
            float sheltered=before-w.supplies.food;
            Check(w.ToggleDoor()=="","Door stuck");
            before=w.supplies.food;
            Advance(w,60);
            Check(before-w.supplies.food>sheltered+.1f,"Exposure did not increase hunger");
            Check(w.ToggleDoor()=="","Door failed to reseal");
            Advance(w,65,1);
            Check(w.animals[0].z<2.5f,"Walked through a closed door");
            Check(w.ToggleDoor()=="","Door did not open");
            Advance(w,10,1);
            Check(w.Cold && w.ToggleDoor()!="","Closed door on occupant");
            Advance(w,28,1);
            Check(w.animals[0].z>4 && w.ToggleDoor()=="","Cannot pass through or close door");
            w.ToggleDoor();
            var options=new JsonSerializerOptions{IncludeFields=true};
            var json=JsonSerializer.Serialize(Snapshot.Capture(w,"Home"),options);
            var copy=JsonSerializer.Deserialize<Snapshot>(json,options);
            Check(copy.Valid() && copy.world.camp.buildings[1].open,"Open door lost");
            var b=copy.world.camp.buildings[2];
            b.open=true;
            Check(!copy.Valid(),"Open wall accepted");
            b.open=false;b.x+=.125f;
            Check(!copy.Valid(),"Misaligned edge accepted");
            b.x-=.125f;
            copy.world.camp.buildings[0].x=12;
            Check(!copy.Valid(),"Floating pieces accepted");
        }
        static void Defense()
        {
            var w=Cabin();
            w.hunt.beast.x=0;w.hunt.beast.z=5.25f;w.hunt.beast.yaw=(float)Math.PI;
            Check(w.BiteBlocked,"Door does not block bites");
            Advance(w,65);
            var door=w.camp.buildings[1];
            Check(w.hunt.health==100 && door.damage==1,"Siege bypassed door");
            Check(w.Repair()=="" && door.damage==0,"Repair");
            door.damage=Building.Strength(World.Door)-1;
            Advance(w,147);
            Check(w.camp.buildings.Length==5 && !w.Enclosed(w.CurrentTile),"Breach did not expose room");
            Advance(w,152);
            Check(w.hunt.health==75,"Breach did not expose player");
            w=Cabin();
            w.hunt.beast.x=0;w.hunt.beast.z=5;
            w.ToggleDoor();
            Check(!w.BiteBlocked,"Open doorway blocks attacks");
            w=Start();
            Build(w,World.Foundation);Build(w,World.Door);Build(w,World.Wall);Build(w,World.Roof);
            w.hunt.beast.x=0;w.hunt.beast.z=5;w.hunt.beast.yaw=(float)Math.PI;
            w.camp.buildings[1].damage=Building.Strength(World.Door)-1;
            Advance(w,65);
            Check(w.camp.buildings.Length==2 && w.Valid(),"Unsupported roof did not fall");
        }
        public static void Run()
        {
            Planning();Rooms();MovementAndSave();Defense();
        }
    }
}
