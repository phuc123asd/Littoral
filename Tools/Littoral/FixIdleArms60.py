"""Create a separate 60 fps Idle with relaxed arms on the Littoral Mixamo rig.
Run in Blender Text Editor. Select the armature OR its mesh. JSON_PATH may be
changed; the original Action and source JSON are never overwritten.
"""
import bpy
import math
import runpy
from pathlib import Path
from mathutils import Vector, Quaternion

JSON_PATH = '/Users/cps/Documents/unity/My project/AnimationLabExports/Idle.json'
IMPORT_SCRIPT = str(Path(__file__).with_name('ImportUnityAnimation.py')) if '__file__' in globals() and Path(__file__).is_file() else '/Users/cps/Documents/unity/My project/Tools/Littoral/ImportUnityAnimation.py'
UPPER_ARM_OUT_DEGREES = 7.0
ELBOW_BEND_DEGREES = 12.0
FOREARM_ROLL_DEGREES = 65.0
BREATH_SWING_DEGREES = 0.7


def find_rig():
    obj = bpy.context.object
    if obj and obj.type == 'ARMATURE':
        return obj
    if obj and obj.type == 'MESH':
        rig = obj.find_armature()
        if rig:
            return rig
    rigs = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
    if len(rigs) == 1:
        return rigs[0]
    raise ValueError('Select the Athlete armature or its skinned mesh.')


def make_idle():
    rig = find_rig()
    if rig.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    names = ['Hips', 'Head', 'LeftArm', 'LeftForeArm', 'LeftHand',
             'RightArm', 'RightForeArm', 'RightHand']
    for name in names:
        bone = rig.pose.bones.get('mixamorig:' + name)
        if bone is None:
            raise ValueError('Wrong rig: missing mixamorig:' + name)
        if bone.constraints:
            raise ValueError('Use the original FBX rig without constraints: ' + name)
    module = runpy.run_path(IMPORT_SCRIPT, run_name='littoral_import')
    action = module['import_animation'](JSON_PATH, rig)
    action.name = 'Idle_RelaxedArms_60fps'
    scene = bpy.context.scene
    def rest(name):
        return rig.data.bones['mixamorig:' + name]
    up = (rest('Head').head_local-rest('Hips').head_local).normalized()
    right = (rest('RightArm').head_local-rest('LeftArm').head_local)
    right = (right-up*right.dot(up)).normalized()
    forward = up.cross(right).normalized()
    previous = {}
    max_bend = 0.0
    for frame in range(scene.frame_start, scene.frame_end + 1):
        scene.frame_set(frame)
        phase = 2*math.pi*(frame-scene.frame_start)/max(1, scene.frame_end-scene.frame_start)
        for side, sign in [('Left', -1), ('Right', 1)]:
            upper = rig.pose.bones['mixamorig:' + side + 'Arm']
            fore = rig.pose.bones['mixamorig:' + side + 'ForeArm']
            hand = rig.pose.bones['mixamorig:' + side + 'Hand']
            outward = right*sign
            swing = math.radians(BREATH_SWING_DEGREES)*math.sin(phase)
            spread = math.radians(UPPER_ARM_OUT_DEGREES)
            bend = math.radians(ELBOW_BEND_DEGREES)
            upper_dir = (-up*math.cos(spread) + outward*math.sin(spread) + forward*swing).normalized()
            # A small positive forward bend, never reverse/hyperextended elbows.
            fore_dir = (upper_dir*math.cos(bend) + forward*math.sin(bend)).normalized()
            upper_rest = rest(side+'Arm')
            fore_rest = rest(side+'ForeArm')
            hand_rest = rest(side+'Hand')
            rest_upper_dir = (fore_rest.head_local-upper_rest.head_local).normalized()
            rest_fore_dir = (hand_rest.head_local-fore_rest.head_local).normalized()
            upper_delta = rest_upper_dir.rotation_difference(upper_dir)
            # Carry upper-arm twist into forearm; only bend the elbow afterwards.
            fore_delta = (upper_delta @ rest_fore_dir).rotation_difference(fore_dir) @ upper_delta
            # Turn palms toward thighs through forearm roll, keeping wrists straight.
            roll = math.radians(FOREARM_ROLL_DEGREES) * (1 if side == 'Left' else -1)
            fore_delta = Quaternion(fore_dir, roll) @ fore_delta
            for bone, delta in [(upper, upper_delta), (fore, fore_delta), (hand, fore_delta)]:
                bpy.context.view_layer.update()
                matrix = (delta.to_matrix() @ bone.bone.matrix_local.to_3x3()).to_4x4()
                matrix.translation = bone.head.copy()
                bone.rotation_mode = 'QUATERNION'
                bone.matrix = matrix
                bpy.context.view_layer.update()
                q = bone.rotation_quaternion.copy()
                if bone.name in previous and q.dot(previous[bone.name]) < 0:
                    q.negate()
                    bone.rotation_quaternion = q
                previous[bone.name] = q.copy()
                for channel in ('location', 'rotation_quaternion', 'scale'):
                    bone.keyframe_insert(data_path=channel, frame=frame, group=bone.name)
            max_bend = max(max_bend, math.degrees(upper_dir.angle(fore_dir)))
    # Dense samples should interpolate without overshooting.
    for layer in action.layers:
        for strip in layer.strips:
            if strip.type == 'KEYFRAME':
                bag = strip.channelbag(rig.animation_data.action_slot)
                if bag:
                    for curve in bag.fcurves:
                        for key in curve.keyframe_points:
                            key.interpolation = 'LINEAR'
    scene.render.fps = 60
    scene.render.fps_base = 1.0
    scene.frame_set(scene.frame_start)
    action['arm_correction'] = 'Relaxed upper arms, forward elbow bend, wrist follows forearm; source body motion retained.'
    print('Created', action.name, 'at 60 fps; maximum elbow bend:', round(max_bend, 2))
    return rig, action


if __name__ == '__main__':
    make_idle()
