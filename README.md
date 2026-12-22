# Genesis · Echoes of Life

**1.8 — Waterline**

![The Waterline clearing rendered in Blender](Web/outpost.jpg)

[Watch the gameplay clip](Releases/Genesis-1.8-Gameplay.mp4) · [Watch the Blender walk](Releases/Genesis-1.8-Walk.mp4) · [Download the animated Blender scene](Releases/Genesis-1.8.blend) · [Rebuild the artwork](Art/README.md)

The title illustration is a Blender Cycles render of the game’s creature and cabin. The Blender scene includes 49 walking poses at 20 frames per second. The gameplay clip shows the WebGL player with the interface hidden and staged starting positions.

Choose **Survival** to gather wood and stone and defend your camp from a six-legged predator. Start in **Creature lab** to design a land animal with two to eight legs, or play **New life** to evolve a bioluminescent swimmer into a land descendant.

This English-language prototype includes predation, sharp teeth and visible blood on land and in the water.

## Play offline

Download [Genesis 1.8](Releases/Genesis-1.8.zip), extract the archive and open `Genesis.html` in a recent desktop browser with WebGL 2, WebAssembly and local storage. The player includes the runtime, fonts and other assets. If your browser restricts local HTML, run `python -m http.server 3000 --bind 127.0.0.1` in the extracted folder and visit `http://127.0.0.1:3000/Genesis.html`.

### Find water and food

![Drinking from the river in the browser game](Releases/Genesis-1.8-River.jpg)

In **Survival**, follow the river to find fresh water. Sprinting and gathering use up food and water faster. Cold nights also increase hunger. If either meter empties you lose two health per second, even while resting. Respawning restores both meters to 75.

- **Drink** with **X** near the river. Stay still for 1.8 seconds while your creature turns, lowers its head and drinks. Getting hit can interrupt it.
- **Forage** by walking into orange sunfruit. Each fruit restores up to 22 food, 4 water, 24 energy and 8 health.
- **Hunt** Ashmaw for two pieces of raw meat. Stand within four metres of a campfire and press **C** to roast one piece using one wood. After six seconds of game time the roast goes into your inventory. Cooking progress survives a save and reload.
- **Eat** a roast with **Z** for up to 60 food, 15 health and 35 energy.

### Build your own base

![A timber cabin built in Survival](Releases/Genesis-1.7-Homestead.jpg)

Choose **Survival**, gather wood with **E** and stone with **F**, then press **B** and select **Base**. A one-room cabin with a door costs **21 wood and 10 stone**. In Unity, B switches the left panel between camp and base recipes.

| Key | Piece | Wood | Stone | Placement |
|---|---|---:|---:|---|
| 1 | Foundation | 4 | 4 | Start on level ground or extend an existing floor |
| 2 | Timber wall | 3 | 1 | Fills an unused edge |
| 3 | Double door | 4 | 2 | Slides open with V |
| 4 | Gable roof | 4 | 1 | Needs two walls or doors on this tile |

1. Place a foundation in the starting clearing. The grid uses six-metre squares. Walk to another tile or press **R** to cycle sites. Clear trees and boulders first. Harvest sites stay dormant under a floor.
2. Use **Enter** to confirm each green preview. From your foundation, fit one door and three walls. **R** cycles free edges. **Esc** cancels without spending resources.
3. Add a roof. **R** turns the ridge before placement. Press **H** for an exterior view and again to return. The roof above you hides indoors. Walk up to a door and press **V** to open or close it. Stand clear when closing.
4. For a larger hall, add foundations side by side, roof every tile and close the perimeter. The builder offers outside edges before shared edges. A closed room restores ten energy per second at rest and serves as a respawn point. Open doors and breaches expose connected rooms.
5. Walls withstand ten hits and doors withstand eight. Repair damage with **T**. A roof falls when a breach leaves fewer than two supports. To remodel, use the arrow next to **Dismantle** to select a nearby piece. Remove dependent parts first.

[See the inside](Releases/Genesis-1.7-Interior.jpg) · [See the lanterns at night](Releases/Genesis-1.7-Night.jpg)

### Surviving Ashmaw

![A staged encounter in Survival showing the warning ring before a strike](Releases/Genesis-1.6-Ashmaw.jpg)

