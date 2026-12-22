using Genesis;
using System.Runtime.InteropServices.JavaScript;

public static partial class Lab
{
    static Rig beastRig=new Rig();
    static readonly BioMesh beastMesh=new BioMesh();
    static Habitat habitat;
    [JSExport] public static string Report()=>W.Report;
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
        if(W.Fallen && index!=14)return "Respawn to continue";
        switch(index)
        {
            case 5:return W.Gather(false);
            case 6:return W.Gather(true);
            case 7:return W.Place();
            case 8:W.Rotate();break;
            case 9:W.CancelWork();break;
            case 10:return W.Salvage();
            case 11:return W.Bite();
            case 12:return W.Roar();
            case 13:return W.Repair();
            case 14:W.Respawn();rigs[0]=new Rig();break;
            case 19:return W.ToggleDoor();
            case 20:W.NextSalvage();break;
            case 21:W.ToggleView();break;
            case 22:return W.Drink();
            case 23:return W.Cook();
            case 24:return W.Eat();
            default:return W.Select(index>=15?index-10:index);
        }
        return "";
    }
    [JSExport] public static string DismantleLabel()=>W.PartLabel(W.Nearby());
    [JSExport] public static string PlacementError() => W.PlacementError();
    [JSExport] public static string Recipe(int i) => World.Recipes[i]+"|"+World.WoodCost[i]+"|"+World.StoneCost[i];

    static void DrawField()
    {
        var c=W.camp;
        if(revision!=W.Revision)
        {
            if(habitat.RefreshPlots()){Draw(-1,habitat.flora);Draw(-8,habitat.grass);}
            habitat.RefreshResources();
            Draw(-3,habitat.resources);
        }
        if(revision!=W.Revision || campMesh.hiddenRoof!=W.Cutaway || campMesh.doorFrame!=W.DoorFrame)
        {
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
        var h=W.hunt;
        var enemy=h.beast;
        if(inField && h.absent<=0 && W.EnemyDistance<32)
        {
            beastRig.Step(enemy,W,0);
            beastMesh.Build(enemy,beastRig.pose,true,true);
        }
        else beastMesh.geo.Clear();
        Draw(-7,beastMesh.geo);
        info[100]=h.health; info[101]=h.vitality; info[102]=W.EnemyDistance;
        info[103]=h.windup;info[104]=h.bite;info[105]=h.hurt;
        info[106]=W.Fighting?1:0;info[107]=h.absent;info[108]=h.siege?1:0;
        info[109]=enemy.x;info[110]=W.SurfaceHeight(enemy.x,enemy.z)+2.44f;info[111]=enemy.z;
        info[112]=h.packWood;info[113]=h.packStone;
        info[114]=h.packX;info[115]=W.SurfaceHeight(h.packX,h.packZ)+1.85f;info[116]=h.packZ;
        info[117]=W.EventNumber;info[118]=W.ReachBite;info[119]=h.grace;
        int repair=W.RepairTarget();
        info[120]=repair<0?-1:c.buildings[repair].kind;
        if(repair>=0)info[121]=Building.Strength(c.buildings[repair].kind)-c.buildings[repair].damage;
        info[122]=h.kills;
        info[123]=0;
        foreach(var b in c.buildings)if(b.kind==1)info[123]=1;
        if(W.Fallen && W.Home()!=null)info[123]=2;
        var door=W.NearbyDoor();
        info[126]=door==null?-1:door.open?1:0;
        info[127]=W.OnBase?1:0;
        info[128]=W.Indoors?1:0;
        info[129]=W.Exterior?1:0;
        info[130]=0;
        foreach(var b in c.buildings)if(b.kind==World.Foundation)info[130]++;
        var focus=W.Blueprint>=World.Foundation?W.PreviewBuilding():W.CurrentTile;
        info[131]=focus?.x??Player.x; info[132]=focus?.z??Player.z;
        info[133]=door?.x??0;
        info[134]=door?.z??0;
        info[135]=door?.yaw??0;
        info[136]=W.supplies.food;info[137]=W.supplies.water;
        info[138]=W.supplies.meat;info[139]=W.supplies.meals;
        info[140]=W.Hearth()?.cooking??-1;info[141]=World.Stream(Player.z);
        info[142]=W.Sip;info[143]=W.Chew;
        info[124]=h.cooldown;info[125]=W.Fighting && W.BiteBlocked?1:0;
    }
}
