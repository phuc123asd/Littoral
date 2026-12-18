"""Export evaluated Blender bone directions for Littoral's Athlete-field clips.
Run Script asks for the original Unity JSON, then opens a JSON save dialog. This does not write Unity .anim files.
"""
import bpy
import json
import math
import numpy as np
from pathlib import Path
from bpy.props import StringProperty
from bpy_extras.io_utils import ExportHelper, ImportHelper

SOURCE_JSON = ''  # Select the source pose JSON for each animation.


def export_directions(filepath, rig=None, source_json=None):
    rig = rig or bpy.context.object
    if rig and rig.type == 'MESH':
        rig = rig.find_armature()
    if not rig or rig.type != 'ARMATURE':
        rigs = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
        if len(rigs) != 1:
            raise ValueError('Select the animated Armature or its mesh.')
        rig = rigs[0]
    if not rig.animation_data or not rig.animation_data.action:
        raise ValueError('Armature has no active Action.')
    action = rig.animation_data.action
    if any(not track.mute for track in rig.animation_data.nla_tracks):
        raise ValueError('Mute NLA tracks to export only the selected Action.')
    source_path = Path(source_json or SOURCE_JSON)
    if not source_path.is_file():
        raise ValueError('Select the original JSON exported from Unity (not the edited JSON).')
    reference = json.loads(source_path.read_text(encoding='utf-8'))
    if reference.get('format') != 'littoral-bone-poses' or reference.get('version') != 1:
        raise ValueError('SOURCE_JSON must be the original Unity bone pose export.')
    if Path(filepath).resolve() == source_path.resolve():
        raise ValueError('Choose another filename; preserve the original Unity JSON.')
    provenance = action.get('unity_source', '')
    if provenance and provenance != reference.get('source'):
        raise ValueError('Wrong source JSON: this Action belongs to ' + provenance)
    if abs((float(action.frame_range[1])-float(action.frame_range[0])) /
           (bpy.context.scene.render.fps/bpy.context.scene.render.fps_base) - float(reference['duration'])) > 0.001:
        raise ValueError('Keep the original animation duration to overwrite its Unity clip.')
    names = [b['name'] for b in reference['bones']]
    if any(n not in rig.data.bones for n in names):
        raise ValueError('Skeleton does not match SOURCE_JSON.')
    source = np.array([[b['rest']['position'][k] for k in 'xyz'] for b in reference['bones']])
    target = np.array([rig.data.bones[n].head_local[:] for n in names])
    x, y = source-source.mean(0), target-target.mean(0)
    u, singular, vt = np.linalg.svd(x.T @ y)
    axes = vt.T @ u.T
    denominator = float((x*x).sum())
    if denominator < 1e-12:
        raise ValueError('Degenerate source skeleton.')
    scale = singular.sum()/denominator
    fitted = scale*x@axes.T + target.mean(0)
    error = np.max(np.linalg.norm(fitted-target, axis=1))
    if error > max(np.linalg.norm(np.ptp(target, axis=0))*.005, 1e-5):
        raise ValueError('Rest skeleton mismatch; use the original Athlete.fbx rig.')
    pairs = {'lean': ('Spine', 'Neck')}
    for prefix, side in [('l', 'Left'), ('r', 'Right')]:
        for field, a, b in [('Arm', 'Arm', 'ForeArm'), ('Elbow', 'ForeArm', 'Hand'),
                            ('Thigh', 'UpLeg', 'Leg'), ('Knee', 'Leg', 'Foot'),
                            ('Foot', 'Foot', 'ToeBase')]:
            pairs[prefix+field] = (side+a, side+b)
    for a, b in pairs.values():
        for name in (a, b):
            if 'mixamorig:'+name not in rig.pose.bones:
                raise ValueError('Missing bone: '+name)
    action = rig.animation_data.action
    start, end = map(float, action.frame_range)
    scene = bpy.context.scene
    fps = scene.render.fps/scene.render.fps_base
    duration = (end-start)/fps
    if duration <= 0:
        raise ValueError('Action has no animation interval.')
    frames = []
    old_frame, old_subframe = scene.frame_current, scene.frame_subframe
    try:
        for i in range(math.ceil(duration*60)+1):
            time = min(i/60, duration)
            frame = start+time*fps
            scene.frame_set(math.floor(frame), subframe=frame % 1)
            evaluated = rig.evaluated_get(bpy.context.evaluated_depsgraph_get())
            result = {'time': time}
            for field, (a, b) in pairs.items():
                delta = evaluated.pose.bones['mixamorig:'+b].head - evaluated.pose.bones['mixamorig:'+a].head
                direction = axes.T @ np.array(delta)
                length = np.linalg.norm(direction)
                if length < 1e-9 or not np.isfinite(direction).all():
                    raise ValueError('Invalid bone direction: '+field)
                result[field] = (direction/length).tolist()
            frames.append(result)
    finally:
        scene.frame_set(old_frame, subframe=old_subframe)
    output = {'format': 'littoral-athlete-directions', 'version': 1,
              'clip': reference['clip'], 'sourceAsset': reference['source'],
              'blenderAction': action.name, 'frameRate': 60, 'duration': duration,
              'loop': bool(reference.get('loop', True)),
              'fields': list(pairs), 'frames': frames,
              'limitations': 'Directions only. Does not preserve bone twist, wrist/finger animation, gaze, root translation or pelvis offsets. Other source clip fields must be retained by the Unity importer.'}
    Path(filepath).write_text(json.dumps(output, ensure_ascii=False, indent=2, allow_nan=False), encoding='utf-8')
    print('Exported', len(frames), 'samples to', filepath)
    return output


