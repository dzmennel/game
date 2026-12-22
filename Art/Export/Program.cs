using System;
using System.IO;
using System.Text.Json;
using Genesis;

// Export the actual articulated mesh, with the same skin coordinates and
// fixed-step motion used by the game. The camera looks along Blender -Y.
class Export
{
    static void Write(BinaryWriter f, Geometry g,bool pose=false)
    {
        f.Write(g.count);
        for(int i=0;i<g.count*3;i+=3)
        {
            f.Write(g.vertices[i]);f.Write(-g.vertices[i+2]);f.Write(g.vertices[i+1]);
        }
        if(pose)return;
        f.Write(g.indexCount);
        for(int i=0;i<g.indexCount;i++)f.Write(g.indices[i]);
        for(int i=0;i<g.count*3;i++)f.Write(g.colors[i]);
        for(int i=0;i<g.count;i++)f.Write(g.skin.Length==0?0:(int)g.skin[4*i+3]%16);
    }
    static void Main(string[] args)
    {
        World w;
        if(args.Length>0)
        {
            var snap=JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(args[0]),new JsonSerializerOptions{IncludeFields=true});
            if(snap==null || !snap.Valid())throw new InvalidDataException("Invalid Genesis save");
            w=snap.world;
        }
        else
        {
            w=World.Create(7319);
            w.camp.wood=w.camp.stone=60;
            w.AimAt(1.04f);
            foreach(int k in new[]{5,7,6,6,6,8})
                if(w.Select(k)!="" || w.Place()!="")throw new Exception("Staging failed");
            Array.Resize(ref w.camp.buildings,7);
            w.camp.buildings[6]=new Building{kind=0,x=2.2f,z=5.1f};
            w.animals[0].x=6.7f;w.animals[0].z=-1;
            w.animals[0].yaw=-.36f;
            w.animals[0].gene=new Gene{legs=4,size=1.19f,tail=1.06f,length=1.06f};
        }
        w.LoadDoors();w.ToggleView();
        var scene=new Habitat();scene.Build(w);
        var camp=new CampMesh();camp.Rebuild(w);
        Directory.CreateDirectory("Builds");
        using var f=new BinaryWriter(File.Create("Builds/land.bin"));
        Write(f,scene.ground);Write(f,camp.built);
        f.Write(w.camp.buildings.Length);
        foreach(var b in w.camp.buildings)
        {
            f.Write(b.kind);f.Write(b.x);f.Write(-b.z);f.Write(w.Height(b.x,b.z));f.Write(b.yaw);
        }
        var a=w.animals[0];
        var rig=new Rig();var model=new BioMesh();
        int frames=args.Length==0?49:1;
        f.Write(frames);
        for(int i=0;i<frames;i++)
        {
            for(int j=0;j<3;j++)
            {
                if(args.Length==0)w.Step(1f/60,-.352f,.936f,false);
                rig.Step(a,w,1f/60);
            }
            model.Build(a,rig.pose,true);
            Write(f,model.geo,i>0);
        }
    }
}
