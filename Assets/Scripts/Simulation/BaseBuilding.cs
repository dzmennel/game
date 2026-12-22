using System;
using System.Collections.Generic;

namespace Genesis
{
    public partial class World
    {
        public const int Foundation=5, Wall=6, Door=7, Roof=8;
        public const float Tile=6, Half=Tile/2, Deck=1.48f;
        static readonly int[] East={0,1,0,-1}, North={1,0,-1,0};
        static float Cell(float x)=>Tile*(float)Math.Floor(x/Tile+.5f);
        static bool At(Building b,float x,float z)=>b.x==x && b.z==z;
        static bool Edge(int k)=>k==Wall || k==Door;
        static bool Panel(int k)=>k==2 || Edge(k);
        static float Extent(Building b)=>b.kind==2?1.15f:Half;
        internal bool Exterior {get; private set;}
        internal void ToggleView()=>Exterior=!Exterior;
        internal Building Cutaway=>Exterior?null:CurrentTile;
        internal void LoadDoors()
        {
            foreach(var b in camp.buildings)if(b.kind==Door)b.slide=b.open?1:0;
        }
        internal string Side(Building b)
        {
            if(!Edge(b.kind))return "";
            return " · "+new[]{"N","E","S","W"}[(int)Math.Round(b.yaw*4/Tau)&3];
        }
        internal string PartLabel(int id)=>id<0?"":Recipes[camp.buildings[id].kind]+Side(camp.buildings[id]);
        readonly int[] sockets=new int[4];
        int slot, salvageIndex=-1;

        Building Part(int kind,float x,float z)
        {
            foreach(var b in camp.buildings)
                if(b.kind==kind && At(b,x,z))return b;
            return null;
        }
        Building Boundary(float x,float z)
        {
            foreach(var b in camp.buildings)
                if(Edge(b.kind) && At(b,x,z))return b;
            return null;
        }
        internal Building FloorAt(float x,float z)=>Part(Foundation,Cell(x),Cell(z));
        internal float SurfaceHeight(float x,float z)=>FloorAt(x,z)==null?Height(x,z):Deck;
        internal Building CurrentTile=>FloorAt(animals[0].x,animals[0].z);
        internal bool OnBase=>CurrentTile!=null;
        internal int FloorRevision {get; private set;}
        internal int DoorFrame {get; private set;}

        // A shared boundary is stored once at its midpoint, regardless of which
        // room was built first. Snap to a nearby tile from either side of a wall.
        Building Anchor()
        {
            var a=animals[0];
            float best=36;
            Building result=null;
            foreach(var b in camp.buildings)
            {
                if(b.kind!=Foundation)continue;
                float d=Dist2(b.x-a.x,b.z-a.z);
                if(d<best){best=d;result=b;}
            }
            return result;
        }
        Building ModulePreview()
        {
            var a=animals[0];
            var tile=Blueprint==Foundation?CurrentTile:Anchor();
            var b=new Building{kind=Blueprint,x=tile?.x??Cell(a.x),z=tile?.z??Cell(a.z)};
            if(Blueprint==Roof){b.yaw=slot%2*Tau/4;return b;}
            if(tile==null && Blueprint==Foundation && slot==0)return b;
            int first=(int)Math.Round(Aim/(Tau/4))+(Blueprint==Door?0:2);
            int start=tile==null && Blueprint==Foundation?slot-1:slot;
            // Put doors on the near side by default and walls on the far side.
            int available=0;
            // Offer outside edges first. Interior partitions remain reachable with R.
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<4;i++)
            {
                int side=(first+i)&3;
                float x=East[side]*Half,z=North[side]*Half;
                bool shared=Part(Foundation,b.x+x*2,b.z+z*2)!=null;
                if(shared!=(pass==1))continue;
                if(Blueprint==Foundation?shared:Boundary(b.x+x,b.z+z)!=null)continue;
                sockets[available++]=side;
            }
            int chosen=available==0?first&3:sockets[start%available];
            float step=Blueprint==Foundation?Tile:Half;
            b.x+=step*East[chosen];b.z+=step*North[chosen];
            b.yaw=Blueprint==Foundation?0:chosen*Tau/4;
            return b;
        }

