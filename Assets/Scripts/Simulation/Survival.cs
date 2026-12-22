using System;
using System.Collections.Generic;

namespace Genesis
{
    [Serializable] public sealed class Building
    {
        public int kind,damage;
        public bool open;
        public float cooking;
        [NonSerialized] internal float slide;
        public static int Strength(int type)=>type==0?3:type==1?5:type==World.Wall?10:type==World.Door?8:6;
        public float x,z,yaw;
    }

    [Serializable] public sealed class Camp
    {
        public int wood,stone;
        public bool axe,pick;
        // The habitat registers large outcrops and trees in seed order.
        public const int Capacity=512, Limit=96;
        public int[] hits=new int[Capacity];
        public float[] cooldown=new float[Capacity];
        public Building[] buildings=Array.Empty<Building>();
    }

    public sealed class Deposit
    {
        public V point;
        public bool stone;
        public float radius;
        public int start,end;
    }

    public partial class World
    {
        public Camp camp=new Camp();
        internal readonly List<Deposit> sites=new List<Deposit>();
        // Input, camera and strike effects never enter a save.
        internal int Working {get; private set;} = -1;
        internal float Swing {get; private set;}
        internal float Chips {get; private set;}
        internal int LastHit {get; private set;}
        internal int Revision {get; private set;}
        internal bool InField {get;set;}
        internal bool Cold {get;private set;}
        internal int Recovery {get; private set;}
        internal int Blueprint {get; private set;} = -1;
        internal float Aim {get; private set;}
        float rotation,approach;
        public static readonly string[] Recipes={"Campfire","Shelter","Palisade","Stone axe","Stone pick","Foundation","Timber wall","Double door","Gable roof"};
        public static readonly int[] WoodCost={4,8,4,3,2,4,3,4,4}, StoneCost={3,5,1,2,3,4,1,2,1};
        static readonly float[] Footprint={.79f,1.86f,1.34f};

        static float Dist2(float x,float z) => x*x+z*z;
        public int Nearest(bool stone)
        {
            Animal a=animals[0];
            float best=float.MaxValue;
            int id=-1;
            for(int i=0;i<sites.Count;i++)
            {
                var node=sites[i];
                if(node.stone!=stone || camp.cooldown[i]>0) continue;
                float d=Dist2(node.point.x-a.x,node.point.z-a.z);
                if(d<best){best=d;id=i;}
            }
            return id;
        }
        public float DistanceTo(int i)
        {
            if(i<0)return float.MaxValue;
            var p=sites[i].point;
            return Sqrt(Dist2(p.x-animals[0].x,p.z-animals[0].z));
        }
        public const float Reach=8;
        public void CancelWork()
        {
            Working=Blueprint=-1;slot=0;
            Swing=approach=rotation=0;
        }
        public string Gather(bool stone)
        {
            bool stop=Working>=0 && sites[Working].stone==stone;
            CancelWork();
            if(stop)return "";
            int i=Nearest(stone);
            if(DistanceTo(i)>Reach)return stone?"Move closer to a boulder":"Move closer to a tree";
            if(animals[0].energy<2)return "Eat sunfruit or rest by camp";
            if(Barrier(animals[0],sites[i].point.x,sites[i].point.z,true)>=0)return "A barrier blocks this resource";
            Working=i;
            return "";
        }

