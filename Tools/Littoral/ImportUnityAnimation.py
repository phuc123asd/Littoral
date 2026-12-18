"""Blender: import Athlete.fbx with Automatic Bone Orientation OFF, select its
armature, set JSON_PATH below and Run Script. Or headless:
blender --background --python Tools/Littoral/ImportUnityAnimation.py -- poses.json Athlete.fbx output.blend
Creates a NEW action. Never overwrites the FBX or an existing action.
"""
import json
import sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

JSON_PATH = ""  # Paste the exported JSON's absolute path here.


def position(p):
    return np.array([p['x'], p['y'], p['z']], dtype=float)


def rotation(q):
    return np.array(Quaternion((q['w'], q['x'], q['y'], q['z'])).to_matrix())


def import_animation(json_path, rig=None):
    data = json.loads(Path(json_path).read_text(encoding='utf-8'))
    if data.get('format') != 'littoral-bone-poses' or data.get('version') != 1:
        raise ValueError('Unsupported JSON format/version.')
    rig = rig or bpy.context.object
    if rig is None or rig.type != 'ARMATURE':
        raise ValueError('Select the Athlete armature before running this script.')
    records = data['bones']
    names = [b['name'] for b in records]
    if not names or len(set(names)) != len(names) or not data['frames']:
        raise ValueError('Empty animation or duplicate bone names.')
    missing = [n for n in names if n not in rig.data.bones]
    if missing:
        raise ValueError('Wrong rig. Missing bones: ' + ', '.join(missing))
    for i, record in enumerate(records):
        parent = record['parent']
        if parent >= 0 and (rig.data.bones[names[i]].parent is None or
                            rig.data.bones[names[i]].parent.name != names[parent]):
            raise ValueError('Bone hierarchy mismatch: ' + names[i])
    if any(rig.pose.bones[n].constraints for n in names):
        raise ValueError('Import onto the original FBX rig without pose constraints.')
    for frame in data['frames']:
        if len(frame['bones']) != len(names):
            raise ValueError('Incomplete frame.')
        for pose in frame['bones']:
            values = list(pose['position'].values()) + list(pose['rotation'].values())
            if not np.isfinite(values).all():
                raise ValueError('Non-finite pose data.')

    # Fit source rest joint positions to Blender rest positions. This handles
    # handedness, imported FBX axis conversion and unit scale, without guessing
    # that a Blender bone's local axes match Unity's Transform axes.
    source = np.array([position(b['rest']['position']) for b in records])
    target = np.array([rig.data.bones[n].head_local[:] for n in names])
    src_center, dst_center = source.mean(0), target.mean(0)
    x, y = source-src_center, target-dst_center
    u, singular, vt = np.linalg.svd(x.T @ y)
    axes = vt.T @ u.T  # Allow reflection (Unity and Blender have different handedness).
    denominator = np.sum(x*x)
    if denominator < 1e-12:
        raise ValueError('Degenerate source skeleton.')
    scale = singular.sum()/denominator
    offset = dst_center-scale*(axes @ src_center)
    fitted = scale*(source @ axes.T)+offset
    error = np.max(np.linalg.norm(fitted-target, axis=1))
    extent = np.linalg.norm(np.ptp(target, axis=0))
    if error > max(extent*0.005, 1e-5):
        raise ValueError(f'Rest skeleton mismatch ({error:.6g}); use Assets/Littoral/Characters/Athlete.fbx.')

    scene = bpy.context.scene
    saved_frame = scene.frame_current
    rig.animation_data_create()
    for track in rig.animation_data.nla_tracks:
        if not track.mute:
            raise ValueError('Mute NLA tracks before importing to avoid layered animation.')
    action = bpy.data.actions.new(data['clip'] + '_UnityImport')
    rig.animation_data.action = action
    rest_rotations = [rotation(b['rest']['rotation']) for b in records]
    target_rest = [np.array(rig.data.bones[n].matrix_local.to_3x3()) for n in names]
    order = sorted(range(len(names)), key=lambda i: len(rig.data.bones[names[i]].parent_recursive))
    previous = {}
    try:
        scene.render.fps = 60
        scene.render.fps_base = 1.0
        for frame in data['frames']:
            frame_number = 1.0 + float(frame['time'])*60
            scene.frame_set(int(frame_number), subframe=frame_number % 1)
            for i in order:
                pose = frame['bones'][i]
                delta = rotation(pose['rotation']) @ rest_rotations[i].T
                desired_rotation = axes @ delta @ axes.T @ target_rest[i]
                desired_position = scale*(axes @ position(pose['position'])) + offset
                matrix = Matrix(desired_rotation.tolist()).to_4x4()
                matrix.translation = Vector(desired_position)
                bone = rig.pose.bones[names[i]]
                bone.rotation_mode = 'QUATERNION'
                bone.matrix = matrix
                bpy.context.view_layer.update()
                q = bone.rotation_quaternion.copy()
                if i in previous and q.dot(previous[i]) < 0:
                    q.negate()
                    bone.rotation_quaternion = q
                previous[i] = q.copy()
                for channel in ('location', 'rotation_quaternion', 'scale'):
                    bone.keyframe_insert(data_path=channel, frame=frame_number, group=bone.name)
        # Linear between dense samples; avoid Bezier overshoot.
        if getattr(action, 'is_action_layered', False):
            for layer in action.layers:
                for strip in layer.strips:
                    if strip.type == 'KEYFRAME':
                        bag = strip.channelbag(rig.animation_data.action_slot)
                        if bag:
                            for curve in bag.fcurves:
                                for key in curve.keyframe_points:
                                    key.interpolation = 'LINEAR'
        else:
            for curve in action.fcurves:
                for key in curve.keyframe_points:
                    key.interpolation = 'LINEAR'
        scene.frame_start = 1
        scene.frame_end = int(np.ceil(1+float(data['duration'])*60))
        action['unity_source'] = data['source']
        action['unity_source_json'] = str(Path(json_path).resolve())
        action['unity_loop'] = bool(data.get('loop', False))
        print(f'Imported {action.name}: {len(names)} bones, {len(data["frames"])} samples; rest fit error {error:.6g}')
    finally:
        scene.frame_set(saved_frame)
    return action


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if args:
        if len(args) != 3:
            raise ValueError('Expected: poses.json Athlete.fbx output.blend')
        if Path(args[2]).exists():
            raise ValueError('Output .blend already exists; choose a new filename.')
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(Path(args[1]).resolve()), automatic_bone_orientation=False, use_anim=False)
        rigs = [o for o in bpy.data.objects if o not in before and o.type == 'ARMATURE']
        if len(rigs) != 1:
            raise ValueError('Expected one imported armature.')
        import_animation(args[0], rigs[0])
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[2]).resolve()))
    elif JSON_PATH:
        import_animation(JSON_PATH)
    else:
        raise ValueError('Set JSON_PATH at the top of this script to your exported JSON file.')


if __name__ == '__main__':
    main()
