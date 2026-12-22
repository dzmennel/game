using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using Genesis;

public static partial class Lab
{
    static Ocean ocean;
    static readonly CellMesh body = new CellMesh();
    static readonly Cell mascot = new Cell { radius=1, angle=2.8f };
    static readonly int[] neutral = new int[4];
    static float reserve;
    // Header [0..19], up to 25 actors of four floats, followed by active food (xy pairs).
    static readonly float[] reef = new float[720];
    [JSImport("reef","renderer")]
    static partial void PushReef([JSMarshalAs<JSType.MemoryView>] Span<byte> frame);

    [JSExport] public static bool OpenOcean(string document,int seed,int difficulty)
    {
        Ocean next;
        try
        {
            next=document.Length==0 ? Ocean.Create(seed,difficulty) :
                JsonSerializer.Deserialize(document,LabJson.Default.Ocean);
        }
        catch(JsonException) { return false; }
        if(next==null || !next.Valid()) return false;
        ocean=next;
        reserve=0;
        return true;
    }

    [JSExport] public static string OceanSave() =>
        ocean!=null && ocean.Valid() ? JsonSerializer.Serialize(ocean,LabJson.Default.Ocean) : "";
    [JSExport] public static bool Evolve(int trait) => ocean.Evolve(trait);
    [JSExport] public static string Descendant() =>
        ocean.complete ? JsonSerializer.Serialize(ocean.Descendant(),LabJson.Default.Gene) : "";

    [JSExport] public static void Mascot(double t)
    {
        mascot.angle=2.8f+.045f*(float)Math.Sin(t*.65);
        mascot.phase=(float)t*2.25f;
        mascot.x=.07f*(float)Math.Sin(t*.9);
        mascot.y=.11f*(float)Math.Cos(t*1.3);
        body.Build(mascot,neutral,true);
        Draw(10,body.geo);
    }

    [JSExport] public static void Swim(double dt,double x,double y,bool sprint,double halfWidth)
    {
        const float tick=1f/60;
        reserve+=Math.Min(.18f,(float)dt);
        while(reserve>=tick)
        {
            reserve-=tick;
            if(ocean.choice || ocean.complete || ocean.dead) {reserve=0;break;}
            ocean.Step(tick,(float)x,(float)y,sprint);
        }
        Cell player=ocean.cells[0];
        reef[0]=player.x; reef[1]=player.y; reef[2]=ocean.health; reef[3]=ocean.energy;
        reef[4]=ocean.biomass; reef[5]=ocean.Target(); reef[6]=ocean.level;
        reef[7]=ocean.time; reef[8]=ocean.hurt;
        reef[9]=ocean.dead?3:ocean.complete?2:ocean.choice?1:0;
        for(int i=0;i<4;i++)reef[10+i]=ocean.traits[i];
        reef[14]=ocean.cells.Length;
        reef[16]=ocean.offspring;
        reef[17]=Ocean.Radius;
        for(int i=0;i<ocean.cells.Length;i++)
        {
            var a=ocean.cells[i];
            int j=20+i*4;
            reef[j]=a.x;reef[j+1]=a.y;reef[j+2]=a.kind;reef[j+3]=0;
            if(a.cooldown>0||Math.Abs(a.x-player.x)>halfWidth+6||Math.Abs(a.y-player.y)>16)continue;
            reef[j+3]=a.radius;
            body.Build(a,ocean.traits,i==0);
            Draw(10+i,body.geo);
        }
        int count=0;
        foreach(var f in ocean.food)
        {
            if(f.cooldown>0)continue;
            reef[120+2*count]=f.x;
            reef[121+2*count]=f.y;
            count++;
        }
        reef[15]=count;
        PushReef(MemoryMarshal.AsBytes(reef.AsSpan()));
    }
}
