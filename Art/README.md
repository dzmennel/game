# Waterline artwork

The browser uses WebGL for live play. Blender 4.3.2 and Cycles render the valley cover. The same Genesis models appear in both. The Blender scene adds instanced fir trees, meadow grass, ferns, firelight, depth of field, mist and procedural materials. The cover is a staged scene.

## Rebuild the scene

From the repository root with .NET 8 and Blender available, run

```sh
dotnet run --project Art/Export -c Release
blender -b --factory-startup -t 3 -P Art/wilds.py
```

The exporter places a modular house and fire, simulates a quadruped at 60 steps per second and writes its mesh at 20 poses per second. It converts the world to Blender Z-up coordinates. The script reads `Builds/land.bin` and creates `Builds/Genesis-Outpost.blend` with 49 frames of shape-key animation. The camera looks at the clearing. Open the file, switch to camera view with Numpad 0 and use Space to play. The renderer writes frame 24 to `Builds/Outpost.png`. For a lower-resolution preview without saving a .blend, set `GENESIS_DRAFT=1`.

You can supply a land save with `dotnet run --project Art/Export -c Release -- /path/to/save.json`. This exports a single pose, terrain and the active camp. Adjust the camera and procedural scenery for homes away from the clearing. The exporter omits other animals and inventory. No editing of the original save is required.

The cloud Blender build lacks its internal denoiser. The cover uses Intel Open Image Denoise 2.3.3 on the rendered frame. With FFmpeg and `oidnDenoise` on your path, run

```sh
ffmpeg -y -i Builds/Outpost.png -pix_fmt gbrpf32le Builds/Raw.pfm
oidnDenoise --ldr Builds/Raw.pfm --srgb -o Builds/Clean.pfm -t float
ffmpeg -y -i Builds/Clean.pfm -q:v 1 Web/outpost.jpg
```

Run `blender -b --factory-startup -P Art/ground.py` to recreate the seamless texture in `Web/ground.png`. Its channels hold soil variation, rock grain and fine surface detail. Both images ship inside the portable HTML.

## Walking animation

[Watch the short Blender render](../Releases/Genesis-1.8-Walk.mp4). All 49 poses come from the simulated walk. For this 768 × 432 clip we turn off volumetric mist, use five samples per pixel and hold the sampling seed fixed to reduce flicker. The .blend keeps its full-resolution cover settings.

To render the sequence again, run these commands from the repository root with Blender, FFmpeg and Intel Open Image Denoise on your path.

```sh
blender -b Releases/Genesis-1.8.blend -t 3 -P Art/walk.py -a
cd Builds/Walk
for frame in walk-*.png
do
    ffmpeg -y -loglevel error -i "$frame" -pix_fmt gbrpf32le Raw.pfm
    oidnDenoise --ldr Raw.pfm --srgb -o Clean.pfm -t float
    ffmpeg -y -loglevel error -i Clean.pfm -pix_fmt rgb24 "clean-${frame#walk-}"
done
ffmpeg -framerate 20 -start_number 1 -i clean-%04d.png -c:v libx264 -pix_fmt yuv420p -crf 15 -preset fast -movflags +faststart Walk.mp4
```

## Gameplay footage

Run `node showcase.mjs` in Web after a browser build. The capture uses the offline player and staged snapshots. It records the actual animated meshes at 18 frames per second with the interface hidden. Frames are saved in `Builds/Reel`. The shots are bank, stride, hunt and hearth, in that order. The capture takes several minutes with software rendering.
