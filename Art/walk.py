"""Apply the short film's Cycles settings without changing the saved scene."""
from pathlib import Path
import bpy

scene = bpy.context.scene
scene.render.resolution_x = 768
scene.render.resolution_y = 432
scene.render.use_persistent_data = True
bpy.data.objects['Valley mist'].hide_render = True
scene.cycles.samples = 5
scene.cycles.max_bounces = 2
scene.cycles.use_adaptive_sampling = False
scene.cycles.use_animated_seed = False
scene.camera.data.dof.aperture_fstop = 3.0
folder = Path(__file__).resolve().parents[1] / 'Builds' / 'Walk'
folder.mkdir(exist_ok=True, parents=True)
scene.render.filepath = str(folder / 'walk-')
