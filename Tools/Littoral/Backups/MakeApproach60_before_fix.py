"""Blender 5.x / original Mixamo Athlete rig: four-step volleyball approach.
Select the Armature (or its mesh), then Run Script. Creates a new Action;
never saves the .blend or overwrites existing Actions / Unity assets.
Default duration matches Approach.json so ExportAnimationToUnity.py accepts it.
"""
import bpy
import json
import math
from pathlib import Path
from mathutils import Quaternion, Vector

JSON_PATH = Path('/Users/cps/Downloads/Approach.json')
FPS = 60
DURATION_SECONDS = None  # None = source duration (~0.53 s). 1.5 = slower preview.
ROOT_MOTION = False     # Unity owns movement; True shows forward travel in Blender.
STRIDE_SCALE = 0.80     # Reduce if the original rig has unusually short legs.


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t*t*t*(t*(t*6.0-15.0)+10.0)


def make_approach():
    source = json.loads(JSON_PATH.read_text(encoding='utf-8'))
    if source.get('format') != 'littoral-bone-poses' or source.get('clip') != 'Approach':
        raise ValueError('JSON_PATH must point to the original Unity Approach.json.')
    obj = bpy.context.object
    rig = obj if obj and obj.type == 'ARMATURE' else obj.find_armature() if obj and obj.type == 'MESH' else None
    if rig is None:
        rigs = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
        if len(rigs) != 1:
            raise ValueError('Select the original Athlete armature or its mesh.')
        rig = rigs[0]
    if rig.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    names = [r['name'] for r in source['bones']]
    if any(n not in rig.pose.bones for n in names):
        raise ValueError('Wrong skeleton: use Athlete.fbx with Automatic Bone Orientation OFF.')
    if any(rig.pose.bones[n].constraints for n in names):
        raise ValueError('Use the original rig without pose constraints.')
    rig.animation_data_create()
    if any(not t.mute for t in rig.animation_data.nla_tracks):
        raise ValueError('Mute NLA tracks before creating an isolated Action.')
    if any(d.data_path.startswith('pose.bones[') for d in rig.animation_data.drivers):
        raise ValueError('Disable pose drivers before running on the original rig.')
    duration = float(source['duration'] if DURATION_SECONDS is None else DURATION_SECONDS)
    if not math.isfinite(duration) or duration <= 0:
        raise ValueError('Duration must be positive.')
    def pb(n): return rig.pose.bones['mixamorig:'+n]
    def rest(n): return rig.data.bones['mixamorig:'+n]
    up = (rest('Head').head_local-rest('Hips').head_local).normalized()
    right = rest('RightUpLeg').head_local-rest('LeftUpLeg').head_local
    right = (right-up*right.dot(up)).normalized()
    forward = (rest('LeftToeBase').head_local-rest('LeftFoot').head_local +
               rest('RightToeBase').head_local-rest('RightFoot').head_local)
    forward = (forward-up*forward.dot(up)-right*forward.dot(right)).normalized()
    if forward.length < .9:
        raise ValueError('Cannot infer forward from the original feet.')
    height = max(b.head_local.dot(up) for b in rig.data.bones)-min(b.head_local.dot(up) for b in rig.data.bones)
    distance = height*STRIDE_SCALE
    start_feet = {side: rest(side+'Foot').head_local.copy() for side in ('Left','Right')}
    # Four contacts: right, left, long right penultimate, short left closing step.
    steps = {'Right':[(.02,.22,.27),(.50,.78,1.02)],
             'Left':[(.24,.48,.53),(.79,.94,1.08)]}
    def foot(side,u):
        previous = 0.0
        for begin,end,landing in steps[side]:
            if u < begin:
                return start_feet[side]+forward*(previous*distance)
            if u <= end:
                phase = (u-begin)/(end-begin)
                progress = previous+(landing-previous)*smooth(phase)
                lift = height*(.085 if end<.7 else .065)*math.sin(math.pi*phase)**2
                return start_feet[side]+forward*(progress*distance)+up*lift
            previous = landing
        return start_feet[side]+forward*(previous*distance)
    def place(n,delta,translation=None):
        b=pb(n)
        m=(delta.to_matrix()@rest(n).matrix_local.to_3x3()).to_4x4()
        m.translation=b.head.copy() if translation is None else translation
        b.rotation_mode='QUATERNION'
        b.matrix=m
        bpy.context.view_layer.update()
    def aim(n,child,direction):
        axis=(rest(child).head_local-rest(n).head_local).normalized()
        q=axis.rotation_difference(direction.normalized())
        place(n,q)
        return q
    action=bpy.data.actions.new('Approach_FourStep_60fps')
    action.use_fake_user=True
    rig.animation_data.action=action
    action['unity_source']=source['source']
    action['unity_source_json']=str(JSON_PATH.resolve())
    action['unity_loop']=False
    action['approach_root_motion']=ROOT_MOTION
    action['approach_duration']=duration
    scene=bpy.context.scene
    scene.render.fps=FPS
    scene.render.fps_base=1.0
    # Last key can be fractional: preserves the original 0.52999997 s duration.
    end_frame=1.0+duration*FPS
    frames=[float(f) for f in range(1,math.ceil(end_frame))]+[end_frame]
    previous_q={}
    max_ankle_error=0.0
    for frame in frames:
        scene.frame_set(int(frame),subframe=frame%1)
        for n in names:
            b=rig.pose.bones[n]
            b.location=(0,0,0);b.rotation_mode='QUATERNION'
            b.rotation_quaternion=(1,0,0,0);b.scale=(1,1,1)
        bpy.context.view_layer.update()
        u=(frame-1)/(duration*FPS)
        targets={side:foot(side,u) for side in ('Left','Right')}
        travel=sum((targets[s]-start_feet[s]).dot(forward) for s in targets)*.5
        root_shift=Vector() if ROOT_MOTION else -forward*travel
        drop=height*(.035+.055*smooth((u-.64)/.30))
        bob=height*.008*math.sin(4*math.pi*u)*(1-smooth((u-.78)/.22))
        pelvis=rest('Hips').head_local+forward*travel+root_shift-up*drop+up*bob
        place('Hips',Quaternion(),pelvis)
        lean=math.radians(8+9*smooth(u/.65)-7*smooth((u-.78)/.22))
        aim('Spine','Neck',up*math.cos(lean)+forward*math.sin(lean))
        place('Neck',Quaternion());place('Head',Quaternion())
        for side,sign in (('Left',-1),('Right',1)):
            a=pb(side+'UpLeg').head.copy()
            target=targets[side]+root_shift
            upper=rest(side+'Leg').head_local-rest(side+'UpLeg').head_local
            lower=rest(side+'Foot').head_local-rest(side+'Leg').head_local
            l1,l2=upper.length,lower.length
            delta=target-a
            length=delta.length
            if not abs(l1-l2)+1e-6 < length < l1+l2-1e-6:
                raise ValueError(f'{side} leg unreachable at frame {frame:.2f}; reduce STRIDE_SCALE.')
            axis=delta.normalized()
            pole=forward+right*(sign*.08)
            pole=(pole-axis*pole.dot(axis)).normalized()
            along=(l1*l1-l2*l2+length*length)/(2*length)
            knee=a+axis*along+pole*math.sqrt(max(0,l1*l1-along*along))
            place(side+'UpLeg',upper.normalized().rotation_difference((knee-a).normalized()))
            place(side+'Leg',lower.normalized().rotation_difference((target-knee).normalized()))
            # Rotate the foot without changing its local location or stretching bones.
            place(side+'Foot',Quaternion())
            max_ankle_error=max(max_ankle_error,(pb(side+'Foot').head-target).length/height)
            # Opposite arm swing, both arms back for plant, forward/up before takeoff.
            cycle=math.sin(4*math.pi*u)*(-sign)
            swing=.48*cycle
            backswing=smooth((u-.49)/.22)
            upswing=smooth((u-.84)/.16)
            swing=swing*(1-backswing)-.72*backswing+1.12*upswing
            arm=(-up+right*(sign*.17)+forward*swing).normalized()
            elbow=math.radians(42-20*backswing+12*upswing)
            lower_arm=(arm*math.cos(elbow)+forward*math.sin(elbow)).normalized()
            q=aim(side+'Arm',side+'ForeArm',arm)
            fore=rest(side+'Hand').head_local-rest(side+'ForeArm').head_local
            q2=(q@fore.normalized()).rotation_difference(lower_arm)@q
            place(side+'ForeArm',q2)
            place(side+'Hand',q2)
        for n in names:
            b=rig.pose.bones[n]
            q=b.rotation_quaternion.copy()
            if n in previous_q and q.dot(previous_q[n])<0:
                q.negate();b.rotation_quaternion=q
            previous_q[n]=q.copy()
            for channel in ('location','rotation_quaternion','scale'):
                b.keyframe_insert(data_path=channel,frame=frame,group=n)
    for layer in action.layers:
        for strip in layer.strips:
            if strip.type=='KEYFRAME':
                bag=strip.channelbag(rig.animation_data.action_slot)
                if bag:
                    for curve in bag.fcurves:
                        for key in curve.keyframe_points:key.interpolation='LINEAR'
    scene.frame_start=1
    scene.frame_end=math.ceil(end_frame)
    scene.frame_set(1)
    if max_ankle_error>.001:
        raise RuntimeError(f'Rig solve error: {max_ankle_error:.5f} skeleton heights.')
    print(f'CREATED {action.name}: {len(frames)} samples, {duration:.6f}s, {FPS}fps; max ankle error={max_ankle_error:.8f}')
    return rig,action


if __name__=='__main__':
    make_approach()