        // Step into reach, turn with the normal gait, then commit a hit only
        // when the head reaches the downstroke. Moving cancels the next hit.
        void Work(float dt,ref float x,ref float z)
        {
            AnimateDoors(dt);
            Chips=Math.Max(0,Chips-dt);
            for(int i=0;i<camp.cooldown.Length;i++)
                if(camp.cooldown[i]>0 && (camp.cooldown[i]=Math.Max(0,camp.cooldown[i]-dt))==0)
                {
                    if(CoveredSite(i))camp.cooldown[i]=1;
                    else Revision++;
                }
            Animal a=animals[0];
            Recovery=0;
            bool moving=autoWalk || x*x+z*z>.0001f;
            int warmth=Indoors?10:0;
            foreach(var b in camp.buildings)
                if(b.kind<2 && Dist2(a.x-b.x,a.z-b.z)<16)
                    warmth=Math.Max(warmth,b.kind==0?4:8);
            Cold=InField && !autoWalk && warmth==0 && (day<.25f || day>=.75f);
            if(Cold)a.energy=Math.Max(0,a.energy-.7f*dt);
            if(moving){Working=-1;Swing=approach=0;return;}
            if(Working<0)
            {
                Recovery=warmth;
                a.energy=Math.Min(100,a.energy+Recovery*dt);
                return;
            }
            int id=Working;
            var node=sites[id];
            float d=DistanceTo(id);
            if(a.energy<2 || d>Reach+.5f || approach>9){CancelWork();return;}
            float range=a.gene.size*(1.84f+.8f*a.gene.length)+node.radius*.81f;
            float dx=node.point.x-a.x,dz=node.point.z-a.z;
            float forward=Sin(a.yaw)*dx+Cos(a.yaw)*dz;
            // Back away from a trunk if the player started directly on it.
            if(d<range-.57f && Swing==0)
            {
                approach+=dt;
                float back=Math.Min(2.4f*dt,range-.47f-d);
                float ax=d<.001f?Sin(a.yaw):dx/d,az=d<.001f?Cos(a.yaw):dz/d;
                if(Dist2(a.x-ax*back,a.z-az*back)<MapRadius*MapRadius)
                {
                    a.x-=ax*back;a.z-=az*back;
                    a.phase+=back*Tau/Rig.Stride(a.gene);
                    return;
                }
            }
            if(d>range || forward<.97f*d)
            {
                approach+=dt;
                // Aim without advancing when the target is already close.
                if(d<=range)
                {
                    float error=(float)Math.Atan2(dx,dz)-a.yaw;
                    float turn=Limit((float)Math.Atan2(Sin(error),Cos(error)),-3.6f*dt,3.6f*dt);
                    a.yaw=(a.yaw+turn)%Tau;
                    a.phase+=Math.Abs(turn)*2;
                }
                else {x=dx/d;z=dz/d;}
                return;
            }
            bool tool=node.stone?camp.pick:camp.axe;
            float old=Swing;
            Swing+=dt/(tool?.43f:.68f);
            if(old<.55f && Swing>=.55f)
            {
                Chips=.4f;
                LastHit=id;
                a.energy-=2;
                if(node.stone)camp.stone=Math.Min(999,camp.stone+(tool?3:2));
                else camp.wood=Math.Min(999,camp.wood+(tool?3:2));
                if(++camp.hits[id]>=4)
                {
                    camp.hits[id]=0;
                    camp.cooldown[id]=90;
                    Revision++;
                    Working=-1;
                    Swing=0;
                }
            }
            if(Swing>=1)Swing-=1;
        }

        public void AimAt(float yaw) => Aim=yaw%Tau;
        public void Rotate()
        {
            if(Blueprint>=Foundation)
            {
                int count=Blueprint==Roof?2:Blueprint==Foundation?(CurrentTile==null?5:4):4;
                slot=(slot+1)%count;
            }
            else rotation=(rotation+Tau/8)%Tau;
        }
        public Building PreviewBuilding()
        {
            var a=animals[0];
            if(Blueprint>=Foundation)return ModulePreview();
            float dist=Blueprint==1?3.92f:3.55f;
            return new Building {kind=Blueprint,x=a.x-Sin(Aim-.79f)*dist,z=a.z-Cos(Aim-.79f)*dist,yaw=(Aim+rotation)%Tau};
        }
        public string CostError(int k)
        {
            if(k<0 || k>=Recipes.Length)return "Select a recipe";
            if(k==3 && camp.axe || k==4 && camp.pick)return "Already equipped";
            if((k<3 || k>=Foundation) && camp.buildings.Length>=Camp.Limit)return "Camp is full";
            if(camp.wood<WoodCost[k] || camp.stone<StoneCost[k])return "Gather more wood and stone";
            return "";
        }
        public string Select(int k)
        {
            string error=CostError(k);
            if(error!="")return error;
            CancelWork();
            if(k<3 || k>=Foundation)Blueprint=k;
            else
            {
                if(k==3)camp.axe=true; else camp.pick=true;
                Spend(k);
            }
            return "";
        }
        void Spend(int k){camp.wood-=WoodCost[k];camp.stone-=StoneCost[k];}
        bool Dry(Building b)
        {
            float r=Footprint[b.kind];
            return Dist2(b.x,b.z)<(MapRadius-r)*(MapRadius-r) &&
                Math.Abs(b.x-Stream(b.z))>2.65f+r && Height(b.x,b.z)>.17f;
        }
        static bool Overlap(Building a,Building b)
        {
            if(a.kind>=Foundation || b.kind>=Foundation)
            {
                if(a.kind<Foundation)return Overlap(b,a);
                if(b.kind<Foundation)return a.kind==Foundation && TouchesTile(b.x,b.z,Footprint[b.kind]+.12f,a);
                return At(a,b.x,b.z) && (a.kind==b.kind || Edge(a.kind) && Edge(b.kind));
            }
            float r=Footprint[a.kind]+Footprint[b.kind];
            return Dist2(a.x-b.x,a.z-b.z)<r*r;
        }
        public string PlacementError()
        {
            string error=CostError(Blueprint);
            if(error!="")return error;
            if(Blueprint>=Foundation)return ModuleError(PreviewBuilding());
            var b=PreviewBuilding();
            if(!Dry(b))return "Find dry ground inside the valley";
            float r=Footprint[b.kind];
            foreach(var n in sites)
                if(Dist2(b.x-n.point.x,b.z-n.point.z)<(r+n.radius)*(r+n.radius))return "Resource site in the way";
            foreach(var item in camp.buildings)if(Overlap(item,b))return "Too close to another structure";
            if(InField && hunt.absent<=0 && Dist2(b.x-hunt.beast.x,b.z-hunt.beast.z)<(r+.6f)*(r+.6f))return "Predator in the way";
            foreach(var a in animals)
                if(Dist2(b.x-a.x,b.z-a.z)<(r+.6f)*(r+.6f))return "Creature in the way";
            return "";
        }
        public string Place()
        {
            string error=PlacementError();
            if(error!="")return error;
            var b=PreviewBuilding();
            Array.Resize(ref camp.buildings,camp.buildings.Length+1);
            camp.buildings[camp.buildings.Length-1]=b;
            salvageIndex=-1;
            if(b.kind==Foundation)FloorRevision++;
            Spend(b.kind);
            Revision++;
            CancelWork();
            return "";
        }
        public int Nearby()
        {
            float min=25;
            int id=-1;
            for(int i=0;i<camp.buildings.Length;i++)
            {
                var b=camp.buildings[i];
                float d=Dist2(b.x-animals[0].x,b.z-animals[0].z);
                if(i==salvageIndex && d<25)return i;
                if(d<min){min=d;id=i;}
            }
            return id;
        }
        public string Salvage()
        {
            int i=Nearby();
            if(i<0)return "Move within 5 m of a structure";
            CancelWork();
            var items=camp.buildings;
            if(items[i].cooking>0)return "Wait for the roast to finish";
            string error=SupportError(items[i]);
            if(error!="")return error;
            int k=items[i].kind;
            camp.wood=Math.Min(999,camp.wood+WoodCost[k]/2);
            camp.stone=Math.Min(999,camp.stone+StoneCost[k]/2);
            RemoveBuilding(i);
            return "";
        }

