using System;
using System.IO;
using UnityEngine;

namespace Genesis
{
    public partial class Lab
    {
        enum View { Editor, World, Lineage, Lab }
        View view;
        bool menu, manualPause;
        int partner=1, variant, history=-1, hidden, gait;
        Gene previewGene;
        string title="Lumira", seedText="", nameText="", notice="";
        float nextSave, noticeUntil;
        GUIStyle label, field;
        readonly Snapshot[] slots=new Snapshot[2];

        static Color Shade(int rgb,float a=1) => new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);
        static readonly Color Panel=Shade(0x0b1219,.965f), Tile=Shade(0x222d32), Hover=Shade(0x315260),
            White=Shade(0xf4f8fa), Muted=Shade(0xa5c3ca), Mint=Shade(0xf1bc8e), Dark=Shade(0x082c28);

        float Scale => Mathf.Min(Screen.width/1216f,Screen.height/764f);
        static string PathFor(int i) => Path.Combine(Application.persistentDataPath,i==0?"Genesis-manual.json":"Genesis-auto.json");
        static Snapshot Parse(string json) => JsonUtility.FromJson<Snapshot>(json);

        partial void InitUI()
        {
            nextSave=Time.unscaledTime+45;
            ReadSlots();
            if(slots[1]!=null) Restore(slots[1]);
            panelWidth=Mathf.RoundToInt(366*Scale);
        }

        partial void TickUI()
        {
            panelWidth=Mathf.RoundToInt(366*Scale);
            paused=manualPause || view==View.Lineage || menu;
            world.autoWalk=gait>0;
            if (!paused && Time.unscaledTime>=nextSave) Save(1);
        }

        void OnApplicationQuit()
        {
            if(stage==Stage.Lab && world!=null) Save(1);
            if(stage==Stage.Ocean && ocean!=null && !ocean.dead) SaveOcean(false);
        }

        void Notify(string text)
        {
            notice=text;
            noticeUntil=Time.unscaledTime+3;
        }

        void Save(int index)
        {
            if(index==1) nextSave=Time.unscaledTime+45;
            try
            {
                Snapshot snap=Snapshot.Capture(world,title);
                if(!snap.Valid()) throw new InvalidDataException();
                string json=JsonUtility.ToJson(snap);
                SaveSlot.Write(PathFor(index),json,Parse);
                slots[index]=Parse(json);
                Notify(index==0?"World saved":"Autosaved");
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                Notify("Save failed");
            }
        }

        void ReadSlots()
        {
            for(int i=0;i<slots.Length;i++)
            {
                slots[i]=null;
                try
                {
                    string path=PathFor(i);
                    slots[i]=SaveSlot.Read(path,Parse) ?? SaveSlot.Read(path+".bak",Parse);
                }
                catch(Exception ex)
                {
                    Debug.LogException(ex);
                    Notify("Save unavailable");
                }
            }
        }

        void Restore(Snapshot data)
        {
            title=data.name;
            view=View.Editor;
            manualPause=menu=false;
            history=-1;
            partner=1;
            variant=gait=0;
            previewGene=null;
            LoadWorld(data.world);
            nextSave=Time.unscaledTime+45;
        }

        void ToggleMenu()
        {
            menu=!menu;
            if(menu)
            {
                seedText=world.seed.ToString();
                nameText=title;
                ReadSlots();
            }
            GUI.FocusControl(null);
        }

        void RefreshPreview()
        {
            if(view!=View.Lineage) { previewGene=null; return; }
            if(history<0) previewGene=world.PreviewChild(partner,variant,out hidden);
            else
            {
                var entry=world.lineage[history];
                previewGene=entry.child;
                hidden=entry.hiddenColor;
            }
        }

        void SwitchTo(View next)
        {
            world.CancelWork();
            showHabitat=false;
            gait=0;
            view=next;
            history=-1;
            RefreshPreview();
        }

