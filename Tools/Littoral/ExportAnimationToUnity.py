"""Export Blender animation for Littoral, including full poses for supported clips.
Run Script opens a save dialog when the Action has a Unity rig reference.
"""
import bpy
import json
import math
import re
import numpy as np
from mathutils import Matrix, Quaternion
from pathlib import Path
from bpy.props import StringProperty
from bpy_extras.io_utils import ExportHelper, ImportHelper

SOURCE_JSON = ''  # Select the source pose JSON for each animation.
RIG_REFERENCE_KEY = 'unity_rig_reference'
FULL_POSE_SOURCES = {
    'Assets/Littoral/Animations/Approach.anim',
    'Assets/Littoral/Animations/Back.anim',
    'Assets/Littoral/Animations/Forward.anim',
    'Assets/Littoral/Animations/Left.anim',
    'Assets/Littoral/Animations/Right.anim',
}
RHYTHM_SOURCE = 'Assets/Littoral/Animations/Rhythm.anim'


def animation_family(reference):
    source = reference['source']
    if reference.get('familySource'):
        return reference['familySource']
    # Older SampleScene exports only recorded the exact Experimental path.
    match = re.fullmatch(r'Assets/LittoralAnimationLab/Experimental/(Approach|Back|Forward|Left|Right|Rhythm)_[0-9a-f]{8}\.anim', source)
    return f'Assets/Littoral/Animations/{match[1]}.anim' if match else source


def has_rhythm_reference(reference):
    rhythm = reference.get('rhythm') or {}
    scale = rhythm.get('metersPerFocus', 0)
    return scale > 0 and math.isfinite(scale) and math.isfinite(rhythm.get('neutralHipsY', math.nan))


def resolve_reference(source_json=None, action=None):
    expected = action.get('unity_source', '') if action else ''
    project = Path(__file__).resolve().parents[2]
    remembered = action.get('unity_source_json', '') if action else ''
    cached = action.get(RIG_REFERENCE_KEY, '') if action else ''
    if cached and not source_json:
        data = json.loads(cached)
        if data.get('source') == expected and (animation_family(data) != RHYTHM_SOURCE or has_rhythm_reference(data)):
            return data, Path(remembered) if remembered else None
    candidates = [source_json] if source_json else [remembered, SOURCE_JSON]
    if expected and not source_json:
        candidates.append(str(project/'AnimationLabExports'/(Path(expected).stem+'.json')))
    for value in candidates:
        if not value or not Path(value).is_file():
            continue
        path = Path(value)
        data = json.loads(path.read_text(encoding='utf-8'))
        if data.get('format') != 'littoral-bone-poses' or data.get('version') != 1:
            raise ValueError('Choose the ORIGINAL Unity bone-pose JSON, not edited directions JSON.')
        if expected and data.get('source') != expected:
            raise ValueError('Wrong source JSON for this Action: '+str(path))
        reference = {key: data[key] for key in ('format', 'version', 'source', 'clip', 'duration', 'bones')}
        reference['loop'] = data.get('loop', True)
        reference['familySource'] = animation_family(data)
        if reference['familySource'] == RHYTHM_SOURCE:
            if not has_rhythm_reference(data):
                if source_json:
                    raise ValueError('Re-export Rhythm from Unity once to capture its neutral hip height.')
                continue
            reference['rhythm'] = data.get('rhythm')
        if action is not None:
            action['unity_source'] = reference['source']
            action['unity_source_json'] = str(path.resolve())
            action[RIG_REFERENCE_KEY] = json.dumps(reference, separators=(',', ':'))
        return reference, path.resolve()
    raise FileNotFoundError('Unity rig reference is missing. Choose the original Unity JSON once.')