class EXPORT_OT_littoral_directions(bpy.types.Operator, ExportHelper):
    bl_idname = 'export_anim.littoral_directions'
    bl_label = '2. Luu JSON da sua (.json)'
    filename_ext = '.json'
    filter_glob: StringProperty(default='*.json', options={'HIDDEN'})

    source_json: StringProperty(options={'HIDDEN'})
    rig_name: StringProperty(options={'HIDDEN'})
    action_name: StringProperty(options={'HIDDEN'})

    def execute(self, context):
        try:
            rig = bpy.data.objects.get(self.rig_name) if self.rig_name else context.object
            if not rig or not rig.animation_data or not rig.animation_data.action or rig.animation_data.action.name != self.action_name:
                raise ValueError('Active Action changed. Run export again for the desired animation.')
            result = export_directions(self.filepath, rig, self.source_json)
            self.report({'INFO'}, f'Exported {len(result["frames"])} samples at 60 fps')
            return {'FINISHED'}
        except Exception as error:
            self.report({'ERROR'}, str(error))
            return {'CANCELLED'}


class IMPORT_OT_littoral_source_json(bpy.types.Operator, ImportHelper):
    bl_idname = 'import_anim.littoral_export_reference'
    bl_label = '1. Chon JSON GOC Unity (.json)'
    filename_ext = '.json'
    filter_glob: StringProperty(default='*.json', options={'HIDDEN'})
    rig_name: StringProperty(options={'HIDDEN'})
    action_name: StringProperty(options={'HIDDEN'})

    def invoke(self, context, event):
        obj = context.object
        if obj and obj.type == 'MESH':
            obj = obj.find_armature()
        if not obj or obj.type != 'ARMATURE':
            rigs = [o for o in context.scene.objects if o.type == 'ARMATURE']
            obj = rigs[0] if len(rigs) == 1 else None
        if not obj or not obj.animation_data or not obj.animation_data.action:
            self.report({'ERROR'}, 'Select an armature with an active animation Action.')
            return {'CANCELLED'}
        self.rig_name = obj.name
        self.action_name = obj.animation_data.action.name
        remembered = obj.animation_data.action.get('unity_source_json', '')
        if remembered and Path(remembered).is_file():
            self.filepath = remembered
        else:
            # Blender otherwise reuses the current .blend filename for ImportHelper.
            self.filepath = str(Path(bpy.path.abspath('//')) / 'Chon_JSON_goc_Unity.json')
        return ImportHelper.invoke(self, context, event)

    def execute(self, context):
        try:
            reference = json.loads(Path(self.filepath).read_text(encoding='utf-8'))
            if reference.get('format') != 'littoral-bone-poses' or reference.get('version') != 1:
                raise ValueError('Choose the ORIGINAL bone-pose JSON exported from Unity, not an edited directions JSON.')
            source, rig_name, action_name = self.filepath, self.rig_name, self.action_name
            def choose_output():
                bpy.ops.export_anim.littoral_directions(
                    'INVOKE_DEFAULT', filepath=str(Path(source).parent / (reference['clip']+'_Edited.json')),
                    source_json=source, rig_name=rig_name, action_name=action_name)
                return None
            bpy.app.timers.register(choose_output, first_interval=0.1)
            return {'FINISHED'}
        except Exception as error:
            self.report({'ERROR'}, str(error))
            return {'CANCELLED'}


if __name__ == '__main__':
    for cls in (EXPORT_OT_littoral_directions, IMPORT_OT_littoral_source_json):
        old = getattr(bpy.types, cls.__name__, None)
        if old:
            bpy.utils.unregister_class(old)
        bpy.utils.register_class(cls)
    bpy.ops.import_anim.littoral_export_reference('INVOKE_DEFAULT')