        static void Box(float x,float y,float width,float height,Color color,float radius=8)
        {
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        void Text(float x,float y,float w,float h,string value,int size,Color tint,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            label.fontSize=size;
            label.alignment=align;
            label.normal.textColor=tint;
            label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            GUI.Label(new Rect(x,y,w,h),value,label);
        }

        bool Button(float x,float y,float w,float h,string caption,bool selected=false,bool enabled=true)
        {
            Rect r=new Rect(x,y,w,h);
            bool over=enabled && r.Contains(Event.current.mousePosition);
            Box(x,y,w,h,selected?Mint:over?Hover:Tile);
            Text(x,y,w,h,caption,15,!enabled?Muted:selected?Dark:White,true,TextAnchor.MiddleCenter);
            return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        void Section(int y,string caption)
        {
            Text(20,y,298,24,caption,13,Muted,true);
        }

        void Pair(int y,string caption,string value)
        {
            Text(20,y,195,26,caption,15,Muted);
            Text(145,y,169,26,value,15,White,true,TextAnchor.MiddleRight);
        }

        float Slider(int y,string caption,float value,float min=.7f,float max=1.35f,string exact=null)
        {
            Pair(y,caption,exact??Mathf.RoundToInt(value*100)+"%");
            float next=GUI.HorizontalSlider(new Rect(20,y+30,294,24),value,min,max);
            return Mathf.Clamp(next,min,max);
        }

        void Keyboard()
        {
            var e=Event.current;
            if(e.type!=EventType.KeyDown) return;
            if(view==View.World && world.Fallen && !menu)
            {
                if(e.keyCode==KeyCode.Return)Revive();
                e.Use();
                return;
            }
            if(view==View.World && !menu && (world.Working>=0 || world.Blueprint>=0) && e.keyCode==KeyCode.Escape) world.CancelWork();
            else if(e.keyCode==KeyCode.Escape) ToggleMenu();
            else if(menu) return;
            else if(view==View.World && !paused && e.keyCode==KeyCode.X)Result(world.Drink());
            else if(view==View.World && !paused && e.keyCode==KeyCode.C)Result(world.Cook());
            else if(view==View.World && !paused && e.keyCode==KeyCode.Z)Result(world.Eat());
            else if(view==View.World && !paused && e.keyCode==KeyCode.V)Result(world.ToggleDoor());
            else if(view==View.World && e.keyCode==KeyCode.H)world.ToggleView();
            else if(view==View.World && e.keyCode==KeyCode.B){showHabitat=false;baseTab=!baseTab;}
            else if(view==View.World && !paused && e.keyCode>=KeyCode.Alpha1 && e.keyCode<=KeyCode.Alpha4)
            {
                showHabitat=false;baseTab=true;
                Result(world.Select(World.Foundation+(int)e.keyCode-(int)KeyCode.Alpha1));
            }
            else if(view==View.World && !paused && e.keyCode==KeyCode.Q) Result(world.Bite());
            else if(view==View.World && !paused && e.keyCode==KeyCode.G) Result(world.Roar());
            else if(view==View.World && !paused && e.keyCode==KeyCode.T) Result(world.Repair());
            else if(view==View.World && !paused && (e.keyCode==KeyCode.E || e.keyCode==KeyCode.F)) Result(world.Gather(e.keyCode==KeyCode.F));
            else if(view==View.World && world.Blueprint>=0 && e.keyCode==KeyCode.R) world.Rotate();
            else if(view==View.World && !paused && world.Blueprint>=0 && e.keyCode==KeyCode.Return) Result(world.Place());
            else if(e.keyCode==KeyCode.F3) showDebug=!showDebug;
            else if(e.keyCode==KeyCode.P && view!=View.Lineage) manualPause=!manualPause;
            else if(e.keyCode==KeyCode.S && (e.control || e.command)) Save(0);
            else return;
            e.Use();
        }

        void OnGUI()
        {
            if(lens==null) return;
            if(label==null)
            {
                label=new GUIStyle(GUIStyle.none){ clipping=TextClipping.Clip,richText=false };
                field=new GUIStyle(GUI.skin.textField){ fontSize=17,alignment=TextAnchor.MiddleLeft };
            }
            var old=GUI.matrix;
            float s=Scale, width=Screen.width/s, height=Screen.height/s;
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            if(stage!=Stage.Lab)
            {
                OceanGUI(width,height);
                GUI.matrix=old;
                return;
            }
            Keyboard();
            if(view==View.World && world.Fallen && !menu)
            {
                float x=(width-450)/2,y=height/2-104;
                Box(x,y,450,208,Panel);
                Text(x+26,y+16,398,50,"Fallen",28,White,true);
                Text(x+26,y+72,398,36,"Lost pack    "+world.hunt.packWood+" wood    "+world.hunt.packStone+" stone",17,Muted);
                if(Button(x+26,y+130,398,48,"Enter    Respawn",true))Revive();
                GUI.matrix=old;
                return;
            }

            GUI.enabled=!menu;
            Box(16,16,width-32,66,Panel,14);
            if(Button(30,29,169,40,"<  Main menu"))
            {
                world.CancelWork();
                Save(1);
                ShowTitle();
                GUI.matrix=old;
                return;
            }
            if(Button(217,29,150,40,"Creature editor",view==View.Editor)) SwitchTo(View.Editor);
            if(Button(377,29,115,40,"Survival",view==View.World)) SwitchTo(View.World);
            if(Button(502,29,140,40,"Lineage",view==View.Lineage)) SwitchTo(View.Lineage);
            if(Button(652,29,86,40,"Lab",view==View.Lab)) SwitchTo(View.Lab);
            if(Button(width-355,29,137,40,"Save")) Save(0);
            if(Button(width-208,29,175,40,"Manage worlds")) ToggleMenu();

            GUI.BeginGroup(new Rect(16,98,334,626));
            Box(0,0,334,626,Panel,14);
            Text(20,16,294,22,"GENERATION  "+world.generation.ToString("D2"),13,Mint,true);
            Text(20,38,294,42,title,25,White,true);
            Box(20,84,294,1,Tile,0);
            switch(view)
            {
                case View.Editor: EditorPanel(); break;
                case View.World: WorldPanel(); break;
                case View.Lineage: LineagePanel(); break;
                case View.Lab: LabPanel(); break;
            }
            GUI.EndGroup();

            if(showDebug) Diagnostics(width);
            float middle=(width+350)/2;
            if(view==View.World)
            {
                HuntPanel(width);
                Box(middle-278,height-86,556,66,Panel);
                Text(middle-258,height-72,380,39,"WASD move    Shift sprint    Drag to aim",15,White);
                if(Button(middle+132,height-73,130,40,manualPause?"Resume":"Pause",manualPause)) manualPause=!manualPause;
            }
            else if(view!=View.Lineage)
            {
                GUI.BeginGroup(new Rect(middle-265,height-86,530,66));
                Box(0,0,530,66,Panel,14);
                if(Button(12,13,119,40,"Free",gait==0)) gait=0;
                if(Button(139,13,119,40,"Walk",gait==1)) gait=1;
                if(Button(266,13,119,40,"Run",gait==2)) gait=2;
                if(Button(393,13,125,40,manualPause?"Resume":"Pause",manualPause)) manualPause=!manualPause;
                GUI.EndGroup();
            }
            else
            {
                Box(middle-249,height-99,498,80,Panel);
                Text(middle-249,height-90,498,29,history<0?"Offspring preview":
                    "Historical preview",16,Mint,true,TextAnchor.MiddleCenter);
                Text(middle-249,height-58,498,26,
                    "Body  "+previewGene.length.ToString("P0")+
                    "      Leg length  "+previewGene.height.ToString("P0")+
                    "      Tail  "+previewGene.tail.ToString("P0"),15,White,false,TextAnchor.MiddleCenter);
            }

            GUI.enabled=true;
            if(menu) WorldMenu(width,height);
            if(Time.unscaledTime<noticeUntil)
            {
                Box(width*.5f-190,95,380,41,Dark);
                Text(width*.5f-190,95,380,41,notice,16,Mint,true,TextAnchor.MiddleCenter);
            }
            GUI.matrix=old;
        }

        static readonly string[] Markings = { "Stripes", "Spots", "Marble" };

        void EditorPanel()
        {
            var g=world.animals[0].gene;
            Section(99,"SKIN COLOR");
            for(int i=0;i<Palette.Colors.Length;i++)
            {
                float x=20+i*50;
                Rect r=new Rect(x,129,42,40);
                if(i==g.color || r.Contains(Event.current.mousePosition))
                    Box(x,129,42,40,i==g.color?White:Muted,20);
                Box(x+4,133,34,32,Shade(Palette.Colors[i]),16);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) g.color=i;
            }
            Section(179,"MARKINGS");
            for(int i=0;i<Markings.Length;i++)
                if(Button(20+100*i,206,94,34,Markings[i],g.pattern==i)) g.pattern=i;
            Section(249,"LEG COUNT");
            for(int i=0;i<4;i++)
            {
                int count=2+2*i;
                if(Button(20+75*i,276,69,34,count.ToString(),g.legs==count)) g.legs=count;
            }
            g.size=Slider(319,"Size",g.size);
            g.length=Slider(374,"Body length",g.length);
            g.height=Slider(429,"Leg length",g.height);
            g.tail=Slider(484,"Tail length",g.tail);
            if(Button(20,556,174,44,"Random mutation",true)) world.Mutate();
            if(Button(204,556,110,44,"Reset form")) world.animals[0].gene=new Gene();
        }

        void Revive()
        {
            world.Respawn();
            rigs[0]=new Rig();
            manualPause=false;
            Save(1);
        }

        void HuntPanel(float width)
        {
            var h=world.hunt;
            int id=world.RepairTarget();
            float size=244+(id>=0?46:0)+(h.HasPack?32:0);
            GUI.BeginGroup(new Rect(width-356,98,340,size));
            Box(0,0,340,size,Panel);
            Pair(10,"Health",Mathf.CeilToInt(h.health)+" / 100");
            string status=h.absent>0?"Returns in "+Mathf.CeilToInt(h.absent)+"s":
                h.windup>0?(h.siege?"Siege":"Dodge!")+"  "+h.windup.ToString("F1")+"s":
                h.grace>0?"Safe "+Mathf.CeilToInt(h.grace)+"s":h.vitality+" HP";
            Pair(38,"Ashmaw    "+world.EnemyDistance.ToString("F1")+" m",status);
            if(Button(20,73,143,39,world.BiteBlocked?"Blocked":"Q    Bite",false,!paused && h.bite<=0 && h.absent<=0 && !world.BiteBlocked))Result(world.Bite());
            if(Button(171,73,143,39,"G    Roar",false,!paused && !world.Fighting && h.absent<=0))Result(world.Roar());
            if(id>=0 && Button(20,119,294,39,"T    Repair • 1 wood + 1 stone",false,!paused))Result(world.Repair());
            if(h.HasPack)
            {
                float dx=h.packX-world.animals[0].x,dz=h.packZ-world.animals[0].z;
                Pair((int)size-153,"Dropped supplies",Mathf.Sqrt(dx*dx+dz*dz).ToString("F1")+" m");
            }
            var supplies=world.supplies;
            int y=(int)size-116;
            Pair(y,"Food   "+Mathf.CeilToInt(supplies.food),"Water   "+Mathf.CeilToInt(supplies.water));
            var fire=world.Hearth();
            Pair(y+27,"Meat   "+supplies.meat+"   Roast   "+supplies.meals,world.AtWater?"At river":"River "+Mathf.CeilToInt(world.RiverDistance)+" m");
            if(Button(20,y+59,92,37,"X  Drink",false,!paused && world.AtWater))Result(world.Drink());
            if(Button(121,y+59,92,37,fire!=null && fire.cooking>0?Mathf.CeilToInt(fire.cooking)+"s":"C  Cook",false,!paused && fire!=null && fire.cooking==0))Result(world.Cook());
            if(Button(222,y+59,92,37,"Z  Eat",false,!paused && supplies.meals>0))Result(world.Eat());
            GUI.EndGroup();
        }

        void Result(string error)
        {
            if(error!="")Notify(error);
        }

        void HabitatPanel()
        {
            Animal a=world.animals[0];
            int minutes=(int)(world.day*1440);
            string time=(minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
            world.day=Slider(99,"Time of day",world.day,0,.999999f,time);
            Section(160,"HABITAT");
            int food=0;
            foreach(var p in world.food) if(p.cooldown<=0) food++;
            Pair(189,"Seed",world.seed.ToString());
            Pair(219,"Animals",world.animals.Length.ToString());
            Pair(249,"Food patches",food+" / "+world.food.Length);
            Pair(279,"Energy",a.energy.ToString("F0")+"%");
            Box(20,311,294,6,Tile);
            if(a.energy>0) Box(20,311,294*a.energy/100,6,Mint);
            Pair(327,"Growth",a.growth.ToString("P0"));
            Pair(357,"Eaten",a.eaten.ToString());
            Section(402,"CONTROLS");
            Pair(432,"Move","WASD");
            Pair(462,"Sprint","Shift");
            Pair(492,"Orbit camera","Right drag");
            Pair(522,"Zoom","Wheel");
            Pair(552,"Pause","P");
            Pair(582,"Manage worlds","Esc");
        }

        bool showHabitat,baseTab;
        void WorldPanel()
        {
            if(Button(207,34,107,38,showHabitat?"Survival":"Habitat"))showHabitat=!showHabitat;
            if(showHabitat){HabitatPanel();return;}
            var c=world.camp;
            Pair(97,"Energy",world.animals[0].energy.ToString("F0")+" / 100");
            Pair(125,"Wood   "+c.wood,"Stone   "+c.stone);
            if(Button(20,163,143,39,"E   Chop",false,!paused))Result(world.Gather(false));
            if(Button(171,163,143,39,"F   Mine",false,!paused))Result(world.Gather(true));
            int id=world.Working;
            string detail=id>=0?"Harvesting   "+c.hits[id]+" / 4    •    Esc to stop":
                world.Indoors?"Enclosed   •   Warmth and respawn":world.Recovery>0?"Resting    +"+world.Recovery+" energy/s":world.Cold?"Cold night · Stay near camp":"Stand within 8 m of a tree or boulder";
            Text(20,207,294,30,detail,14,Mint);
            if(Button(20,241,140,30,"Camp & tools",!baseTab))baseTab=false;
            if(Button(171,241,143,30,"Base    B",baseTab))baseTab=true;
            int first=baseTab?World.Foundation:0;
            for(int i=first;i<(baseTab?World.Recipes.Length:World.Foundation);i++)
            {
                string price=(i==3 && c.axe || i==4 && c.pick)?"Equipped":World.WoodCost[i]+" + "+World.StoneCost[i];
                if(Button(20,278+(i-first)*43,294,38,World.Recipes[i]+"      "+price,world.Blueprint==i,!paused && world.CostError(i)==""))
                    Result(world.Select(i));
            }
            if(baseTab)
            {
                var door=world.NearbyDoor();
                if(Button(20,453,142,36,world.Exterior?"H   Return":"H   View base"))world.ToggleView();
                if(Button(170,453,144,36,door!=null && door.open?"V   Close door":"V   Open door",false,door!=null && !paused))
                    Result(world.ToggleDoor());
            }
            if(world.Blueprint>=0)
            {
                string reason=world.PlacementError();
                Text(20,496,294,32,reason==""?"Drag to aim   •   Esc to cancel":reason,14,Mint);
                if(Button(20,536,135,40,world.Blueprint==World.Foundation?"R   Next site":world.Blueprint==World.Wall || world.Blueprint==World.Door?"R   Next edge":"R   Rotate"))world.Rotate();
                if(Button(162,536,152,40,"Enter   Place",true,!paused && reason==""))Result(world.Place());
                if(Button(20,582,294,33,"Cancel"))world.CancelWork();
            }
            else
            {
                Text(20,497,294,30,baseTab?"Cost in wood + stone. Start with a floor.":"Rest by a fire or shelter for energy.",14,Muted);
                Text(20,527,294,30,baseTab?"Seal all edges and add a roof.":"Palisades block passing creatures.",14,Muted);
                int nearest=world.Nearby();
                if(nearest>=0)
                {
                    if(Button(20,569,226,39,"Dismantle "+world.PartLabel(nearest),false,!paused))Result(world.Salvage());
                    if(Button(252,569,62,39,"Next"))world.NextSalvage();
                }
            }
        }

        void GeneStrip(int y,string titleText,Gene g)
        {
            Box(20,y,294,36,Tile);
            Box(32,y+10,16,16,Shade(Palette.Colors[g.color]),8);
            Text(58,y,100,36,titleText,14,White,true);
            Text(127,y,176,36,Markings[g.pattern]+"   "+g.legs+" legs   "+g.size.ToString("P0"),13,Muted,false,TextAnchor.MiddleRight);
        }

        void LineagePanel()
        {
            Section(96,"CHOOSE A MATE");
            for(int i=1;i<=7;i++)
            {
                int x=20+(i-1)*43;
                if(Button(x,126,36,34,i.ToString(),history<0 && partner==i))
                {
                    partner=i;
                    history=-1;
                    RefreshPreview();
                }
                Box(x+4,163,28,4,Shade(Palette.Colors[world.animals[i].gene.color]));
            }
            Section(182,"OFFSPRING");
            for(int i=0;i<3;i++)
                if(Button(20+i*100,210,94,36,((char)('A'+i)).ToString(),history<0 && variant==i))
                {
                    variant=i;
                    history=-1;
                    RefreshPreview();
                }
            LineageEntry entry=history<0?null:world.lineage[history];
            GeneStrip(261,"Parent",entry?.parent??world.animals[0].gene);
            GeneStrip(302,"Mate "+(entry?.partner??partner),entry?.mate??world.animals[partner].gene);
            GeneStrip(343,"Child "+(char)('A'+(entry?.variant??variant)),previewGene);
            Text(20,386,246,28,"Hidden color",15,Muted);
            Box(292,390,20,20,Shade(Palette.Colors[hidden]),10);
            if(history>=0)
            {
                if(Button(20,428,294,43,"Back to breeding",true))
                {
                    history=-1;
                    RefreshPreview();
                }
            }
            else if(Button(20,428,294,43,"Play as offspring",true))
            {
                world.Succeed(partner,variant);
                rigs[0]=new Rig();
                rigs[0].Step(world.animals[0],world,0);
                gait=0;
                manualPause=false;
                SwitchTo(View.World);
                Notify("New generation "+world.generation);
            }
            Section(484,"HISTORY");
            if(world.lineage.Length==0)
                Text(20,518,294,48,"No offspring yet",15,Muted);
            for(int i=0;i<world.lineage.Length;i++)
            {
                if(Button(20+(i%4)*75,512+(i/4)*33,69,28,"G"+world.lineage[i].generation,history==i))
                {
                    history=i;
                    RefreshPreview();
                }
            }
        }

        void LabPanel()
        {
            Section(99,"BIOMOTION");
            if(Button(20,132,294,42,"Show skeleton",showRig)) showRig=!showRig;
            if(Button(20,184,294,42,"Diagnostics   F3",showDebug)) showDebug=!showDebug;
            Section(254,"GAIT TEST");
            var a=world.animals[0];
            Pair(286,"Speed",a.speed.ToString("F2")+" m/s");
            Pair(316,"Heading",(a.yaw*Mathf.Rad2Deg).ToString("F0")+"°");
            Pair(346,"Legs",a.gene.legs.ToString());
            Pair(376,"Breathing",rigs[0].pose.breath.ToString("F2"));
            Pair(406,"Blink",rigs[0].pose.blink.ToString("P0"));
            Pair(436,"Stride",Rig.Stride(a.gene).ToString("F2")+" m");
            Section(467,"CAMERA");
            if(Button(20,499,294,40,"Reset camera"))
            {
                yaw=1.04f;
                pitch=.14f;
                zoom=1;
            }
            Text(20,552,294,26,"Use the buttons below to test",15,Muted);
            Text(20,577,294,26,"each body shape in motion.",15,Muted);
        }

        void Diagnostics(float width)
        {
            int count=world.animals[0].gene.legs;
            int planted=0;
            Pose p=rigs[0].pose;
            GUI.BeginGroup(new Rect(width-273,98,257,397));
            Box(0,0,257,397,Panel,14);
            Text(16,15,225,29,"F3    /    BIOMOTION",15,Mint,true);
            Text(16,53,225,28,fps.ToString("F0")+" FPS     "+(1000/Mathf.Max(fps,.01f)).ToString("F1")+" ms",17,White,true);
            Text(16,86,225,22,models[0].geo.count+" vertices",14,Muted);
            if(previewGene==null)
            {
                Text(16,119,225,24,"Foot clearance",14,Mint,true);
                for(int i=0;i<count;i++)
                {
                    var foot=p.feet[i];
                    float clearance=foot.y-world.Height(foot.x,foot.z);
                    if(Mathf.Abs(clearance)<.001f) planted++;
                    Text(16,149+i*24,225,24,"Foot "+(i+1),14,Muted);
                    Text(16,149+i*24,225,24,clearance.ToString("F4")+" m",14,White,false,TextAnchor.MiddleRight);
                }
                Text(16,352,225,27,"Planted    "+planted+" / "+count,15,Mint,true);
            }
            else Text(16,119,225,24,"Preview paused",14,Muted);
            GUI.EndGroup();
        }

        void WorldMenu(float width,float height)
        {
            Box(0,0,width,height,Shade(0x011019,.76f),0);
            GUI.BeginGroup(new Rect((width-510)/2,(height-486)/2,510,486));
            Box(0,0,510,486,Panel,14);
            Text(24,20,340,40,"Manage worlds",23,White,true);
            if(Button(397,22,88,37,"Close")) ToggleMenu();
            for(int i=0;i<2;i++)
            {
                int y=86+i*78;
                var slot=slots[i];
                Text(25,y,310,23,i==0?"Manual":"Autosave",15,Mint,true);
                Text(25,y+26,310,24,slot==null?"No valid save":
                    slot.name+"    /    G"+slot.world.generation+"    /    "+slot.world.seed,15,White);
                if(Button(354,y+4,131,42,"Load",false,slot!=null)) Restore(slot);
            }
            Box(25,242,460,1,Tile,0);
            Text(25,256,440,30,"New world",18,White,true);
            Text(25,297,290,22,"Name",14,Muted);
            Text(325,297,153,22,"Seed",14,Muted);
            nameText=GUI.TextField(new Rect(25,324,284,37),nameText,24,field);
            seedText=GUI.TextField(new Rect(325,324,160,37),seedText,11,field);
            bool valid=int.TryParse(seedText,out int seed) && !string.IsNullOrWhiteSpace(nameText);
            Text(25,369,460,27,valid?"Save your current world first.":
                "Enter a name and an integer seed.",14,Muted);
            if(Button(25,417,460,45,"Create world",valid,valid))
                Restore(Snapshot.Capture(World.Create(seed),nameText.Trim()));
            GUI.EndGroup();
        }
    }
}
