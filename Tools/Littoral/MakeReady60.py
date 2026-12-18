"""Create a volleyball Ready Action from the exported Unity Ready.json.
Run on the original Athlete rig (or select its mesh). Original Actions remain.
The JSON is stored in the project to avoid depending on Downloads.
"""
import bpy
import math
import runpy
from pathlib import Path
from mathutils import Vector, Quaternion

PROJECT = Path('/Users/cps/Documents/unity/My project')
JSON_PATH = PROJECT / 'AnimationLabExports/Ready.json'
STANCE_WIDTH = 1.45  # Ankle separation / shoulder separation.
HIP_DROP = 0.055     # Fraction of rest skeleton height.
BODY_BOB_AMPLITUDE = 0.01  # +/- 1% of skeleton height; one smooth cycle.
BODY_LEAN_DEGREES = 9.0
ELBOW_BEND_DEGREES = 28.0


def make_ready():
    obj = bpy.context.object
    rig = obj if obj and obj.type == 'ARMATURE' else obj.find_armature() if obj and obj.type == 'MESH' else None
    if rig is None:
        rigs = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
        if len(rigs) != 1:
            raise ValueError('Select the Athlete armature or its mesh.')
        rig = rigs[0]
    if rig.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    importer = runpy.run_path(str(PROJECT/'Tools/Littoral/ImportUnityAnimation.py'), run_name='ready_import')
    action = importer['import_animation'](str(JSON_PATH), rig)
    action.name = 'Ready_Volleyball_60fps'
    def bone(n):return rig.pose.bones['mixamorig:'+n]
    def rest(n):return rig.data.bones['mixamorig:'+n]
    names = ['Hips','Spine','Neck','Head']
    for side in ['Left','Right']:
        names += [side+n for n in ['Arm','ForeArm','Hand','UpLeg','Leg','Foot']]
    for n in names:
        if bone(n).constraints:
            raise ValueError('Remove/mute constraints on original rig: '+n)
    up = (rest('Head').head_local-rest('Hips').head_local).normalized()
    right = rest('RightArm').head_local-rest('LeftArm').head_local
    width = right.length
    right = (right-up*right.dot(up)).normalized()
    forward = up.cross(right).normalized()
    height = max(b.head_local.dot(up) for b in rig.data.bones)-min(b.head_local.dot(up) for b in rig.data.bones)
    feet = {}
    center = (rest('LeftFoot').head_local+rest('RightFoot').head_local)*.5
    for side, sign in [('Left',-1),('Right',1)]:
        feet[side] = center+right*(sign*width*STANCE_WIDTH*.5)
        feet[side] += up*((rest(side+'Foot').head_local-center).dot(up))
    previous = {}
    def place(n, delta, translation=None):
        b = bone(n)
        bpy.context.view_layer.update()
        m = (delta.to_matrix()@rest(n).matrix_local.to_3x3()).to_4x4()
        m.translation = b.head.copy() if translation is None else translation
        b.rotation_mode = 'QUATERNION'
        b.matrix = m
        bpy.context.view_layer.update()
    scene = bpy.context.scene
    for frame in range(scene.frame_start, scene.frame_end+1):
        scene.frame_set(frame)
        phase = (frame-1)/max(1, scene.frame_end-1)*2*math.pi
        breath = math.sin(phase)*height*BODY_BOB_AMPLITUDE
        hips = bone('Hips')
        m = hips.matrix.copy()
        m.translation = rest('Hips').head_local-up*(height*HIP_DROP-breath)-forward*(height*.018)
        hips.matrix = m
        bpy.context.view_layer.update()
        lean = math.radians(BODY_LEAN_DEGREES)+math.sin(phase)*math.radians(.4)
        rest_torso = (rest('Neck').head_local-rest('Spine').head_local).normalized()
        torso_dir = (up*math.cos(lean)+forward*math.sin(lean)).normalized()
        place('Spine',rest_torso.rotation_difference(torso_dir))
        # Keep the gaze level instead of inheriting the source head tilt.
        place('Neck',Quaternion())
        place('Head',Quaternion())
        for side, sign in [('Left',-1),('Right',1)]:
            # Analytic two-bone solve: fixed ankle target, forward knee pole.
            a = bone(side+'UpLeg').head.copy()
            target = feet[side]
            upper_rest = rest(side+'Leg').head_local-rest(side+'UpLeg').head_local
            lower_rest = rest(side+'Foot').head_local-rest(side+'Leg').head_local
            l1, l2 = upper_rest.length, lower_rest.length
            diff = target-a
            distance = diff.length
            if not abs(l1-l2)+1e-6 < distance < l1+l2-1e-6:
                raise ValueError('Leg target unreachable: reduce STANCE_WIDTH or adjust HIP_DROP.')
            axis = diff.normalized()
            pole = forward+right*(sign*.12)
            pole = (pole-axis*pole.dot(axis)).normalized()
            along = (l1*l1-l2*l2+distance*distance)/(2*distance)
            knee = a+axis*along+pole*math.sqrt(max(0,l1*l1-along*along))
            place(side+'UpLeg',upper_rest.normalized().rotation_difference((knee-a).normalized()))
            place(side+'Leg',lower_rest.normalized().rotation_difference((target-knee).normalized()))
            # Original foot orientation; no sliding ankle targets.
            place(side+'Foot',Quaternion(),target)
            outward = right*sign
            upper_dir = (-up+outward*.28+forward*.16).normalized()
            lower_dir = (upper_dir*math.cos(math.radians(ELBOW_BEND_DEGREES))+forward*math.sin(math.radians(ELBOW_BEND_DEGREES))).normalized()
            arm_rest = rest(side+'ForeArm').head_local-rest(side+'Arm').head_local
            fore_rest = rest(side+'Hand').head_local-rest(side+'ForeArm').head_local
            q = arm_rest.normalized().rotation_difference(upper_dir)
            lower_q = (q@fore_rest.normalized()).rotation_difference(lower_dir)@q
            lower_q = Quaternion(lower_dir,math.radians(55)*(1 if side=='Left' else -1))@lower_q
            place(side+'Arm',q)
            place(side+'ForeArm',lower_q)
            place(side+'Hand',lower_q)
        for n in names:
            b = bone(n)
            b.rotation_mode = 'QUATERNION'
            q = b.rotation_quaternion.copy()
            if n in previous and q.dot(previous[n])<0:
                q.negate();b.rotation_quaternion=q
            previous[n]=q.copy()
            for channel in ['location','rotation_quaternion','scale']:
                b.keyframe_insert(data_path=channel,frame=frame,group=b.name)
    for layer in action.layers:
        for strip in layer.strips:
            if strip.type=='KEYFRAME':
                bag=strip.channelbag(rig.animation_data.action_slot)
                if bag:
                    for c in bag.fcurves:
                        for k in c.keyframe_points:k.interpolation='LINEAR'
    scene.render.fps=60;scene.render.fps_base=1
    scene.frame_set(1)
    print('Created',action.name,'frames',scene.frame_start,scene.frame_end)
    return rig,action


if __name__=='__main__':
    make_ready()
