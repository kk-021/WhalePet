"""Encode the real C# animation output against an illustrative background."""
from pathlib import Path
import bpy
root=Path(__file__).resolve().parents[1]
folder=root/'Build'/'Build'/'Reel'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
r=scene.render
scene.view_settings.view_transform='Standard'
r.resolution_x=800;r.resolution_y=512;r.resolution_percentage=100
r.use_sequencer=True;r.fps=24
scene.frame_start=1;scene.frame_end=360
v=scene.sequence_editor_create()
paths=[folder/f'Pet_{i:03d}.png' for i in range(360)]
assert all(f.is_file() for f in paths)
s=v.strips.new_image("Little Tide",str(paths[0]),1,1)
for f in paths[1:]:s.elements.append(f.name)
s.frame_final_duration=len(paths)
r.image_settings.media_type='VIDEO';r.image_settings.file_format='FFMPEG'
ff=r.ffmpeg;ff.format='MPEG4';ff.codec='H264';ff.constant_rate_factor='PERC_LOSSLESS'
ff.ffmpeg_preset='GOOD';ff.gopsize=12;ff.audio_codec='NONE'
r.filepath=str(folder/'Tide_')
bpy.ops.render.render(animation=True)
mp4=Path(r.frame_path())
if not mp4.exists():mp4=next(folder.glob('Tide_*.mp4'))
assert mp4.stat().st_size>100000
preview=root/'Build'/'Previews'/'WhalePet.mp4'
preview.parent.mkdir(exist_ok=True,parents=True)
mp4.replace(preview)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
v=scene.sequence_editor_create()
s=v.strips.new_movie("Preview",str(preview),1,1)
print("done",preview.stat().st_size,s.frame_duration,s.fps)
assert s.frame_duration==360 and abs(s.fps-24)<.01
