using UnityEngine;

namespace Genesis
{
    public partial class Lab
    {
        static readonly Color Gold=Shade(0xffd87b), Rose=Shade(0xff7283), Blue=Shade(0x7adcff);

        void OceanGUI(float width,float height)
        {
            var e=Event.current;
            if(e.type==EventType.KeyDown)
            {
                bool back=e.keyCode==KeyCode.Escape;
                if(stage==Stage.Ocean && (back || e.keyCode==KeyCode.P) && (Playing || oceanPaused))
                {
                    oceanPaused=!oceanPaused;
                    e.Use();
                }
                else if(back && (stage==Stage.Settings || stage==Stage.Setup))
                {
                    stage=Stage.Title;
                    GUI.FocusControl(null);
                    e.Use();
                }
                else if(stage==Stage.Ocean && e.keyCode==KeyCode.S && (e.control||e.command) && !ocean.dead)
                {
                    SaveOcean(true);
                    e.Use();
                }
            }
            if(stage==Stage.Ocean) OceanHUD(width,height);
            else TitleGUI(width,height);
            if(Time.unscaledTime<noticeUntil)
            {
                Box(width*.5f-206,105,412,40,Dark);
                Text(width*.5f-206,105,412,40,notice,15,Mint,true,TextAnchor.MiddleCenter);
            }
        }

        void TitleGUI(float width,float height)
        {
            float x=width*.085f, y=height*.5f-260;
            Text(x,34,400,24,"PRIMORDIAL LIFE    /    01",14,Mint,true);
            Text(width-254,height-63,202,27,"HOMESTEAD   /   1.7",13,Muted,true,TextAnchor.MiddleRight);
            Text(x-6,y,510,104,"GENESIS",96,White,true);
            Text(x,y+101,470,31,"E C H O E S    O F    L I F E",22,Mint,true);
            GUI.BeginGroup(new Rect(x,y+178,415,416));
            switch(stage)
            {
                case Stage.Title:
                    if(Button(0,0,366,60,"New life",true))
                        stage=Stage.Setup;
                    int next=74;
                    if(automatic!=null)
                    {
                        if(Button(0,next,366,52,"Continue     /     "+automatic.biomass+" · 32"))
                            BeginOcean(automatic);
                        next+=64;
                    }
                    if(manual!=null)
                    {
                        if(Button(0,next,366,52,"Load manual save     /     "+manual.biomass+" · 32"))
                            BeginOcean(manual);
                        next+=64;
                    }
                    if(Button(0,next,366,52,"Survival")) { ShowLab(false); SwitchTo(View.World); }
                    next+=64;
                    if(Button(0,next,366,52,"Creature lab")) { ShowLab(false); SwitchTo(View.Editor); }
                    if(Button(0,next+64,366,52,"Controls")) stage=Stage.Settings;
                    break;
                case Stage.Settings:
                    Text(0,0,395,30,"CONTROLS",14,Mint,true);
                    Text(0,42,395,32,"WASD or arrow keys to swim",16,White);
                    Text(0,78,395,32,"Shift to sprint",16,White);
                    Text(0,114,395,32,"Esc to pause or save",16,White);
                    if(Button(0,180,366,48,"Back")) stage=Stage.Title;
                    break;
                case Stage.Setup:
                    Text(0,0,300,30,"WORLD SEED",14,Muted,true);
                    oceanSeed=GUI.TextField(new Rect(0,37,220,46),oceanSeed,11,field);
                    if(Button(232,37,134,46,"Random"))
                        oceanSeed=UnityEngine.Random.Range(1,99999999).ToString();
                    Text(0,105,350,30,"DIFFICULTY",14,Muted,true);
                    if(Button(0,140,114,46,"Easy",mode==0)) mode=0;
                    if(Button(126,140,114,46,"Normal",mode==1)) mode=1;
                    if(Button(252,140,114,46,"Hard",mode==2)) mode=2;
                    bool ok=int.TryParse(oceanSeed,out int seed);
                    if(!ok) Text(0,200,390,28,"Enter an integer.",15,Rose);
                    else if(automatic!=null)
                        Text(0,200,390,28,"Replaces your autosave.",15,Gold);
                    if(Button(0,245,366,55,"Begin evolution",ok,ok))
                    {
                        GUI.FocusControl(null);
                        BeginOcean(Ocean.Create(seed,mode));
                    }
                    if(Button(0,312,366,45,"Back")) stage=Stage.Title;
                    break;
            }
            GUI.EndGroup();
        }