        static bool TouchesTile(float x,float z,float r,Building tile)
        {
            float dx=Math.Max(0,Math.Abs(x-tile.x)-Half);
            float dz=Math.Max(0,Math.Abs(z-tile.z)-Half);
            return dx*dx+dz*dz<r*r;
        }
        internal bool CoveredSite(int i)
        {
            if(i>=sites.Count)return false;
            var n=sites[i];
            foreach(var b in camp.buildings)
                if(b.kind==Foundation && TouchesTile(n.point.x,n.point.z,n.radius,b))return true;
            return false;
        }
        bool LevelSite(Building b)
        {
            if(Cell(b.x)!=b.x || Cell(b.z)!=b.z || b.yaw!=0)return false;
            for(int i=-1;i<=1;i++)
            for(int j=-1;j<=1;j++)
            {
                float x=b.x+Half*i,z=b.z+Half*j;
                if(Dist2(x,z)>MapRadius*MapRadius || Math.Abs(x-Stream(z))<3.1f)return false;
                float y=Height(x,z);
                if(y<.36f || y>Deck-.02f)return false;
            }
            return true;
        }
        int Supports(Building tile,Building ignore=null)
        {
            int n=0;
            for(int i=0;i<4;i++)
            {
                var b=Boundary(tile.x+Half*East[i],tile.z+Half*North[i]);
                if(b!=null && b!=ignore)n++;
            }
            return n;
        }
        static bool Borders(Building tile,Building edge)=>Dist2(tile.x-edge.x,tile.z-edge.z)==Half*Half;
        bool Attached(Building b)
        {
            if(!(b.yaw==0 || b.yaw==Tau/4 || b.yaw==Tau/2 || b.yaw==3*Tau/4))return false;
            if(b.kind==Roof)return Part(Foundation,b.x,b.z)!=null && Supports(b)>=2;
            if(b.yaw==0 || b.yaw==Tau/2)
                return Part(Foundation,b.x,b.z-Half)!=null || Part(Foundation,b.x,b.z+Half)!=null;
            return Part(Foundation,b.x-Half,b.z)!=null || Part(Foundation,b.x+Half,b.z)!=null;
        }
        static bool InPanel(Building b,Animal a)
        {
            float x=a.x-b.x,z=a.z-b.z,r=.22f+.48f*a.gene.size;
            return Math.Abs(x*Sin(b.yaw)+z*Cos(b.yaw))<r && Math.Abs(x*Cos(b.yaw)-z*Sin(b.yaw))<Half+r;
        }
        bool Occupied(Building b)
        {
            foreach(var a in animals)if(InPanel(b,a))return true;
            return hunt.absent<=0 && InPanel(b,hunt.beast);
        }
        string ModuleError(Building b)
        {
            if(b.kind==Foundation)
            {
                if(!LevelSite(b))return "Choose level, dry ground";
                foreach(var other in camp.buildings)
                    if(Overlap(b,other))return "Site occupied · R to change site";
                for(int i=0;i<sites.Count;i++)
                {
                    var n=sites[i];
                    if(camp.cooldown[i]<=0 && TouchesTile(n.point.x,n.point.z,n.radius,b))
                        return n.stone?"Mine the boulder first":"Chop the tree first";
                }
                if(hunt.absent<=0 && TouchesTile(hunt.beast.x,hunt.beast.z,.6f,b))return "Predator in the way";
                return "";
            }
            if(Anchor()==null)return "Build a foundation within 6 m";
            if(b.kind==Roof)
            {
                if(Part(Roof,b.x,b.z)!=null)return "Roof already fitted";
                if(Supports(b)<2)return "Add at least two walls or doors";
                return "";
            }
            if(Boundary(b.x,b.z)!=null)return "No free edges on this foundation";
            if(Occupied(b))return "Move clear of the edge";
            return "";
        }

        internal Building NearbyDoor()
        {
            Building best=null;
            float min=4.5f*4.5f;
            foreach(var b in camp.buildings)
            {
                if(b.kind!=Door)continue;
                float d=Dist2(b.x-animals[0].x,b.z-animals[0].z);
                if(d<min){min=d;best=b;}
            }
            return best;
        }
        public string ToggleDoor()
        {
            var b=NearbyDoor();
            if(!InField || Fallen || b==null)return "Move within 4.5 m of a door";
            if(b.open && Occupied(b))return "Clear the doorway first";
            b.open=!b.open;
            Revision++;
            return "";
        }
        void AnimateDoors(float dt)
        {
            foreach(var b in camp.buildings)
            {
                if(b.kind!=Door)continue;
                if(b.open && b.slide<1){b.slide=Math.Min(1,b.slide+dt*2);DoorFrame++;}
                else if(!b.open && b.slide>0){b.slide=Math.Max(0,b.slide-dt*2);DoorFrame++;}
            }
        }

        // Every unwalled side must lead to another roofed room. Walk the
        // connected floor plan so opening an outer door vents the entire hall.
        Building cachedRoom;
        int checkedRoom=-1;
        internal bool Indoors
        {
            get
            {
                var tile=CurrentTile;
                if(tile!=cachedRoom || checkedRoom!=Revision)
                {
                    isInside=Enclosed(tile);
                    checkedRoom=Revision;
                    cachedRoom=tile;
                }
                return isInside;
            }
        }
        bool isInside;
        readonly HashSet<Building> visited=new HashSet<Building>();
        readonly Queue<Building> queue=new Queue<Building>();
        internal bool Enclosed(Building start)
        {
            if(start==null)return false;
            visited.Clear();queue.Clear();
            queue.Enqueue(start);visited.Add(start);
            while(queue.Count>0)
            {
                var tile=queue.Dequeue();
                if(Part(Roof,tile.x,tile.z)==null)return false;
                for(int i=0;i<4;i++)
                {
                    float x=East[i]*Half,z=North[i]*Half;
                    var edge=Boundary(tile.x+x,tile.z+z);
                    if(edge!=null && !edge.open)continue;
                    var next=Part(Foundation,tile.x+2*x,tile.z+2*z);
                    if(next==null)return false;
                    if(visited.Add(next))queue.Enqueue(next);
                }
            }
            return true;
        }
        internal Building Home()
        {
            for(int i=camp.buildings.Length-1;i>=0;i--)
            {
                var b=camp.buildings[i];
                if(b.kind==Foundation && Enclosed(b))return b;
            }
            return null;
        }

        public void NextSalvage()
        {
            int first=Nearby();
            if(first<0)return;
            for(int n=1;n<=camp.buildings.Length;n++)
            {
                int i=(first+n)%camp.buildings.Length;
                var b=camp.buildings[i];
                if(Dist2(b.x-animals[0].x,b.z-animals[0].z)<25){salvageIndex=i;return;}
            }
        }
        string SupportError(Building b)
        {
            foreach(var other in camp.buildings)
            {
                if(b.kind==Foundation && (other.kind==Roof && At(other,b.x,b.z) || Edge(other.kind) && Borders(b,other)))
                    return "Remove the roof and edges first";
                if(Edge(b.kind) && other.kind==Roof && Borders(other,b) && Supports(other,b)<2)
                    return "Remove the roof first";
            }
            return "";
        }
    }
}