Ashmaw patrols during daylight and gives chase within 6.5 metres. From 18:00 to 06:00 it tracks you across the valley. Press **G** to roar if you want to draw it out. Combat runs in Survival only.

- **Dodge** with Shift and WASD. The outer red ring marks the impact area. The inner circle shrinks for 0.94 seconds. Get outside before it closes or put a palisade between you and Ashmaw. A hit costs 25 health.
- **Bite** with **Q**. Your creature turns and snaps after a short wind-up. Stay in range until contact. A bite deals 26 damage, or 38 with the stone axe equipped. Killing Ashmaw restores up to 20 health and 30 energy and gives you 65 seconds before it returns.
- **Defend the camp** by drawing Ashmaw away. A fire breaks after three hits, a shelter after five and a palisade after six. Each hit leaves visible damage. Press **T** within five metres to fully repair the nearest damaged structure for one wood and one stone.
- **Heal** by eating sunfruit for eight health or resting at a fire or shelter when Ashmaw has stopped hunting.
- **Respawn** with **Enter** on the newest enclosed foundation, then at a surviving shelter or the starting clearing if no base is sealed. You keep equipment and buildings. Half of each carried material, rounded down, drops in a pack. Move within 1.5 metres to recover supplies. Another drop merges with any outstanding pack up to capacity. You get ten seconds of protection unless you initiate combat.

### Your first camp

![A staged camp in Survival with the building menu open](Releases/Genesis-1.5-Survival.jpg)

1. Select **Survival** from the main menu or the land navigation bar. The starting clearing has a fir and a boulder with blue crystals. The browser marks the nearest resource of each type within eight metres.
2. Press **E** to chop a tree or **F** to mine a boulder. In the browser you can also click a marker or a toolbar button. Your creature approaches and swings automatically. Move or press the same action again to stop. Each hit costs two energy and gives two materials. After four hits the site recovers for 90 simulation seconds.
3. In the browser, press **B** for **Build & craft**. Unity lists the recipes directly in the Survival panel. Choose **Campfire**. Drag the camera to aim or walk to a better spot. Press **R** to rotate in 45° steps. A green preview means the site is clear. Red means placement is blocked. Press **Enter** to build or **Esc** to cancel. Materials are spent on placement.
4. Rest within four metres of a campfire or shelter. Between 18:00 and 06:00, exposure drains an extra 0.7 energy per second in Survival. Low energy limits sprinting and harvesting. Orange sunfruit restores 24 energy. You can always walk.
5. To reclaim materials, stand within five metres and dismantle the nearest structure. You recover half of each cost rounded down. A world holds up to 96 structures.

| Recipe | Wood | Stone | Effect |
|---|---:|---:|---|
| Campfire | 4 | 3 | Warmth and 4 energy per second at rest |
| Shelter | 8 | 5 | Warmth and 8 energy per second at rest |
| Palisade | 4 | 1 | Blocks movement and bites in both directions |
| Stone axe | 3 | 2 | Faster chopping, 3 wood per strike and stronger bites |
| Stone pick | 2 | 3 | Faster mining and 3 stone per strike |

Tools equip automatically. The stronger resting bonus applies where shelters and fires overlap. Regular energy costs still apply. The land world keeps stock, upgrades, buildings and partially harvested sites across saves and generations. Worlds from before 1.5 start with an empty inventory. Pre-1.6 worlds start at full health with undamaged buildings. Saves retain combat timers, including the target of an incoming strike.

### Skin and movement

Open **Creature lab → Editor → Skin & markings** and choose **Stripes**, **Spots** or **Marble**. Pair each pattern with any of six colors. Drag to turn the camera and scroll to inspect individual scales, the plates along the belly, the horn ridges and the iris.

[Compare the same pose in 1.3 and 1.4](Releases/Genesis-1.4-Comparison.jpg) or [watch the new skins in motion](Releases/Genesis-1.4-Motion.mp4). The clip uses fixed simulation steps with the interface hidden.

In **Creature lab**, select **Walk**, then **Run**. Drag to view the animal from the side. Watch how the shoulders settle over a supporting paw, the wrist folds on the way forward and the claws level out before contact. A quadruped moves from a four-beat walk to a diagonal trot. Longer bodies pass the step from one pair of limbs to the next. The head follows nearby fruit during manual travel. At rest the animal breathes, scans and sniffs.

