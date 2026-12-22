using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Genesis
{
    public partial class Lab
    {
        enum Stage { Title, Setup, Settings, Ocean, Lab }
        Stage stage;
        GameObject labRoot, oceanRoot;
        Ocean ocean, automatic, manual;
        float oceanZoom=1;
        string oceanSeed="7319";
        int mode=1;
        float waveTime, oceanAccumulator, oceanSaveAt;
        bool oceanPaused;
        Material abyss, cellSkin, pollen;
        Surface specks;
        readonly float[] plumes=new float[Ocean.BurstCapacity*3];
        readonly Geometry spores=new Geometry();
        readonly Cell hero=new Cell { radius=1.18f,angle=2.8f };
        readonly int[] natural=new int[4];
        readonly CellMesh cellBuilder=new CellMesh();
        readonly Surface[] bacteria=new Surface[25];

        void InitOcean()
        {
            oceanRoot=new GameObject("Primordial");
            oceanRoot.transform.SetParent(transform,false);
            abyss=CreateMaterial("GenesisAbyss");
            cellSkin=CreateMaterial("GenesisCell");
            pollen=CreateMaterial("GenesisSpores");
            var plane=new Geometry();
            plane.Add(new V(-240,-240,-5),0);
            plane.Add(new V(240,-240,-5),0);
            plane.Add(new V(240,240,-5),0);
            plane.Add(new V(-240,240,-5),0);
            plane.Quad(0,1,2,3);
            var sea=new Surface(oceanRoot.transform,"Ocean floor",abyss,false);
            sea.Upload(plane);
            specks=new Surface(oceanRoot.transform,"Spores",pollen,true);
            for(int i=0;i<bacteria.Length;i++)
            {
                bacteria[i]=new Surface(oceanRoot.transform,"Cell "+i,cellSkin,true);
                bacteria[i].renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            ShowTitle();
        }

        void ShowTitle()
        {
            if(labRoot) labRoot.SetActive(false);
            oceanRoot.SetActive(true);
            stage=Stage.Title;
            sunlight.enabled=false;
            lens.orthographic=true;
            lens.ResetProjectionMatrix();
            automatic=ReadOcean(false);
            manual=ReadOcean(true);
        }

        void ShowLab(bool inherit)
        {
            stage=Stage.Lab;
            oceanRoot.SetActive(false);
            sunlight.enabled=true;
            lens.orthographic=false;
            lens.ResetProjectionMatrix();
            if(!labRoot) StartWorld();
            labRoot.SetActive(true);
            if(inherit)
            {
                World child=World.Create(ocean.seed);
                child.animals[0].gene=ocean.Descendant();
                Restore(Snapshot.Capture(child,"First life"));
            }
            nextSave=Time.unscaledTime+45;
        }

        static string OceanPath(bool hand) => Path.Combine(Application.persistentDataPath,
            hand?"Genesis-ocean-manual.json":"Genesis-ocean-auto.json");

        static Ocean ReadCellFile(string path)
        {
            if(!File.Exists(path)) return null;
            try
            {
                Ocean state=JsonUtility.FromJson<Ocean>(File.ReadAllText(path));
                return state!=null && state.Valid() && !state.dead?state:null;
            }
            catch(ArgumentException) { return null; }
        }

        Ocean ReadOcean(bool hand)
        {
            try
            {
                string path=OceanPath(hand);
                return ReadCellFile(path) ?? ReadCellFile(path+".bak");
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                Notify("Save unavailable");
                return null;
            }
        }

        void SaveOcean(bool hand)
        {
            oceanSaveAt=Time.unscaledTime+20;
            try
            {
                if(ocean.dead || !ocean.Valid()) throw new InvalidDataException();
                string path=OceanPath(hand), tmp=path+".tmp";
                File.WriteAllText(tmp,JsonUtility.ToJson(ocean));
                Ocean copy=ReadCellFile(tmp);
                if(copy==null) throw new InvalidDataException();
                if(File.Exists(path)) File.Replace(tmp,path,ReadCellFile(path)!=null?path+".bak":null);
                else File.Move(tmp,path);
                if(hand)
                {
                    manual=copy;
                    Notify("Life saved");
                }
                else automatic=copy;
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                Notify("Save failed");
            }
        }

        void BeginOcean(Ocean data)
        {
            stage=Stage.Ocean;
            // Keep the cached manual checkpoint immutable during a resumed run.
            ocean=JsonUtility.FromJson<Ocean>(JsonUtility.ToJson(data));
            mode=data.difficulty;
            oceanSeed=data.seed.ToString();
            oceanPaused=false;
            oceanAccumulator=0;
            SaveOcean(false);
        }

        bool Playing => !ocean.dead && !ocean.choice && !ocean.complete && !oceanPaused;
        void TickOcean()
        {
            bool titleScreen=stage!=Stage.Ocean;
            float dt=Mathf.Min(.2f,Time.deltaTime);
            if(titleScreen || Playing) waveTime+=dt;
            if(!titleScreen && Playing)
            {
                ReadControls(out float x,out float y,out bool sprint);
                float d=Mathf.Max(1,Mathf.Sqrt(x*x+y*y));
                oceanAccumulator+=dt;
                const float step=1f/60;
                while(oceanAccumulator>=step && Playing)
                {
                    ocean.Step(step,x/d,y/d,sprint);
                    oceanAccumulator-=step;
                }
                if(!ocean.dead && (ocean.choice || Time.unscaledTime>=oceanSaveAt)) SaveOcean(false);
            }
            lens.orthographicSize=titleScreen?3:Mathf.Max(7.25f,6/lens.aspect)*oceanZoom;
            hero.DisplayPose(waveTime);
            hero.x=.82f*lens.aspect;
            hero.radius=Mathf.Min(1.09f,.56f*lens.aspect);
            Cell owner=titleScreen?hero:ocean.cells[0];
            lens.transform.SetPositionAndRotation(titleScreen?new Vector3(0,0,18):new Vector3(-owner.x,owner.y,18),
                Quaternion.Euler(0,180,0));
            Shader.SetGlobalFloat("_GenesisClock",waveTime);
            Shader.SetGlobalFloat("_GenesisTitle",titleScreen?1:0);
            Shader.SetGlobalFloat("_GenesisHurt",titleScreen?0:ocean.hurt);
            int count=titleScreen?1:ocean.cells.Length;
            float range=lens.aspect*lens.orthographicSize+5;
            for(int i=0;i<bacteria.Length;i++)
            {
                Cell a=i==0?owner:i<count?ocean.cells[i]:null;
                bool visible=a!=null && a.cooldown<=0 && Mathf.Abs(a.x-owner.x)<range && Mathf.Abs(a.y-owner.y)<lens.orthographicSize+5;
                bacteria[i].renderer.enabled=visible;
                if(!visible) continue;
                cellBuilder.Build(a,titleScreen?natural:ocean.traits,i==0);
                bacteria[i].Upload(cellBuilder.geo);
            }
            specks.renderer.enabled=!titleScreen;
            if(titleScreen) return;
            spores.Clear();
            foreach(SporeFood f in ocean.food)
            {
                if(f.cooldown>0 || Mathf.Abs(f.x-owner.x)>range || Mathf.Abs(f.y-owner.y)>10) continue;
                // Vertex colors encode UV corners, so no texture asset is required.
                int k=spores.Add(new V(f.x-.63f,f.y-.63f,-.4f),0);
                spores.Add(new V(f.x+.63f,f.y-.63f,-.4f),0xff0000);
                spores.Add(new V(f.x+.63f,f.y+.63f,-.4f),0xffff00);
                spores.Add(new V(f.x-.63f,f.y+.63f,-.4f),0x00ff00);
                spores.Quad(k,k+1,k+2,k+3);
            }
            int clouds=ocean.Bursts(plumes,0);
            for(int i=0;i<clouds;i++)
            {
                float age=plumes[i*3+2],x=plumes[i*3],y=plumes[i*3+1];
                for(int j=0;j<28;j++)
                {
                    float a=2.4f*j+age, d=(.3f+j*.106f)*(1-Mathf.Exp(-age*5));
                    float r=(j<8?.5f+age:.09f)*(1-age);
                    float px=x+d*Mathf.Cos(a), py=y+d*Mathf.Sin(a)+age*.38f;
                    int k=spores.Add(new V(px-r,py-r,1.58f),0x0000ff);
                    spores.Add(new V(px+r,py-r,1.58f),0xff00ff);
                    spores.Add(new V(px+r,py+r,1.58f),0xffffff);
                    spores.Add(new V(px-r,py+r,1.58f),0x00ffff);
                    spores.Quad(k,k+1,k+2,k+3);
                }
            }
            specks.Upload(spores);
        }
    }
}
