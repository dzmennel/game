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
            Text(x,34,400,24,T("OERLEVEN","PRIMORDIAL LIFE")+"    /    01",14,Mint,true);
            Text(width-254,height-63,202,27,T("MICROKOSMOS","MICROCOSM")+"   1.2",13,Muted,true,TextAnchor.MiddleRight);
            Text(x-6,y,510,104,"GENESIS",96,White,true);
            Text(x,y+101,470,31,"E C H O E S    O F    L I F E",22,Mint,true);
            GUI.BeginGroup(new Rect(x,y+178,415,416));
            switch(stage)
            {
                case Stage.Title:
                    if(Button(0,0,366,60,T("Nieuw leven","New life"),true))
                        stage=Stage.Setup;
                    int next=74;
                    if(automatic!=null)
                    {
                        if(Button(0,next,366,52,T("Doorgaan","Continue")+"     /     "+automatic.biomass+" · 32"))
                            BeginOcean(automatic);
                        next+=64;
                    }
                    if(manual!=null)
                    {
                        if(Button(0,next,366,52,T("Handmatig laden","Load manual save")+"     /     "+manual.biomass+" · 32"))
                            BeginOcean(manual);
                        next+=64;
                    }
                    if(Button(0,next,366,52,T("Wezenlab","Creature lab"))) ShowLab(false);
                    if(Button(0,next+64,366,52,T("Instellingen","Settings"))) stage=Stage.Settings;
                    break;
                case Stage.Settings:
                    Text(0,0,300,30,T("TAAL","LANGUAGE"),14,Muted,true);
                    if(Button(0,42,174,48,"Nederlands",!english)) SetLanguage(false);
                    if(Button(188,42,178,48,"English",english)) SetLanguage(true);
                    Text(0,119,395,32,T("WASD of pijltjestoetsen om te zwemmen","WASD or arrow keys to swim"),16,White);
                    Text(0,153,395,32,T("Shift om te versnellen","Shift to sprint"),16,White);
                    Text(0,187,395,32,T("Esc om te pauzeren of op te slaan","Esc to pause or save"),16,White);
                    if(Button(0,247,366,48,T("Terug","Back"))) stage=Stage.Title;
                    break;
                case Stage.Setup:
                    Text(0,0,300,30,T("WERELDSEED","WORLD SEED"),14,Muted,true);
                    oceanSeed=GUI.TextField(new Rect(0,37,220,46),oceanSeed,11,field);
                    if(Button(232,37,134,46,T("Willekeurig","Random")))
                        oceanSeed=UnityEngine.Random.Range(1,99999999).ToString();
                    Text(0,105,350,30,T("MOEILIJKHEID","DIFFICULTY"),14,Muted,true);
                    if(Button(0,140,114,46,T("Rustig","Easy"),mode==0)) mode=0;
                    if(Button(126,140,114,46,T("Normaal","Normal"),mode==1)) mode=1;
                    if(Button(252,140,114,46,T("Zwaar","Hard"),mode==2)) mode=2;
                    bool ok=int.TryParse(oceanSeed,out int seed);
                    if(!ok) Text(0,200,390,28,T("Voer een geheel getal in.","Enter an integer."),15,Rose);
                    else if(automatic!=null)
                        Text(0,200,390,28,T("Vervangt je automatische opslag.","Replaces your autosave."),15,Gold);
                    if(Button(0,245,366,55,T("Begin evolutie","Begin evolution"),ok,ok))
                    {
                        GUI.FocusControl(null);
                        BeginOcean(Ocean.Create(seed,mode));
                    }
                    if(Button(0,312,366,45,T("Terug","Back"))) stage=Stage.Title;
                    break;
            }
            GUI.EndGroup();
        }

        void SetLanguage(bool value)
        {
            english=value;
            PlayerPrefs.SetInt("Genesis.en",english?1:0);
            PlayerPrefs.Save();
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
            Gauge(40,36,ocean.health/100,Rose,T("Gezondheid   ","Health   ")+Mathf.CeilToInt(ocean.health));
            Gauge(288,36,ocean.energy/100,Blue,T("Energie   ","Energy   ")+Mathf.CeilToInt(ocean.energy));
            Box(552,20,275,72,Panel,14);
            Gauge(574,36,(float)ocean.biomass/ocean.Target(),Gold,
                T("Biomassa    ","Biomass    ")+ocean.biomass+" / "+ocean.Target());
            if(Playing)
            {
                if(Button(width-187,30,165,52,T("Pauze  /  Esc","Pause  /  Esc"))) oceanPaused=true;
                Box(20,height-88,width-40,66,Panel,14);
                Text(40,height-79,245,23,T("MUTATIES     ","MUTATIONS     ")+ocean.level+" / 4",14,Mint,true);
                Text(40,height-56,245,23,T("Nakomelingen    ","Offspring    ")+ocean.offspring,14,Muted);
                Text(266,height-80,width-626,50,ocean.biomass<5?
                    T("Volg de gouden sporen naar rechts.","Follow the golden spores to the right."):
                    T("Eet kleine grazers en ontwijk de jagers.","Eat small grazers and evade hunters."),
                    17,Gold,true,TextAnchor.MiddleCenter);
                Text(width-365,height-80,321,50,T("WASD   Zwemmen      Shift   Sprint","WASD   Swim      Shift   Sprint"),15,White,true,TextAnchor.MiddleRight);
                return;
            }

            Box(0,0,width,height,Shade(0x020d1b,.61f),0);
            GUI.BeginGroup(new Rect(width*.5f-276,height*.5f-267,552,534));
            Box(0,0,552,534,Panel,21);
            Text(36,23,485,25,T("OERLEVEN     /     ","FIRST LIFE     /     ")+ocean.seed,14,Mint,true);
            string headline=ocean.dead?T("Je cel is gestorven","Your cell died"):
                ocean.complete?T("Een nieuwe soort","A new species"):
                ocean.choice?T("Kies een mutatie","Choose a mutation"):T("Gepauzeerd","Paused");
            Text(36,55,486,50,headline,32,White,true);
            if(ocean.choice)
            {
                Text(36,112,486,28,T("Elke mutatie levert ook een nakomeling op.","Each mutation also creates an offspring."),16,Muted);
                Mutation(0,T("Zweepstaart","Flagellum"),T("+18% snelheid","+18% speed"));
                Mutation(1,T("Pantser","Armor"),T("+35% weerstand","+35% resistance"));
                Mutation(2,T("Filter","Filter"),T("+0,55 bereik","+0.55 pickup range"));
                Mutation(3,T("Fotosynthese","Photosynthesis"),T("+1,5 leven en +5 energie/s","+1.5 health and +5 energy/s"));
            }
            else
            {
                Text(36,115,470,34,T("Biomassa   ","Biomass   ")+ocean.biomass+"      /      "+
                    T("Mutaties   ","Mutations   ")+ocean.level,16,Gold,true);
                if(ocean.complete)
                {
                    Text(36,164,490,32,T("Je keuzes bepalen de bouw van je nakomeling.","Your choices shape your descendant."),16,White);
                    Text(36,201,490,34,T("Het lab krijgt een nieuwe automatische opslag.","The lab gets a new autosave."),15,Muted);
                    if(Button(36,259,480,56,T("Bekijk je nakomeling in het lab","Open descendant in the lab"),true))
                        ShowLab(true);
                }
                else if(oceanPaused)
                {
                    if(Button(36,171,480,52,T("Hervat","Resume"),true)) oceanPaused=false;
                    if(Button(36,235,480,52,T("Handmatig opslaan","Save manually"))) SaveOcean(true);
                }
                else if(automatic!=null && Button(36,215,480,52,T("Laatste controlepunt","Last checkpoint"),true))
                    BeginOcean(automatic);
                if(manual!=null && Button(36,325,480,48,T("Handmatig laden","Load manual save"))) BeginOcean(manual);
                if(Button(36,383,480,48,T("Herstart met dezelfde seed","Restart with same seed")))
                    BeginOcean(Ocean.Create(ocean.seed,ocean.difficulty));
            }
            if(Button(36,458,480,46,T("Hoofdmenu","Main menu")))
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