In **Lab**, inspect the skeleton and foot clearance. In the browser, use the speed button to slow playback to ¼ speed or pause and press the step button to advance by 1/60 second. The preview gaits do not use energy or eat fruit.

### Ocean

1. Select **New life**, choose a seed and difficulty, then select **Begin evolution**. Repeating the seed and difficulty recreates the starting conditions.
2. Hold **D** or **→** to follow the first five golden spores. Swim with WASD or the arrow keys. Hold Shift to sprint. Scroll to zoom in or out while swimming. In the browser, hold the mouse or your finger in the direction you want to go.
3. Spores give one biomass and purple grazers give two. Five red hunters pursue nearby prey. Watch the map for danger. The swimmer bends into turns, sweeps its fins and leaves bubbles in its wake. Bites release blood at the point of contact. The wounded creature recoils and is briefly protected from further hits.
4. Choose a mutation at 5, 12, 21 and 32 biomass. A flagellum increases speed, armor reduces damage, a filter increases reach and photosynthesis restores health and energy. Each adaptation adds a young swimmer that helps gather food.
5. The final choice unlocks a descendant. Armor and filters influence leg count. All four adaptations shape the body, and the most frequent trait determines color. In the browser, applying the descendant changes the current design and can be undone. Unity starts a new lab world using the ocean seed. Save your old world manually first if you want to keep it.

Press **Esc** or **P** to pause. Save from the pause menu or with **Ctrl+S**. **Continue** opens the latest automatic checkpoint. The ocean saves on entry, around mutations and every 20 seconds of play. Death leaves the last checkpoint intact. Starting another life replaces the ocean autosave.

### Land controls

| Input | Action |
|---|---|
| WASD, Shift | Move, sprint |
| E, F | Chop wood, mine stone |
| X, C, Z | Drink, cook, eat a roast |
| B in the browser | Show crafting and building recipes |
| 1–4 in Base, R | Select a piece, cycle placement or turn the roof |
| V, H | Operate door, toggle exterior view |
| P in the browser | Hide or restore the land interface |
| Q, G, T | Bite, roar, repair |
| Enter | Confirm placement or respawn when fallen |
| Hold right mouse and drag | Orbit the camera |
| Mouse wheel | Zoom |
| Space in the browser, P in Unity | Pause or resume |
| Esc | Settings and saves |
| F3 | Motion diagnostics |

Choose **Survival** to explore the conifer forest and riverbank with seven other grazers. Eating the first orange fruit increases size. Further growth happens every five fruits up to the size limit. Fruit returns after 24 simulation seconds. A day lasts three simulation minutes.

### Lineage

Select a mate and compare offspring A, B and C. The world pauses during comparison. The browser lets you inspect each parent and the child at the same scale.

A child inherits its leg count and markings independently. Each trait has a 50% chance of coming from either parent. Each body proportion blends both parents' values with contributions between 20% and 80%. One proportion changes by another 3 to 8 percentage points within the editor limits. The earlier palette entry dominates when two color alleles differ. A carried color may emerge again later. A manual color change overrides both alleles while the selected color differs from the inherited one.

**Play as offspring** gives you an adult successor in the same location with full energy and a fresh food counter. Other animals and world time are preserved. The family tree keeps the last twelve pairings.

## Saves

The ocean and lab each have separate manual and automatic slots. The lab loads its autosave on entry and saves every 45 seconds during play and on normal exit. Existing saves keep their user-entered names. Older ocean saves initialize the new motion fields at rest. The lab upgrades version 1 saves to version 2 at generation zero. Creatures from saves without markings start with stripes.

Browser storage is specific to the browser profile and origin. Use **Settings → Export** in the lab before changing device, path or port. Import accepts valid Genesis JSON up to 1 MB. Importing the whole world includes its lineage. Importing just the creature applies its body, color and markings. Ocean saves are local only. Unity uses `Application.persistentDataPath`, checks temporary JSON before replacement and retains backup files.

## Develop and test

The browser player uses .NET WebAssembly and Three.js. Unity and the browser share C# simulation, geometry and animation in `Assets/Scripts`. Each has its own renderer and interface.

