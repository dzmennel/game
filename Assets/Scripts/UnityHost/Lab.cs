using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Genesis
{
    public partial class Lab : MonoBehaviour
    {
        partial void InitUI();
        partial void TickUI();
        World world;
        Rig[] rigs;
        BioMesh[] models;
        bool paused, showRig, showDebug;
        float yaw=1.04f, pitch=.14f, zoom=1, fps=60;
        int panelWidth;
        Camera lens;
        Light sunlight;
        Material surface, river, bones, scenery;
        readonly RigOverlay skeleton=new RigOverlay();
        readonly Rig previewRig=new Rig();
        readonly Animal preview=new Animal();
        readonly Geometry berries=new Geometry();
        Surface land, foliage, grass, water, foodMesh, joints;
        Surface[] population;
        Habitat habitat;
        readonly CampMesh campMesh=new CampMesh();
        Surface resources,buildings,workEffects,blueprint,predator;
        readonly BioMesh beastMesh=new BioMesh();
        Rig beastRig;
        int lastEvent;
        int campRevision;
        Vector3 lastPointer;
        bool rotating;

        // Runs from the generated launch scene and from the editor's empty scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartLab() => new GameObject("Genesis").AddComponent<Lab>();

        static Material CreateMaterial(string asset)
        {
            Shader shader=Resources.Load<Shader>(asset);
            if (!shader) throw new System.InvalidOperationException("Missing Genesis shader " + asset);
            return new Material(shader);
        }

        void Start()
        {
            Application.targetFrameRate=60;
            lens=Camera.main;
            if(!lens) lens=new GameObject("Camera").AddComponent<Camera>();
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.fieldOfView=33;
            lens.nearClipPlane=.05f;
            lens.farClipPlane=190;
            sunlight=RenderSettings.sun;
            if(!sunlight) sunlight=new GameObject("Sun").AddComponent<Light>();
            RenderSettings.sun=sunlight;
            sunlight.type=LightType.Directional;
            sunlight.shadows=LightShadows.Soft;
            InitOcean();
        }

        void StartWorld()
        {
            labRoot=new GameObject("Creature lab");
            labRoot.transform.SetParent(transform,false);
            surface=CreateMaterial("GenesisLit");
            river=new Material(surface);
            river.SetFloat("_Water",1);
            bones=CreateMaterial("GenesisBones");
            land=new Surface(labRoot.transform,"Meadow",surface,false);
            foliage=new Surface(labRoot.transform,"Flora",surface,false);
            grass=new Surface(labRoot.transform,"Meadow grass",surface,false);
            foodMesh=new Surface(labRoot.transform,"Fruit",surface,true);
            scenery=new Material(surface);
            scenery.SetFloat("_Scenery",1);
            resources=new Surface(labRoot.transform,"Harvest sites",scenery,false);
            buildings=new Surface(labRoot.transform,"Camp",scenery,false);
            workEffects=new Surface(labRoot.transform,"Work effects",surface,true);
            blueprint=new Surface(labRoot.transform,"Placement",surface,true);
            predator=new Surface(labRoot.transform,"Ashmaw",surface,true);
            joints=new Surface(labRoot.transform,"Skeleton",bones,true);
            joints.renderer.shadowCastingMode=ShadowCastingMode.Off;
            water=new Surface(labRoot.transform,"Stream",river,false);
            var plane=new Geometry();
            plane.Add(new V(-60,0,-60),0x1e535b);
            plane.Add(new V(-60,0,60),0x1e535b);
            plane.Add(new V(60,0,60),0x1e535b);
            plane.Add(new V(60,0,-60),0x1e535b);
            plane.Quad(0,1,2,3);
            water.Upload(plane);
            LoadWorld(World.Create(7319));
            InitUI();
        }

        void LoadWorld(World value)
        {
            world=value;
            world.LoadDoors();
            lastEvent=world.EventNumber;
            beastRig=new Rig();
            accumulator=0;
            int count=world.animals.Length;
            rigs=new Rig[count];
            if(population==null)
            {
                population=new Surface[count];
                models=new BioMesh[count];
                for(int i=0;i<count;i++)
                {
                    population[i]=new Surface(labRoot.transform,"Creature "+i,surface,true);
                    models[i]=new BioMesh();
                }
            }
            for(int i=0;i<count;i++) rigs[i]=new Rig();
            campRevision=-1;
            world.CancelWork();
            habitat=new Habitat();
            habitat.Build(world);
            land.Upload(habitat.ground);
            foliage.Upload(habitat.flora);
            grass.Upload(habitat.grass);
            lastFoodMask=-1;
        }

        float accumulator;
        long lastFoodMask;
        void DrawFood()
        {
            long mask=0;
            for(int i=0;i<world.food.Length;i++)
                if(world.food[i].cooldown<=0) mask|=1L<<i;
            if(lastFoodMask==mask) return;
            lastFoodMask=mask;
            berries.Clear();
            for(int i=0;i<world.food.Length;i++)
            {
                if((mask&(1L<<i))==0) continue;
                Food f=world.food[i];
                var p=new V(f.x,world.Height(f.x,f.z)+.16f,f.z);
                berries.Oval(p,new V(.25f,0,0),new V(0,.17f,0),new V(0,0,.25f),0x548a45,8,5);
                for(int j=0;j<3;j++)
                {
                    float a=i+j*2.094f;
                    V q=p+new V(.13f*Mathf.Sin(a),.16f+.05f*j,.13f*Mathf.Cos(a));
                    berries.Oval(q,new V(.13f,0,0),new V(0,.13f,0),new V(0,0,.13f),0xff7834,8,5);
                }
            }
            foodMesh.Upload(berries);
        }

        void ReadControls(out float x,out float z,out bool sprint)
        {
            x=z=0;
            sprint=false;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var k=Keyboard.current;
            if(k!=null)
            {
                if(k.wKey.isPressed || k.upArrowKey.isPressed) z++;
                if(k.sKey.isPressed || k.downArrowKey.isPressed) z--;
                if(k.aKey.isPressed || k.leftArrowKey.isPressed) x--;
                if(k.dKey.isPressed || k.rightArrowKey.isPressed) x++;
                sprint |= k.shiftKey.isPressed;
            }
            var m=Mouse.current;
            if (m==null) return;
            Vector3 pointer=m.position.ReadValue();
            bool drag=m.rightButton.isPressed;
            float scroll=m.scroll.ReadValue().y/120f;
#else
            if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)) z++;
            if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)) z--;
            if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) x--;
            if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) x++;
            sprint|=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            Vector3 pointer=Input.mousePosition;
            bool drag=Input.GetMouseButton(1);
            float scroll=Input.mouseScrollDelta.y;
