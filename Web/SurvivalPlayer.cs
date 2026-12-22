using Genesis;
using System.Runtime.InteropServices.JavaScript;

public static partial class Lab
{
    static Habitat habitat;
    static readonly CampMesh campMesh=new CampMesh();
    static bool inField;
    static int revision;

    [JSExport] public static void Field(bool active,double yaw)
    {
        if(!active && inField)W.CancelWork();
        W.InField=inField=active;
        W.AimAt((float)yaw);
    }
    [JSExport] public static string Action(int index)
    {
        if(!inField)return "Open Survival first";
        switch(index)
        {
            case 5:return W.Gather(false);
            case 6:return W.Gather(true);
            case 7:return W.Place();
            case 8:W.Rotate();break;
            case 9:W.CancelWork();break;
            case 10:return W.Salvage();
            default:return W.Select(index);
        }
        return "";
    }
    [JSExport] public static string PlacementError() => W.PlacementError();
    [JSExport] public static string Recipe(int i) => World.Recipes[i]+"|"+World.WoodCost[i]+"|"+World.StoneCost[i];

    static void DrawField()
    {
        var c=W.camp;
        if(revision!=W.Revision)
        {
            habitat.RefreshResources();
            Draw(-3,habitat.resources);
            campMesh.Rebuild(W);
            Draw(-4,campMesh.built);
            revision=W.Revision;
        }
        campMesh.Animate(W,rigs[0].pose,inField);
        Draw(-5,campMesh.effects);
        Draw(-6,campMesh.ghost);
        info[73]=c.wood;info[74]=c.stone;info[75]=c.axe?1:0;info[76]=c.pick?1:0;
        info[77]=W.Recovery;
        info[78]=W.Working<0?-1:W.sites[W.Working].stone?1:0;
        info[79]=W.Blueprint;
        info[80]=W.Swing;
        for(int i=0;i<2;i++)
        {
            int k=81+5*i;
            int id=info[78]==i?W.Working:W.Nearest(i==1);
            info[k]=W.DistanceTo(id);
            if(id<0)continue;
            var node=W.sites[id];
            info[k+1]=node.point.x;
            info[k+2]=node.point.y+(node.stone?node.radius:1.75f);
            info[k+3]=node.point.z;
            info[k+4]=c.hits[id];
        }
        int nearest=W.Nearby();
        info[91]=nearest<0?-1:c.buildings[nearest].kind;
        info[92]=c.buildings.Length;
        info[93]=World.Reach;
        info[94]=W.Chips;
        float best=100;
        foreach(var b in c.buildings)
        {
            if(b.kind!=0)continue;
            float dx=b.x-Player.x,dz=b.z-Player.z,d=dx*dx+dz*dz;
            if(d>=best)continue;
            best=d;
            info[95]=b.x;info[96]=W.Height(b.x,b.z)+1;info[97]=b.z;
        }
        info[98]=best<100?1:0;
        info[99]=W.Cold?1:0;
    }
}