- `Simulation/Survival.cs` handles harvest, costs, placement, rest and night exposure. `WorldGeneration/Habitat.cs` registers the resource sites in stable order. `WorldGeneration/CampMesh.cs` draws structures and animated effects.
- `Simulation/Provisioning.cs` handles hunger, thirst, drinking, campfire cooking and meals.
- `Simulation/BaseBuilding.cs` handles snapping, support and enclosure checks. `WorldGeneration/BaseMesh.cs` builds the floor, walls, doors and roof from timber, stone and metal parts.
- `Simulation/Hunt.cs` handles patrols, attacks, damage, repairs, death and recovery.
- `Primordial/Swimming.cs` steps the ocean. `CellMesh.cs` integrates the turning and swimming waves along the spine and articulates the fins, gills and jaws. `Pond.cs` handles generation, evolution and save validation.
- Land motion uses Y up and Z forward. `Animation/Rig.cs` calculates planted contacts, two-bone inverse kinematics, slope alignment, spine flexion, feeding and tail lag. `CreatureEditor/BioMesh.cs` builds the skin around the pose.
- `Assets/Shaders/Hide.hlsl` shades the rest-pose coordinates on each animated mesh. Unity includes the file directly. `Web/hide.js` translates the shared math for the WebGL material.
- `Genetics/Inheritance.cs` keeps inheritance randomness separate from editor mutations. Previews use a dedicated skeleton. The pose is rebuilt after loading.

From the project root, use .NET SDK 8.0.410, Node 24 and npm 11. The first setup needs NuGet and npm access.

```sh
dotnet run --project Tests -c Release
cd Web
npm ci
npm run build
npm test
```

Run `npm run dev` for development. Restart after C# changes. The build outputs `Web/dist` and the portable `Builds/Genesis.html`. The latter includes licenses for the runtime, Three.js, Lucide and fonts.

The browser tests use Chromium at `/usr/bin/chromium`. Set `CHROMIUM` to override the executable. Playwright serves only the bundled HTML and rejects other network requests. The cloud browser restricts direct file access. For software rendering, use `GENESIS_TEST_SCALE=.52 npm test` to lower the pixel density in the interaction tests. The render test keeps its fixed resolution. The provisions test drinks, starts a roast, reloads the cooking timer and eats the meal. The Survival test gathers both resources, places a campfire and reloads the camp. The base test supplies the starting materials, assembles a cabin through the controls and reloads an open door. The combat test stages encounters from a saved world, then uses the player controls to roar, attack, defeat Ashmaw, repair a palisade and locate a dropped pack after respawning. The render test holds the camera, pose and base color fixed, compares pixels for all three patterns, restores the first appearance and verifies zoom while swimming.

### Unity and Windows

Open the project in an activated Unity 6000.7.1f1 editor with Windows Build Support and import URP 17.7.0. Run **Genesis → Prepare project** to create the scene and renderer assets. Open `Assets/Scenes/Genesis.unity` and press Play. Use the default Input Manager or Both. **Genesis → Build Windows x64** writes `Builds/Windows/Genesis.exe`. Keep the output directory together. For a batch build, set `UNITY` to the editor executable and run from the project root.

```sh
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -executeMethod Genesis.Build.Windows -logFile -
```

## Verification and limits

Twelve .NET suites cover movement, simulation, genetics, body geometry, terrain, gathering, building, combat, hunger, thirst, cooking, pack recovery, saves, the ocean campaign on all difficulties and swimming geometry. Mesh tests check that skin coordinates stay fixed during gait changes, jaw motion and swimming. The Unity runtime C# has also been compiled against UnityEngine 2021.3.33 references. Unity 6.7 import, editor scripts, shaders, JsonUtility, the Windows player and Unity Profiler require the Unity editor and remain unverified. Target hardware frame rate has not been measured.

The ocean is a short playable stage. The transition to land uses the lab. Later epochs, autonomous reproduction among land grazers and juvenile land animals are outside this build. Small pebbles and distant tree silhouettes are decorative. Palisades, walls and closed doors block travel. Base building supports one storey on a fixed grid. There is one land predator. Its pursuit uses direct steering and it attacks structures in its path. Extreme proportions and tight turns can still cause limbs to overlap.