        void RemoveBuilding(int i)
        {
            var items=camp.buildings;
            salvageIndex=-1;
            var removed=items[i];
            if(removed.kind==Foundation)FloorRevision++;
            Array.Copy(items,i+1,items,i,items.Length-i-1);
            Array.Resize(ref camp.buildings,items.Length-1);
            if(Edge(removed.kind))
                for(int j=camp.buildings.Length-1;j>=0;j--)
                {
                    var roof=camp.buildings[j];
                    if(roof.kind==Roof && Borders(roof,removed) && Supports(roof)<2)RemoveBuilding(j);
                }
            Revision++;
        }

        // Push the body out along the shortest axis of the nearest fence log.
        void BlockFence(Animal a,ref float x,ref float z)
        {
            foreach(var b in camp.buildings)
            {
                if(!Panel(b.kind) || Dist2(b.x-x,b.z-z)>18)continue;
                float s=Sin(b.yaw),c=Cos(b.yaw);
                float t=Limit((x-b.x)*c-(z-b.z)*s,-Extent(b),Extent(b));
                if(b.open && Math.Abs(t)<1.92f)t=t<0?-1.92f:1.92f;
                float dx=x-b.x-c*t,dz=z-b.z+s*t,d=Sqrt(dx*dx+dz*dz);
                float r=.19f+.48f*a.gene.size;
                if(d>=r)continue;
                if(d<.0001f){x+=s*r;z+=c*r;}
                else {x+=dx*(r/d-1);z+=dz*(r/d-1);}
            }
        }

        bool ValidCamp()
        {
            // Previous releases have no camp field.
            if(camp==null)camp=new Camp();
            if(camp.wood<0 || camp.wood>999 || camp.stone<0 || camp.stone>999 ||
               camp.hits?.Length!=Camp.Capacity || camp.cooldown?.Length!=Camp.Capacity ||
               camp.buildings==null || camp.buildings.Length>Camp.Limit)return false;
            for(int i=0;i<Camp.Capacity;i++)
                if(camp.hits[i]<0 || camp.hits[i]>=4 || !(camp.cooldown[i]>=0 && camp.cooldown[i]<=90)
                   || camp.cooldown[i]>0 && camp.hits[i]!=0)return false;
            for(int i=0;i<camp.buildings.Length;i++)
            {
                var b=camp.buildings[i];
                if(b==null || b.kind<0 || b.kind>Roof || b.kind==3 || b.kind==4 || b.open && b.kind!=Door || b.damage<0 || b.damage>=Building.Strength(b.kind) || !(Math.Abs(b.yaw)<=Tau) || !(Dist2(b.x,b.z)<=MapRadius*MapRadius))return false;
                if(!(b.cooking>=0 && b.cooking<=6) || b.kind!=0 && b.cooking>0)return false;
                if(b.kind==Foundation?!LevelSite(b):b.kind<Foundation && !Dry(b))return false;
                for(int j=0;j<i;j++)if(Overlap(b,camp.buildings[j]))return false;
            }
            foreach(var b in camp.buildings)if(b.kind>Foundation && !Attached(b))return false;
            return true;
        }
    }
}