        void Gauge(float x,float y,float amount,Color tint,string caption)
        {
            Text(x,y,228,23,caption,14,White,true);
            Box(x,y+30,228,7,Tile,3);
            float fill=228*Mathf.Clamp01(amount);
            if(fill>.5f) Box(x,y+30,fill,7,tint,3);
        }

        void OceanHUD(float width,float height)
        {
            Box(20,20,518,72,Panel,14);
            Gauge(40,36,ocean.health/100,Rose,"Health   "+Mathf.CeilToInt(ocean.health));
            Gauge(288,36,ocean.energy/100,Blue,"Energy   "+Mathf.CeilToInt(ocean.energy));
            Box(552,20,275,72,Panel,14);
            Gauge(574,36,(float)ocean.biomass/ocean.Target(),Gold,
                "Biomass    "+ocean.biomass+" / "+ocean.Target());
            if(Playing)
            {
                if(Button(width-187,30,165,52,"Pause  /  Esc")) oceanPaused=true;
                Box(20,height-88,width-40,66,Panel,14);
                Text(40,height-79,245,23,"MUTATIONS     "+ocean.level+" / 4",14,Mint,true);
                Text(40,height-56,245,23,"Offspring    "+ocean.offspring,14,Muted);
                Text(266,height-80,width-626,50,ocean.biomass<5?
                    "Follow the golden spores to the right.":
                    "Eat small grazers and evade hunters.",
                    17,Gold,true,TextAnchor.MiddleCenter);
                Text(width-365,height-80,321,50,"WASD   Swim      Shift   Sprint",15,White,true,TextAnchor.MiddleRight);
                return;
            }

            Box(0,0,width,height,Shade(0x020d1b,.61f),0);
            GUI.BeginGroup(new Rect(width*.5f-276,height*.5f-267,552,534));
            Box(0,0,552,534,Panel,21);
            Text(36,23,485,25,"FIRST LIFE     /     "+ocean.seed,14,Mint,true);
            string headline=ocean.dead?"Your cell died":
                ocean.complete?"A new species":
                ocean.choice?"Choose a mutation":"Paused";
            Text(36,55,486,50,headline,32,White,true);
            if(ocean.choice)
            {
                Text(36,112,486,28,"Each mutation gives you a hatchling.",16,Muted);
                Mutation(0,"Flagellum","+18% speed");
                Mutation(1,"Armor","+35% resistance");
                Mutation(2,"Filter","+0.55 pickup range");
                Mutation(3,"Photosynthesis","+1.5 health and +5 energy/s");
            }
            else
            {
                Text(36,115,470,34,"Biomass   "+ocean.biomass+"      /      "+
                    "Mutations   "+ocean.level,16,Gold,true);
                if(ocean.complete)
                {
                    Text(36,164,490,32,"Your choices shape your descendant.",16,White);
                    Text(36,201,490,34,"The lab gets a new autosave.",15,Muted);
                    if(Button(36,259,480,56,"Open in creature lab",true))
                        ShowLab(true);
                }
                else if(oceanPaused)
                {
                    if(Button(36,171,480,52,"Resume",true)) oceanPaused=false;
                    if(Button(36,235,480,52,"Save manually")) SaveOcean(true);
                }
                else if(automatic!=null && Button(36,215,480,52,"Last checkpoint",true))
                    BeginOcean(automatic);
                if(manual!=null && Button(36,325,480,48,"Load manual save")) BeginOcean(manual);
                if(Button(36,383,480,48,"Restart with same seed"))
                    BeginOcean(Ocean.Create(ocean.seed,ocean.difficulty));
            }
            if(Button(36,458,480,46,"Main menu"))
            {
                if(!ocean.dead) SaveOcean(false);
                ShowTitle();
            }
            GUI.EndGroup();
        }

        void Mutation(int trait,string name,string effect)
        {
            int y=155+72*trait;
            Rect r=new Rect(36,y,480,61);
            Box(36,y,480,61,r.Contains(Event.current.mousePosition)?Hover:Tile,11);
            Text(56,y,178,61,name+"   "+ocean.traits[trait],16,White,true);
            Text(231,y,264,61,effect,15,Mint,true,TextAnchor.MiddleRight);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none) && ocean.Evolve(trait))
                SaveOcean(false);
        }
    }
}
