using System;
using System.IO;
using UnityEngine;

namespace Genesis
{
    public partial class Lab
    {
        enum View { Editor, World, Lineage, Lab }
        View view;
        bool english, menu, manualPause;
        int partner=1, variant, history=-1, hidden, gait;
        Gene previewGene;
        string title="Lumira", seedText="", nameText="", notice="";
        float nextSave, noticeUntil;
        GUIStyle label, field;
        readonly Snapshot[] slots=new Snapshot[2];

        static Color Shade(int rgb,float a=1) => new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);
        static readonly Color Panel=Shade(0x0a1d26,.965f), Tile=Shade(0x1c3540), Hover=Shade(0x315260),
            White=Shade(0xf4f8fa), Muted=Shade(0xa5c3ca), Mint=Shade(0x79e5bd), Dark=Shade(0x082c28);

        string T(string nl,string en) => english?en:nl;
        float Scale => Mathf.Min(Screen.width/1216f,Screen.height/764f);
        static string PathFor(int i) => Path.Combine(Application.persistentDataPath,i==0?"Genesis-manual.json":"Genesis-auto.json");
        static Snapshot Parse(string json) => JsonUtility.FromJson<Snapshot>(json);

        partial void InitUI()
        {
            english=PlayerPrefs.GetInt("Genesis.en",0)==1;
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
                Notify(index==0?T("Wereld opgeslagen","World saved"):T("Automatisch opgeslagen","Autosaved"));
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                Notify(T("Opslaan mislukt","Save failed"));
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
                    Notify(T("Opslag niet toegankelijk","Save unavailable"));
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
            if(e.keyCode==KeyCode.Escape) ToggleMenu();
            else if(menu) return;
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

            GUI.enabled=!menu;
            Box(16,16,width-32,66,Panel,14);
            if(Button(30,29,169,40,T("<  Hoofdmenu","<  Main menu")))
            {
                Save(1);
                ShowTitle();
                GUI.matrix=old;
                return;
            }
            if(Button(217,29,150,40,T("Wezeneditor","Creature editor"),view==View.Editor)) SwitchTo(View.Editor);
            if(Button(377,29,115,40,T("Wereld","World"),view==View.World)) SwitchTo(View.World);
            if(Button(502,29,140,40,T("Afstamming","Lineage"),view==View.Lineage)) SwitchTo(View.Lineage);
            if(Button(652,29,86,40,"Lab",view==View.Lab)) SwitchTo(View.Lab);
            if(Button(width-423,29,58,40,T("NL","EN"))) SetLanguage(!english);
            if(Button(width-355,29,137,40,T("Opslaan","Save"))) Save(0);
            if(Button(width-208,29,175,40,T("Wereldbeheer","Manage worlds"))) ToggleMenu();

            GUI.BeginGroup(new Rect(16,98,334,626));
            Box(0,0,334,626,Panel,14);
            Text(20,16,294,22,T("GENERATIE  ","GENERATION  ")+world.generation.ToString("D2"),13,Mint,true);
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
            if(view!=View.Lineage)
            {
                GUI.BeginGroup(new Rect(middle-265,height-86,530,66));
                Box(0,0,530,66,Panel,14);
                if(Button(12,13,119,40,T("Vrij","Free"),gait==0)) gait=0;
                if(Button(139,13,119,40,T("Lopen","Walk"),gait==1)) gait=1;
                if(Button(266,13,119,40,T("Rennen","Run"),gait==2)) gait=2;
                if(Button(393,13,125,40,manualPause?T("Hervat","Resume"):T("Pauze","Pause"),manualPause)) manualPause=!manualPause;
                GUI.EndGroup();
            }
            else
            {
                Box(middle-249,height-99,498,80,Panel);
                Text(middle-249,height-90,498,29,history<0?T("Voorbeeld van nakomeling","Offspring preview"):
                    T("Historisch voorbeeld","Historical preview"),16,Mint,true,TextAnchor.MiddleCenter);
                Text(middle-249,height-58,498,26,
                    T("Lichaam  ","Body  ")+previewGene.length.ToString("P0")+
                    T("      Pootlengte  ","      Leg length  ")+previewGene.height.ToString("P0")+
                    T("      Staart  ","      Tail  ")+previewGene.tail.ToString("P0"),15,White,false,TextAnchor.MiddleCenter);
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

        void EditorPanel()
        {
            var g=world.animals[0].gene;
            Section(99,T("HUIDKLEUR","SKIN COLOR"));
            for(int i=0;i<Palette.Colors.Length;i++)
            {
                float x=20+i*50;
                Rect r=new Rect(x,129,42,40);
                if(i==g.color || r.Contains(Event.current.mousePosition))
                    Box(x,129,42,40,i==g.color?White:Muted,20);
                Box(x+4,133,34,32,Shade(Palette.Colors[i]),16);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) g.color=i;
            }
            Section(184,T("AANTAL POTEN","LEG COUNT"));
            for(int i=0;i<4;i++)
            {
                int count=2+2*i;
                if(Button(20+75*i,214,69,38,count.ToString(),g.legs==count)) g.legs=count;
            }
            g.size=Slider(275,T("Grootte","Size"),g.size);
            g.length=Slider(333,T("Lichaamslengte","Body length"),g.length);
            g.height=Slider(391,T("Pootlengte","Leg length"),g.height);
            g.tail=Slider(449,T("Staartlengte","Tail length"),g.tail);
            if(Button(20,518,294,44,T("Willekeurige mutatie","Random mutation"),true)) world.Mutate();
            if(Button(20,572,294,36,T("Herstel basisvorm","Reset form"))) world.animals[0].gene=new Gene();
        }

        void WorldPanel()
        {
            Animal a=world.animals[0];
            int minutes=(int)(world.day*1440);
            string time=(minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
            world.day=Slider(99,T("Tijdstip","Time of day"),world.day,0,.999999f,time);
            Section(160,T("LEEFGEBIED","HABITAT"));
            int food=0;
            foreach(var p in world.food) if(p.cooldown<=0) food++;
            Pair(189,"Seed",world.seed.ToString());
            Pair(219,T("Dieren","Animals"),world.animals.Length.ToString());
            Pair(249,T("Voedselbronnen","Food patches"),food+" / "+world.food.Length);
            Pair(279,T("Energie","Energy"),a.energy.ToString("F0")+"%");
            Box(20,311,294,6,Tile);
            if(a.energy>0) Box(20,311,294*a.energy/100,6,Mint);
            Pair(327,T("Groei","Growth"),a.growth.ToString("P0"));
            Pair(357,T("Gegeten","Eaten"),a.eaten.ToString());
            Section(402,T("BESTURING","CONTROLS"));
            Pair(432,T("Bewegen","Move"),"WASD");
            Pair(462,T("Sprinten","Sprint"),"Shift");
            Pair(492,T("Camera draaien","Orbit camera"),T("Rechts slepen","Right drag"));
            Pair(522,T("Zoomen","Zoom"),T("Muiswiel","Wheel"));
            Pair(552,T("Pauzeren","Pause"),"P");
            Pair(582,T("Wereldbeheer","Manage worlds"),"Esc");
        }

        void GeneStrip(int y,string titleText,Gene g)
        {
            Box(20,y,294,36,Tile);
            Box(32,y+10,16,16,Shade(Palette.Colors[g.color]),8);
            Text(58,y,100,36,titleText,14,White,true);
            Text(149,y,154,36,g.legs+T(" poten"," legs")+"    "+g.size.ToString("P0"),14,Muted,false,TextAnchor.MiddleRight);
        }

        void LineagePanel()
        {
            Section(96,T("KIES EEN PARTNER","CHOOSE A MATE"));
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
            Section(182,T("NAKOMELINGEN","OFFSPRING"));
            for(int i=0;i<3;i++)
                if(Button(20+i*100,210,94,36,((char)('A'+i)).ToString(),history<0 && variant==i))
                {
                    variant=i;
                    history=-1;
                    RefreshPreview();
                }
            LineageEntry entry=history<0?null:world.lineage[history];
            GeneStrip(261,T("Ouder","Parent"),entry?.parent??world.animals[0].gene);
            GeneStrip(302,"Partner "+(entry?.partner??partner),entry?.mate??world.animals[partner].gene);
            GeneStrip(343,T("Kind ","Child ")+(char)('A'+(entry?.variant??variant)),previewGene);
            Text(20,386,246,28,T("Verborgen kleur","Hidden color"),15,Muted);
            Box(292,390,20,20,Shade(Palette.Colors[hidden]),10);
            if(history>=0)
            {
                if(Button(20,428,294,43,T("Terug naar kruisen","Back to breeding"),true))
                {
                    history=-1;
                    RefreshPreview();
                }
            }
            else if(Button(20,428,294,43,T("Speel als dit kind","Play as this child"),true))
            {
                world.Succeed(partner,variant);
                rigs[0]=new Rig();
                rigs[0].Step(world.animals[0],world,0);
                gait=0;
                manualPause=false;
                SwitchTo(View.World);
                Notify(T("Nieuwe generatie ","New generation ")+world.generation);
            }
            Section(484,T("GESCHIEDENIS","HISTORY"));
            if(world.lineage.Length==0)
                Text(20,518,294,48,T("Nog geen nakomelingen","No offspring yet"),15,Muted);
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
            if(Button(20,132,294,42,T("Skelet tonen","Show skeleton"),showRig)) showRig=!showRig;
            if(Button(20,184,294,42,T("Diagnostiek   F3","Diagnostics   F3"),showDebug)) showDebug=!showDebug;
            Section(254,T("BEWEGINGSTEST","GAIT TEST"));
            var a=world.animals[0];
            Pair(286,T("Snelheid","Speed"),a.speed.ToString("F2")+" m/s");
            Pair(316,T("Richting","Heading"),(a.yaw*Mathf.Rad2Deg).ToString("F0")+"°");
            Pair(346,T("Poten","Legs"),a.gene.legs.ToString());
            Pair(376,T("Ademhaling","Breathing"),rigs[0].pose.breath.ToString("F2"));
            Pair(406,T("Knipperen","Blink"),rigs[0].pose.blink.ToString("P0"));
            Pair(436,T("Paslengte","Stride"),Rig.Stride(a.gene).ToString("F2")+" m");
            Section(467,"CAMERA");
            if(Button(20,499,294,40,T("Herstel camera","Reset camera")))
            {
                yaw=1.04f;
                pitch=.14f;
                zoom=1;
            }
            Text(20,552,294,26,T("Test elke bouw met de knoppen","Use the buttons below to test"),15,Muted);
            Text(20,577,294,26,T("onderaan het scherm.","each body shape in motion."),15,Muted);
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
            Text(16,86,225,22,models[0].geo.count+T(" hoekpunten"," vertices"),14,Muted);
            if(previewGene==null)
            {
                Text(16,119,225,24,T("Hoogte boven de grond","Foot clearance"),14,Mint,true);
                for(int i=0;i<count;i++)
                {
                    var foot=p.feet[i];
                    float clearance=foot.y-world.Height(foot.x,foot.z);
                    if(Mathf.Abs(clearance)<.001f) planted++;
                    Text(16,149+i*24,225,24,T("Voet ","Foot ")+(i+1),14,Muted);
                    Text(16,149+i*24,225,24,clearance.ToString("F4")+" m",14,White,false,TextAnchor.MiddleRight);
                }
                Text(16,352,225,27,T("Grondcontact    ","Planted    ")+planted+" / "+count,15,Mint,true);
            }
            else Text(16,119,225,24,T("Voorbeeld gepauzeerd","Preview paused"),14,Muted);
            GUI.EndGroup();
        }

        void WorldMenu(float width,float height)
        {
            Box(0,0,width,height,Shade(0x011019,.76f),0);
            GUI.BeginGroup(new Rect((width-510)/2,(height-486)/2,510,486));
            Box(0,0,510,486,Panel,14);
            Text(24,20,340,40,T("Wereldbeheer","Manage worlds"),23,White,true);
            if(Button(397,22,88,37,T("Sluiten","Close"))) ToggleMenu();
            for(int i=0;i<2;i++)
            {
                int y=86+i*78;
                var slot=slots[i];
                Text(25,y,310,23,i==0?T("Handmatig","Manual"):T("Automatisch","Autosave"),15,Mint,true);
                Text(25,y+26,310,24,slot==null?T("Geen geldige opslag","No valid save"):
                    slot.name+"    /    G"+slot.world.generation+"    /    "+slot.world.seed,15,White);
                if(Button(354,y+4,131,42,T("Laden","Load"),false,slot!=null)) Restore(slot);
            }
            Box(25,242,460,1,Tile,0);
            Text(25,256,440,30,T("Nieuwe wereld","New world"),18,White,true);
            Text(25,297,290,22,T("Naam","Name"),14,Muted);
            Text(325,297,153,22,"Seed",14,Muted);
            nameText=GUI.TextField(new Rect(25,324,284,37),nameText,24,field);
            seedText=GUI.TextField(new Rect(325,324,160,37),seedText,11,field);
            bool valid=int.TryParse(seedText,out int seed) && !string.IsNullOrWhiteSpace(nameText);
            Text(25,369,460,27,valid?T("Sla je huidige wereld eerst op.","Save your current world first."):
                T("Vul een naam en een gehele seed in.","Enter a name and an integer seed."),14,Muted);
            if(Button(25,417,460,45,T("Wereld aanmaken","Create world"),valid,valid))
                Restore(Snapshot.Capture(World.Create(seed),nameText.Trim()));
            GUI.EndGroup();
        }
    }
}
