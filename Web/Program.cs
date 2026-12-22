using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using System.Text.Json.Serialization;
using Genesis;
[assembly:System.Runtime.Versioning.SupportedOSPlatform("browser")]

[JsonSourceGenerationOptions(IncludeFields=true)]
[JsonSerializable(typeof(Snapshot))]
[JsonSerializable(typeof(Ocean))]
[JsonSerializable(typeof(Gene))]
internal partial class LabJson : JsonSerializerContext { }

public static partial class Lab
{
    static Snapshot state;
    static World W => state.world;
    static Animal Player => W.animals[0];
    static readonly Rig[] rigs=new Rig[8];
    static readonly BioMesh mesh=new BioMesh();
    static readonly float[] info=new float[144];
    static float accumulator;
    static readonly RigOverlay bones=new RigOverlay();
    public static void Main() {}

    [JSImport("mesh","renderer")]
    static partial void Push(int id,[JSMarshalAs<JSType.MemoryView>] Span<byte> xyz,[JSMarshalAs<JSType.MemoryView>] Span<byte> colors,[JSMarshalAs<JSType.MemoryView>] Span<byte> indices,[JSMarshalAs<JSType.MemoryView>] Span<byte> skin);
    [JSImport("state","renderer")]
    static partial void PushState([JSMarshalAs<JSType.MemoryView>] Span<byte> frame);
    static void Draw(int id,Geometry g) => Push(id,
        MemoryMarshal.AsBytes(g.vertices.AsSpan(0,g.count*3)),
        MemoryMarshal.AsBytes(g.colors.AsSpan(0,g.count*3)),
        MemoryMarshal.AsBytes(g.indices.AsSpan(0,g.indexCount)),
        MemoryMarshal.AsBytes(g.skin.AsSpan(0,g.skin.Length==0?0:g.count*4)));

    [JSExport] public static string Save(string title)
    {
        if(title.Length>0) state.name=title;
        return JsonSerializer.Serialize(state,LabJson.Default.Snapshot);
    }
    static Snapshot Parse(string json)
    {
        try
        {
            var next=JsonSerializer.Deserialize(json,LabJson.Default.Snapshot);
            return next!=null && next.Valid() ? next : null;
        }
        catch(JsonException) { return null; }
    }
    [JSExport] public static string CheckSave(string json)
    {
        var candidate=Parse(json);
        return candidate==null ? "" : JsonSerializer.Serialize(candidate,LabJson.Default.Snapshot);
    }
    [JSExport] public static bool Load(string json,int seed)
    {
        var next=json.Length==0 ? Snapshot.Capture(World.Create(seed),"Lumira") : Parse(json);
        if(next==null) return false;
        state=next;
        W.LoadDoors();
        accumulator=0;
        for(int i=0;i<rigs.Length;i++) rigs[i]=new Rig();
        beastRig=new Rig();
        revision=-1;
        habitat=new Habitat();
        habitat.Build(W);
        Draw(-2,habitat.ground);
        Draw(-1,habitat.flora);
        Draw(-8,habitat.grass);
        Tick(0,0,0,false,0);
        return true;
    }
    [JSExport] public static void Edit(string json)
    {
        if(json=="mutate") W.Mutate();
        else {
            var next=JsonSerializer.Deserialize(json,LabJson.Default.Gene);
            if(next?.Valid()==true) Player.gene=next;
        }
        rigs[0].Step(Player,W,0);
    }
    [JSExport] public static void SetDay(double day) => W.day=(float)day%1;
    [JSExport] public static double Height(double x,double z) => W.Height((float)x,(float)z);
    [JSExport] public static void Skeleton()
    {
        bones.Build(rigs[0].pose,Player.gene);
        Draw(8,bones.overlay);
    }

    [JSExport] public static void Tick(double dt,double x,double z,bool sprint,int gait)
    {
        const float delta=1f/60;
        accumulator+=Math.Min(.24f,(float)dt);
        W.autoWalk=gait>0;
        while(accumulator>=delta)
        {
            W.Step(delta,(float)x,(float)z,sprint||gait==2);
            if(inField)beastRig.Step(W.hunt.beast,W,delta);
            accumulator-=delta;
            for(int i=0;i<rigs.Length;i++) rigs[i].Step(W.animals[i],W,delta);
        }
        for(int i=0;i<rigs.Length;i++)
        {
            var a=W.animals[i];
            if(dt==0) rigs[i].Step(a,W,0);
            float dx=a.x-Player.x,dz=a.z-Player.z;
            bool visible=dx*dx+dz*dz<900;
            info[56+i]=visible?1:0;
            if(!visible) continue;
            mesh.Build(a,rigs[i].pose,i==0);
            Draw(i,mesh.geo);
        }
        DrawField();
        info[0]=Player.x; info[1]=Player.z; info[2]=W.SurfaceHeight(Player.x,Player.z);
        info[3]=Player.yaw; info[4]=W.day; info[5]=Player.energy;
        info[6]=Player.speed; info[7]=Player.eaten; info[8]=Player.gene.size;
        info[9]=W.time; info[10]=Player.growth;
        for(int i=0;i<W.food.Length;i++) info[11+i]=W.food[i].cooldown;
        info[72]=Rig.Stride(Player.gene);
        for(int i=0;i<Player.gene.legs;i++){
            V f=rigs[0].pose.feet[i];
            info[64+i]=Math.Max(0,f.y-W.SurfaceHeight(f.x,f.z));
        }
        PushState(MemoryMarshal.AsBytes(info.AsSpan()));
    }
    // Preview objects have no references to any animal in a saved game.
    static readonly Animal subject=new Animal();
    static readonly Rig subjectRig=new Rig();
    [JSExport] public static string Child(int partner,int variant) =>
        JsonSerializer.Serialize(W.PreviewChild(partner,variant),LabJson.Default.Gene);
    [JSExport] public static int CarriedColor(int partner,int variant)
    {
        W.PreviewChild(partner,variant,out int color);
        return color;
    }
    [JSExport] public static void Succeed(int partner,int variant)
    {
        W.Succeed(partner,variant);
        rigs[0]=new Rig();
        rigs[0].Step(Player,W,0);
        accumulator=0;
    }
    [JSExport] public static void Inspect(string json)
    {
        subject.x=Player.x;
        subject.z=Player.z;
        subject.gene=JsonSerializer.Deserialize(json,LabJson.Default.Gene);
        subjectRig.Step(subject,W,0);
    }
    [JSExport] public static void Preview(double dt)
    {
        subjectRig.Step(subject,W,(float)dt);
        mesh.Build(subject,subjectRig.pose,true);
        Draw(0,mesh.geo);
        info[3]=subject.yaw;
        info[8]=subject.gene.size;
        info[4]=W.day;
        PushState(MemoryMarshal.AsBytes(info.AsSpan()));
    }
    [JSExport] public static void Portrait(string json)
    {
        var model=new Animal {gene=JsonSerializer.Deserialize(json,LabJson.Default.Gene)};
        var rig=new Rig();
        rig.Step(model,W,0);
        mesh.Build(model,rig.pose,true);
        Draw(9,mesh.geo);
    }
}