#endif
            if(stage==Stage.Ocean) oceanZoom=Mathf.Clamp(oceanZoom-scroll*.08f,.52f,1.3f);
            if(stage==Stage.Lab && pointer.x>panelWidth)
            {
                zoom=Mathf.Clamp(zoom-scroll*.08f,.52f,2.4f);
                if(drag && rotating)
                {
                    yaw-=(pointer.x-lastPointer.x)*.006f;
                    pitch=Mathf.Clamp(pitch-(pointer.y-lastPointer.y)*.006f,-.12f,1.4f);
                }
            }
            lastPointer=pointer;
            rotating=drag;
        }

        void Update()
        {
            fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,Time.unscaledDeltaTime),.08f);
            if(stage!=Stage.Lab) { TickOcean(); return; }
            TickUI();
            ReadControls(out float x,out float z,out bool sprint);
            if(!paused && (x!=0 || z!=0))
            {
                gait=0;
                world.autoWalk=false;
                float length=Mathf.Sqrt(x*x+z*z);
                x/=length;
                z/=length;
            }
            sprint |= gait==2;
            world.InField=view==View.World;
            world.AimAt(yaw);
            float sn=Mathf.Sin(yaw),cs=Mathf.Cos(yaw);
            const float dt=1f/60;
            if(!paused) accumulator+=Mathf.Min(.2f,Time.deltaTime);
            if(accumulator<dt)
                for(int i=0;i<rigs.Length;i++) rigs[i].Step(world.animals[i],world,0);
            while(accumulator>=dt)
            {
                world.Step(dt,x*cs-z*sn,-x*sn-z*cs,sprint);
                if(world.InField)beastRig.Step(world.hunt.beast,world,dt);
                for(int i=0;i<rigs.Length;i++) rigs[i].Step(world.animals[i],world,dt);
                accumulator-=dt;
            }

            for(int i=0;i<rigs.Length;i++)
            {
                Animal a=world.animals[i];
                Pose p=rigs[i].pose;
                if(i==0 && previewGene!=null)
                {
                    preview.x=a.x; preview.z=a.z; preview.yaw=a.yaw; preview.gene=previewGene;
                    previewRig.Step(preview,world,Time.deltaTime);
                    a=preview;
                    p=previewRig.pose;
                }
                models[i].Build(a,p,i==0);
                population[i].Upload(models[i].geo);
                if(i==0)
                {
                    joints.renderer.enabled=showRig;
                    if(showRig)
                    {
                        skeleton.Build(p,a.gene);
                        joints.Upload(skeleton.overlay);
                    }
                    Frame(a);
                }
            }
            predator.renderer.enabled=world.InField && world.hunt.absent<=0 && world.EnemyDistance<32;
            if(predator.renderer.enabled)
            {
                beastRig.Step(world.hunt.beast,world,0);
                beastMesh.Build(world.hunt.beast,beastRig.pose,true,true);
                predator.Upload(beastMesh.geo);
            }
            if(lastEvent!=world.EventNumber)
            {
                lastEvent=world.EventNumber;
                Notify(world.Report);
                if(world.Fallen)Save(1);
            }
            DrawFood();
            if(campRevision!=world.Revision)
            {
                if(habitat.RefreshPlots()){foliage.Upload(habitat.flora);grass.Upload(habitat.grass);}
                habitat.RefreshResources();
                resources.Upload(habitat.resources);
            }
            if(campRevision!=world.Revision || campMesh.hiddenRoof!=world.Cutaway || campMesh.doorFrame!=world.DoorFrame)
            {
                campMesh.Rebuild(world);
                buildings.Upload(campMesh.built);
                campRevision=world.Revision;
            }
            campMesh.Animate(world,rigs[0].pose,view==View.World);
            workEffects.Upload(campMesh.effects);
            blueprint.Upload(campMesh.ghost);
        }

        void Frame(Animal a)
        {
            float day=world.day*Mathf.PI*2;
            float sun=-Mathf.Cos(day);
            float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.34f,.38f,sun));
            float dusk=Mathf.Exp(-17*sun*sun);
            sunlight.transform.rotation=Quaternion.LookRotation(
                new Vector3(13*Mathf.Sin(day),-7-14*Mathf.Abs(sun),-10));
            sunlight.color=Color.Lerp(new Color(.45f,.6f,1),new Color(1,.84f,.71f),k);
            sunlight.intensity=.3f+.72f*k;
            Color sky=Color.Lerp(new Color(.07f,.11f,.17f),new Color(.59f,.58f,.56f),k);
            sky=Color.Lerp(sky,new Color(.78f,.36f,.25f),.74f*dusk);
            lens.backgroundColor=sky;
            Shader.SetGlobalColor("_GenesisSky",QualitySettings.activeColorSpace==ColorSpace.Linear?sky.linear:sky);
            Shader.SetGlobalFloat("_GenesisDay",k);
            Shader.SetGlobalFloat("_GenesisTime",world.time);
            float size=a.gene.size;
            Vector3 target=new Vector3(-a.x+.42f*size*Mathf.Sin(a.yaw),
                world.SurfaceHeight(a.x,a.z)+1.32f*size,a.z-.42f*size*Mathf.Cos(a.yaw));
            bool fieldView=view==View.World;
            float combat=fieldView && world.Fighting?Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,5.9f,world.EnemyDistance)):0;
            target+=new Vector3(a.x-world.hunt.beast.x,0,world.hunt.beast.z-a.z)*(.48f*combat);
            bool placing=fieldView && world.Blueprint>=World.Foundation;
            bool inspect=fieldView && world.Exterior && !placing;
            bool inside=fieldView && world.OnBase && !inspect;
            if(placing || inspect)
            {
                var focus=placing?world.PreviewBuilding():world.CurrentTile;
                if(focus!=null)target=Vector3.Lerp(target,new Vector3(-focus.x,3.45f,focus.z),placing?.53f:1);
                target.y=3.45f;
            }
            float angle=fieldView?Mathf.Clamp(pitch+(placing?.73f:inside?.62f:.31f),.2f,1.43f):pitch;
            float radius=placing?21:inspect?19:inside?16:fieldView?13f+2.6f*combat:8.45f;
            scenery.SetFloat("_Scenery",inspect?0:1);
            Vector3 pos=target+new Vector3(-Mathf.Sin(yaw)*Mathf.Cos(angle),
                Mathf.Sin(angle),Mathf.Cos(yaw)*Mathf.Cos(angle))*(radius*zoom*(placing || inspect?1:size));
            pos.y=Mathf.Max(pos.y,.3f+world.Height(-pos.x,pos.z));
            lens.transform.position=pos;
            lens.transform.LookAt(target);
            Shader.SetGlobalVector("_PlayerFocus",new Vector4(target.x,target.y,target.z,size));
            lens.ResetProjectionMatrix();
            var projection=lens.projectionMatrix;
            projection.m02-=panelWidth/(float)Mathf.Max(Screen.width,1);
            lens.projectionMatrix=projection;
        }

        void OnDestroy()
        {
            foreach(var mf in GetComponentsInChildren<MeshFilter>(true)) Destroy(mf.sharedMesh);
            Destroy(abyss); Destroy(cellSkin); Destroy(pollen);
            Destroy(surface); Destroy(scenery); Destroy(river); Destroy(bones);
        }

        // Reflect X and reverse the winding when entering Unity's left-handed coordinates.
        sealed class Surface
        {
            readonly Mesh mesh;
            public readonly MeshRenderer renderer;
            Vector3[] positions=new Vector3[0];
            Color[] colors=new Color[0];
            Vector4[] skin=new Vector4[0];
            int[] indices=new int[0];
            public Surface(Transform root,string name,Material material,bool dynamicMesh)
            {
                var go=new GameObject(name);
                go.transform.SetParent(root,false);
                mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
                if(dynamicMesh) mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
            }
            public void Upload(Geometry g)
            {
                if(positions.Length<g.count)
                {
                    positions=new Vector3[g.count];
                    colors=new Color[g.count];
                }
                if(indices.Length<g.indexCount) indices=new int[g.indexCount];
                if(skin.Length<g.count) skin=new Vector4[g.count];
                bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
                for(int i=0;i<g.count;i++)
                {
                    int j=i*3;
                    positions[i]=new Vector3(-g.vertices[j],g.vertices[j+1],g.vertices[j+2]);
                    var c=new Color(g.colors[j],g.colors[j+1],g.colors[j+2]);
                    colors[i]=linear?c.linear:c;
                    if(g.skin.Length>0)
                    {
                        int k=i*4;
                        skin[i]=new Vector4(g.skin[k],g.skin[k+1],g.skin[k+2],g.skin[k+3]);
                    }
                }
                for(int i=0;i<g.indexCount;i+=3)
                {
                    indices[i]=g.indices[i]; indices[i+1]=g.indices[i+2]; indices[i+2]=g.indices[i+1];
                }
                mesh.Clear();
                if(g.count==0) return;
                mesh.SetVertices(positions,0,g.count);
                mesh.SetColors(colors,0,g.count);
                // An omitted UV channel can default to w=1 and select the striped hide.
                mesh.SetUVs(0,skin,0,g.count);
                mesh.SetTriangles(indices,0,g.indexCount,0);
                mesh.RecalculateNormals();
            }
        }
    }
}
