using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Genesis
{
    static class SurvivalTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception(message);
        }
        static readonly JsonSerializerOptions Options=new JsonSerializerOptions {IncludeFields=true};
        static Snapshot Copy(World w)
        {
            var json=JsonSerializer.Serialize(Snapshot.Capture(w,"Scout"),Options);
            return JsonSerializer.Deserialize<Snapshot>(json,Options);
        }
        static void Advance(World w,int frames)
        {
            for(int i=0;i<frames;i++)w.Step(1f/60,0,0,false);
        }
        static void Harvest(World w,bool stone)
        {
            int id=w.Nearest(stone);
            Check(w.Gather(stone)=="","No nearby site");
            Advance(w,420);
            Check(w.Working<0 && w.camp.cooldown[id]>80 && w.camp.hits[id]==0,"Site failed to deplete");
        }

        static void StarterCamp()
        {
            var w=World.Create(7319);
            new Habitat().Build(w);
            w.InField=true;
            w.AimAt(1.04f);
            Check(w.Gather(false)=="","No wood at spawn");
            Advance(w,310);
            Check(w.Gather(true)=="","No stone after wood");
            Advance(w,315);
            Check(w.camp.wood==8 && w.camp.stone==8,"Starter resources");
            Check(w.Select(0)=="","Cannot afford starter fire");
            var p=w.PreviewBuilding();
            Check(w.Place()=="","Starter fire blocked at "+p.x+", "+p.z+" "+w.PlacementError());
        }

        public static void Run()
        {
            StarterCamp();
            var w=World.Create(7319);
            var h=new Habitat();
            h.Build(w);
            var a=w.animals[0];
            Check(w.sites.Count>70 && w.sites.Count<=Camp.Capacity,"Resource budget");
            int count=h.resources.indexCount;
            int first=w.Nearest(false);
            Check(w.Select(0)!="" && w.Place()!="" && w.camp.buildings.Length==0,"Free building");
            Check(w.Gather(false)=="","Missing starter tree");
            for(int i=0;i<300 && w.camp.wood==0;i++)Advance(w,1);
            Check(w.camp.wood==2 && w.camp.hits[first]==1,"Strike timing");
            w.Step(.1f,1,0,false);
            Check(w.Working<0 && w.camp.wood==2,"Movement did not cancel work");
            var snapshot=Copy(w);
            Check(snapshot.Valid() && snapshot.world.camp.hits[first]==1,"Partial hit lost");
            w=snapshot.world;
            h.Build(w);
            Harvest(w,false);
            Harvest(w,true);
            Check(w.camp.wood==8 && w.camp.stone==8,"Wrong yield");
            h.RefreshResources();
            Check(h.resources.indexCount<count,"Depleted sites still visible");
            snapshot=Copy(w);
            Check(snapshot.Valid() && snapshot.world.camp.cooldown[first]>0,"Lost depletion timer");
            w=snapshot.world;
            h.Build(w);
            Check(h.resources.indexCount<count,"Reload restored depleted resources");
            Check(w.Select(3)=="" && w.Select(4)=="" && w.Select(3)!="" && w.Select(4)!="","Tool purchase");
            Check(w.camp.wood==3 && w.camp.stone==3 && w.camp.axe && w.camp.pick,"Tool cost");
            for(int i=0;i<10;i++)w.Step(10,0,0,false);
            h.RefreshResources();
            Check(h.resources.indexCount==count,"Respawn failed");
            a=w.animals[0];
            a.x=a.z=0;
            a.energy=100;
            Harvest(w,false);
            Harvest(w,true);
            Check(w.camp.wood==15 && w.camp.stone==15,"Upgraded yield");
            w.Succeed(1,1);
            Check(w.camp.axe && w.camp.pick && w.camp.wood==15,"Camp lost by offspring");

            w=World.Create(7);
            w.InField=true;
            a=w.animals[0];
            w.day=.9f;
            a.energy=50;
            Advance(w,60);
            Check(w.Cold && a.energy<49.2f,"Night exposure");
            var c=w.camp;
            c.wood=c.stone=50;
            w.AimAt(.79f);
            Check(w.Select(0)=="" && w.Place()=="","Cannot place campfire");
            Check(c.wood==46 && c.stone==47 && w.Place()!="","Placement charged twice");
            Advance(w,60);
            Check(!w.Cold && w.Recovery==4 && a.energy>52,"Fire recovery");
            Check(w.Select(1)=="" && w.Place()!="" && c.wood==46,"Overlap accepted");
            w.AimAt(.79f+(float)Math.PI);
            w.Rotate();
            Check(w.Place()=="" && c.buildings[1].yaw!=w.Aim,"Shelter rotation");
            Advance(w,60);
            Check(w.Recovery==8 && a.energy>59,"Shelter recovery");
            w.AimAt(.79f-(float)Math.PI/2);
            Check(w.Select(2)=="" && w.Place()=="","Fence placement");
            var mesh=new CampMesh();
            mesh.Rebuild(w);
            Check(mesh.built.count>1000,"Missing building geometry");
            snapshot=Copy(w);
            Check(snapshot.Valid() && snapshot.world.camp.buildings.Length==3,"Building save");
            Check(w.Salvage()=="" && c.buildings.Length==2,"Dismantling");
            w.AimAt(.79f);
            a.x=World.Stream(-3.55f);
            Check(w.Select(0)=="" && w.Place()!="","Built in river");
            a.x=46;
            Check(w.Place()!="","Built outside map");
            snapshot.world.camp.buildings[0].kind=8;
            Check(!snapshot.Valid(),"Bad structure type accepted");

            w=World.Create(7319);
            w.camp.buildings=new[]{new Building {kind=2,z=2}};
            w.Step(2,0,1,true);
            Check(w.animals[0].z<1.6f,"Palisade collision");
            var legacy=JsonNode.Parse(JsonSerializer.Serialize(Snapshot.Capture(w,"Old"),Options));
            legacy["world"].AsObject().Remove("camp");
            snapshot=legacy.Deserialize<Snapshot>(Options);
            Check(snapshot.Valid() && snapshot.world.camp.wood==0,"Legacy camp");
            snapshot.world.camp.cooldown[0]=91;
            Check(!snapshot.Valid(),"Bad cooldown accepted");
            snapshot.world.camp.cooldown[0]=0;
            snapshot.world.camp.wood=-1;
            Check(!snapshot.Valid(),"Negative inventory accepted");
        }
    }
}