def export_directions(filepath, rig=None, source_json=None, retime_to_source=False):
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
    reference, source_path = resolve_reference(source_json, action)
    if source_path is not None and Path(filepath).resolve() == source_path.resolve():
        raise ValueError('Choose another filename; preserve the original Unity JSON.')
    provenance = action.get('unity_source', '')
    if provenance and provenance != reference.get('source'):
        raise ValueError('Wrong source JSON: this Action belongs to ' + provenance)
    family = animation_family(reference)
    full_pose = family in FULL_POSE_SOURCES
    rhythm = reference.get('rhythm') if family == RHYTHM_SOURCE else None
    if not retime_to_source and not full_pose and abs((float(action.frame_range[1])-float(action.frame_range[0])) /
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
    if rhythm:
        pairs.clear()
    action = rig.animation_data.action
    start, end = map(float, action.frame_range)
    if full_pose or rhythm:
        hip_name = 'mixamorig:Hips'
        if len(names) != 65 or len(set(names)) != 65 or hip_name not in names:
            raise ValueError(reference['clip'] + ' requires the complete 65-bone Athlete rig.')
        offset = target.mean(0) - scale * (axes @ source.mean(0))
    if full_pose:
        rest_blender = [np.array(rig.data.bones[name].matrix_local.to_quaternion().to_matrix()) for name in names]
        rest_unity = []
        for bone in reference['bones']:
            q = bone['rest']['rotation']
            rest_unity.append(np.array(Quaternion((q['w'], q['x'], q['y'], q['z'])).to_matrix()))
    scene = bpy.context.scene
    fps = scene.render.fps/scene.render.fps_base
    action_duration = (end-start)/fps
    duration = float(reference['duration']) if retime_to_source else action_duration
    if duration <= 0 or action_duration <= 0:
        raise ValueError('Action has no animation interval.')
    frames = []
    old_frame, old_subframe = scene.frame_current, scene.frame_subframe
    try:
        for i in range(math.ceil(duration*60-0.0001)+1):
            time = min(i/60, duration)
            frame = start+(time/duration)*action_duration*fps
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
            if rhythm:
                hips = axes.T @ (np.array(evaluated.pose.bones[hip_name].head) - offset) / scale
                result['focus'] = [(hips[1] - rhythm['neutralHipsY']) / rhythm['metersPerFocus']]
            if full_pose:
                result['hips'] = (axes.T @ (np.array(evaluated.pose.bones[hip_name].head) - offset) / scale).tolist()
                rotations = []
                for name, blender_rest, unity_rest in zip(names, rest_blender, rest_unity):
                    pose = np.array(evaluated.pose.bones[name].matrix.to_quaternion().to_matrix())
                    delta = axes.T @ (pose @ blender_rest.T) @ axes
                    q = Matrix((delta @ unity_rest).tolist()).to_quaternion()
                    rotations.append(dict(x=q.x, y=q.y, z=q.z, w=q.w))
                result['rotations'] = rotations
            frames.append(result)
    finally:
        scene.frame_set(old_frame, subframe=old_subframe)
    output = {'format': 'littoral-athlete-directions', 'version': 1,
              'clip': reference['clip'], 'sourceAsset': reference['source'],
              'blenderAction': action.name, 'frameRate': 60, 'duration': duration,
              'loop': bool(action.get('unity_loop', reference.get('loop', True))),
              'fields': ['focus'] if rhythm else list(pairs), 'frames': frames,
              'limitations': 'Directions only. Does not preserve bone twist, wrist/finger animation, gaze, root translation or pelvis offsets. Other source clip fields must be retained by the Unity importer.'}
    if rhythm:
        output['limitations'] = 'Rhythm applies only the vertical hip offset from Blender.'
    elif full_pose:
        output['version'] = 2
        output['bones'] = names
        output.pop('limitations')
    Path(filepath).write_text(json.dumps(output, ensure_ascii=False, indent=2, allow_nan=False), encoding='utf-8')
    print('Exported', len(frames), 'samples to', filepath)
    return output


class EXPORT_OT_littoral_directions(bpy.types.Operator, ExportHelper):
    bl_idname = 'export_anim.littoral_directions'
    bl_label = 'Lưu JSON animation (.json)'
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
        try:
            reference, source = resolve_reference(action=obj.animation_data.action)
        except FileNotFoundError:
            # The original JSON is only needed for an Action without a known reference.
            self.filepath = str(Path(bpy.path.abspath('//')) / 'Chon_JSON_goc_Unity.json')
            return ImportHelper.invoke(self, context, event)
        except (ValueError, KeyError) as error:
            self.report({'ERROR'}, str(error))
            return {'CANCELLED'}
        return self.choose_output(reference, source)

    def execute(self, context):
        try:
            rig = bpy.data.objects.get(self.rig_name)
            action = rig.animation_data.action if rig and rig.animation_data else None
            if action is None or action.name != self.action_name:
                raise ValueError('Active Action changed. Run export again for the desired animation.')
            reference, source = resolve_reference(self.filepath, action)
            return self.choose_output(reference, source)
        except Exception as error:
            self.report({'ERROR'}, str(error))
            return {'CANCELLED'}

    def choose_output(self, reference, source):
        folder = source.parent if source and source.parent.is_dir() else Path(bpy.path.abspath('//'))
        filepath = str(folder / (reference['clip'] + '_Edited.json'))
        rig_name, action_name = self.rig_name, self.action_name

        def open_save_dialog():
            bpy.ops.export_anim.littoral_directions(
                'INVOKE_DEFAULT', filepath=filepath, rig_name=rig_name, action_name=action_name)
            return None

        bpy.app.timers.register(open_save_dialog, first_interval=0.1)
        return {'FINISHED'}


if __name__ == '__main__':
    for cls in (EXPORT_OT_littoral_directions, IMPORT_OT_littoral_source_json):
        old = getattr(bpy.types, cls.__name__, None)
        if old:
            bpy.utils.unregister_class(old)
        bpy.utils.register_class(cls)
    bpy.ops.import_anim.littoral_export_reference('INVOKE_DEFAULT')
