"""Blender 5.x: create a new long right step + quick left closing step for a volleyball approach Action.
Run on the original Athlete armature. No existing Actions, JSON or .blend saved over.
60 fps is the sample rate, not the duration: default 1.6 seconds / 97 samples.
Set MATCH_SOURCE_DURATION=True only for the old Unity overwrite workflow (0.53 s).
"""
import bpy
import json
import math
import numpy as np
from pathlib import Path
from mathutils import Matrix, Quaternion, Vector

JSON_PATH = Path(__file__).resolve().parents[2] / 'AnimationLabExports' / 'Approach.json'
FPS = 60
DURATION_SECONDS = 1.6
ARM_HOLD_SECONDS = 0.20
MATCH_SOURCE_DURATION = False
ROOT_MOTION = False  # False: in-place for game locomotion. True: travel in Blender.
STRIDE_SCALE = 1.0


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t*t*t*(t*(t*6-15)+10)


def track(points, t):
    """Monotone cubic Hermite: continuous pelvis speed through foot contacts."""
    x=[p[0] for p in points]; y=[p[1] for p in points]
    slopes=[(y[i+1]-y[i])/(x[i+1]-x[i]) for i in range(len(x)-1)]
    tangents=[slopes[0]]
    for i in range(1,len(x)-1):
        a,b=slopes[i-1],slopes[i]
        if a*b<=0: tangents.append(0.0)
        else:
            h0,h1=x[i]-x[i-1],x[i+1]-x[i]
            w1,w2=2*h1+h0,h1+2*h0
            tangents.append((w1+w2)/(w1/a+w2/b))
    tangents.append(slopes[-1])
    i=next((i for i in range(len(x)-1) if t<=x[i+1]),len(x)-2)
    h=x[i+1]-x[i];u=max(0,min(1,(t-x[i])/h))
    return (2*u**3-3*u*u+1)*y[i]+(u**3-2*u*u+u)*h*tangents[i]+(-2*u**3+3*u*u)*y[i+1]+(u**3-u*u)*h*tangents[i+1]


def validate_source(source, rig):
    if source.get('format')!='littoral-bone-poses' or source.get('version')!=1 or source.get('clip')!='Approach':
        raise ValueError('Select the original Approach.json exported from Unity.')
    records=source['bones']; names=[b['name'] for b in records]
    if len(names)!=len(set(names)) or not names or any(n not in rig.data.bones for n in names):
        raise ValueError('Wrong or incomplete skeleton. Use the original Athlete.fbx rig.')
    for i,r in enumerate(records):
        parent=r['parent']
        if parent>=0 and (parent>=i or not rig.data.bones[names[i]].parent or rig.data.bones[names[i]].parent.name!=names[parent]):
            raise ValueError('Bone hierarchy mismatch: '+names[i])
    frames=source['frames'];duration=float(source['duration'])
    if not frames or not math.isfinite(duration) or duration<=0:raise ValueError('Empty/invalid JSON duration.')
    times=[float(f['time']) for f in frames]
    if not all(math.isfinite(t) for t in times) or any(b<=a for a,b in zip(times,times[1:])):
        raise ValueError('JSON sample times must increase.')
    if abs(times[0])>1e-5 or abs(times[-1]-duration)>1e-4:raise ValueError('JSON sample range does not match duration.')
    for frame in frames:
        if len(frame['bones'])!=len(names):raise ValueError('JSON frame is missing bones.')
        for pose in frame['bones']:
            p=np.array([pose['position'][k] for k in 'xyz']);q=np.array([pose['rotation'][k] for k in 'xyzw'])
            if not np.isfinite(p).all() or not np.isfinite(q).all() or abs(np.linalg.norm(q)-1)>.01:
                raise ValueError('JSON contains invalid position/quaternion data.')
    src=np.array([[r['rest']['position'][k] for k in 'xyz'] for r in records])
    dst=np.array([rig.data.bones[n].head_local[:] for n in names])
    a,b=src-src.mean(0),dst-dst.mean(0)
    u,s,vt=np.linalg.svd(a.T@b);axes=vt.T@u.T
    denominator=float((a*a).sum())
    if denominator<1e-12:raise ValueError('Degenerate rest skeleton.')
    scale=float(s.sum()/denominator)
    error=np.linalg.norm(scale*a@axes.T+dst.mean(0)-dst,axis=1).max()
    if error>max(np.linalg.norm(np.ptp(dst,axis=0))*.005,1e-5):
        raise ValueError(f'Rest skeleton mismatch ({error:.6g}); do not use Automatic Bone Orientation.')
    return names,axes,scale,float(error)


def make_approach():
    source=json.loads(JSON_PATH.read_text(encoding='utf-8'))
    obj=bpy.context.object
    rig=obj if obj and obj.type=='ARMATURE' else obj.find_armature() if obj and obj.type=='MESH' else None
    if rig is None:
        candidates=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
        if len(candidates)!=1:raise ValueError('Select the original Athlete Armature or its mesh.')
        rig=candidates[0]
    if rig.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
    names,axes,unit,fit_error=validate_source(source,rig)
    if any(rig.pose.bones[n].constraints for n in names):raise ValueError('Use the original rig without pose constraints.')
    rig.animation_data_create()
    if any(not t.mute for t in rig.animation_data.nla_tracks):raise ValueError('Mute NLA tracks first.')
    if any(d.data_path.startswith('pose.bones[') for d in rig.animation_data.drivers):raise ValueError('Disable pose drivers first.')
    duration=float(source['duration'] if MATCH_SOURCE_DURATION else DURATION_SECONDS)
    if not math.isfinite(duration) or duration<=0:raise ValueError('Duration must be positive.')
    up=Vector(axes[:,1]);forward=Vector(axes[:,2]);right=Vector(axes[:,0])
    handedness=1.0 if right.cross(forward).dot(up)>0 else -1.0
    def pb(n):return rig.pose.bones['mixamorig:'+n]
    def rest(n):return rig.data.bones['mixamorig:'+n]
    def place(n,q,position=None):
        b=pb(n);m=(q.to_matrix()@rest(n).matrix_local.to_3x3()).to_4x4()
        m.translation=b.head.copy() if position is None else position
        b.rotation_mode='QUATERNION';b.matrix=m;bpy.context.view_layer.update()
    def aim(n,child,direction):
        q=(rest(child).head_local-rest(n).head_local).normalized().rotation_difference(direction.normalized())
        place(n,q);return q
    feet0={s:rest(s+'Foot').head_local.copy() for s in ('Left','Right')}
    # Metres in Unity's axes; the rest fit converts to the imported Blender units.
    foot_steps={'Right':[(.10,.60,-.12,.82)], 'Left':[(.60,.77,.08,.90)]}
    # Right makes the long step; left closes 8 cm ahead, then both feet stay down.
    def foot(s,u):
        current=-.12 if s=='Right' else .08
        for begin,end,start,finish in foot_steps[s]:
            if u<begin:break
            if u<=end:
                f=(u-begin)/(end-begin)
                z=start+(finish-start)*smooth(f)
                lift=(.09 if end<.6 else .105 if s=='Right' else .065)*math.sin(math.pi*f)**2
                return feet0[s]+forward*(z*unit*STRIDE_SCALE)+up*(lift*unit),f,True
            current=finish
        return feet0[s]+forward*(current*unit*STRIDE_SCALE),0,False
    scene=bpy.context.scene
    old_action=rig.animation_data.action;old_frame=scene.frame_current
    old_range=(scene.frame_start,scene.frame_end,scene.render.fps,scene.render.fps_base)
    saved_basis={n:rig.pose.bones[n].matrix_basis.copy() for n in names}
    saved_modes={n:rig.pose.bones[n].rotation_mode for n in names}
    action=bpy.data.actions.new('Approach_StepClose_ArmsFixed_60fps');rig.animation_data.action=action
    action.use_fake_user=True
    action['unity_source']=source['source'];action['unity_source_json']=str(JSON_PATH.resolve())
    action['unity_loop']=False;action['approach_root_motion']=ROOT_MOTION;action['approach_duration']=duration
    action['approach_version']=3;action['source_duration']=float(source['duration'])
    action['unity_duration_matches_source']=abs(duration-float(source['duration']))<.001
    end_frame=1+duration*FPS
    frames=[float(f) for f in range(1,math.ceil(end_frame))]+[end_frame]
    previous={};max_error=0;minimum_scale=1;maximum_location=0
    try:
        scene.render.fps=FPS;scene.render.fps_base=1
        for frame in frames:
            scene.frame_set(int(frame),subframe=frame%1)
            for n in names:
                b=rig.pose.bones[n];b.rotation_mode='QUATERNION';b.matrix_basis=Matrix.Identity(4)
            bpy.context.view_layer.update()
            u=(frame-1)/(duration*FPS)
            travel=track([(0,-.02),(.12,0),(.38,.18),(.60,.40),(.77,.81),(.90,.85),(1,.85)],u)*unit*STRIDE_SCALE
            shift=Vector() if ROOT_MOTION else -forward*travel
            drop=track([(0,.048),(.25,.075),(.50,.15),(.60,.20),(.77,.265),(.88,.275),(1,.205)],u)*unit
            sway=track([(0,0),(.30,-.025),(.65,-.015),(.82,.01),(1,0)],u)*unit
            pelvis=rest('Hips').head_local+forward*travel+shift-up*drop+right*sway
            yaw=math.radians(3)*math.sin(2*math.pi*u)*(1-smooth((u-.60)/.25))
            place('Hips',Quaternion(up,yaw),pelvis)
            lean=math.radians(track([(0,12),(.27,15),(.55,18),(.82,27),(1,16)],u))
            aim('Spine','Neck',up*math.cos(lean)+forward*math.sin(lean))
            place('Neck',Quaternion());place('Head',Quaternion())
            for side,sign in (('Left',-1),('Right',1)):
                target,phase,swinging=foot(side,u);target+=shift
                origin=pb(side+'UpLeg').head.copy()
                upper=rest(side+'Leg').head_local-rest(side+'UpLeg').head_local
                lower=rest(side+'Foot').head_local-rest(side+'Leg').head_local
                l1,l2=upper.length,lower.length;delta=target-origin;length=delta.length
                if not abs(l1-l2)+1e-5<length<l1+l2-1e-5:
                    raise ValueError(f'{side} leg unreachable at frame {frame:.2f}; reduce STRIDE_SCALE.')
                axis=delta.normalized();pole=forward+right*(sign*.055)
                pole=(pole-axis*pole.dot(axis)).normalized()
                along=(l1*l1-l2*l2+length*length)/(2*length)
                knee=origin+axis*along+pole*math.sqrt(max(0,l1*l1-along*along))
                place(side+'UpLeg',upper.normalized().rotation_difference((knee-origin).normalized()))
                place(side+'Leg',lower.normalized().rotation_difference((target-knee).normalized()))
                # Neutral sole at contact; small toe lift during swing, no teleporting ankle.
                tilt=math.radians(8)*math.sin(math.pi*phase)**2 if swinging else 0
                qfoot=forward.rotation_difference(forward*math.cos(tilt)+up*math.sin(tilt))
                place(side+'Foot',qfoot)
                max_error=max(max_error,(pb(side+'Foot').head-target).length/unit)
                # Same-side arm opposes leg; both arms sweep back before the long-step plant.
                foot_offset=(target-pelvis).dot(forward)/unit
                running_swing=max(-.50,min(.50,-foot_offset*1.4-.08))
                backswing=smooth((u-.48)/.22)
                hold_end=.70+min(ARM_HOLD_SECONDS/DURATION_SECONDS,.28)  # Preserve phase when retiming for Unity.
                lift=smooth((u-hold_end)/(1-hold_end))
                angle=running_swing*(1-backswing)-1.20*backswing+1.72*lift
                upper_dir=(-up*math.cos(angle)+forward*math.sin(angle)+right*(sign*.12)).normalized()
                bend=math.radians(26*(1-backswing)+4*backswing+12*lift)
                bend_axis=forward-upper_dir*forward.dot(upper_dir)
                bend_axis.normalize()
                lower_dir=(upper_dir*math.cos(bend)+bend_axis*math.sin(bend)).normalized()
                hand_rest=rest(side+'Hand')
                index_rest=rest(side+'HandIndex1').head_local-hand_rest.head_local
                pinky_rest=rest(side+'HandPinky1').head_local-hand_rest.head_local
                palm_rest=index_rest.cross(pinky_rest).normalized()*(sign*handedness)
                inward=-right*sign
                def roll_to_palm(q,axis,limit=None):
                    normal=q@palm_rest
                    a=normal-axis*normal.dot(axis)
                    b=inward-axis*inward.dot(axis)
                    if a.length<1e-6 or b.length<1e-6:return q
                    a.normalize();b.normalize()
                    roll=math.atan2(axis.dot(a.cross(b)),a.dot(b))
                    if limit is not None:roll=max(-limit,min(limit,roll))
                    return Quaternion(axis,roll)@q
                # Establish palm orientation at the shoulder for the whole chain.
                # Applying this roll only below the elbow corkscrews the mesh.
                arm_rest=(rest(side+'ForeArm').head_local-rest(side+'Arm').head_local).normalized()
                q=roll_to_palm(arm_rest.rotation_difference(upper_dir),upper_dir)
                place(side+'Arm',q)
                fore=(rest(side+'Hand').head_local-rest(side+'ForeArm').head_local).normalized()
                q2=(q@fore).rotation_difference(lower_dir)@q
                # Only a small residual pronation at the forearm; wrist follows it.
                q2=roll_to_palm(q2,lower_dir,math.radians(12))
                place(side+'ForeArm',q2);place(side+'Hand',q2)
            for n in names:
                b=rig.pose.bones[n];q=b.rotation_quaternion.copy()
                if n in previous and q.dot(previous[n])<0:q.negate();b.rotation_quaternion=q
                previous[n]=q.copy()
                # IK rotates joints; only the pelvis may translate. No bone scaling/stretching.
                if n!='mixamorig:Hips':maximum_location=max(maximum_location,b.location.length/unit)
                minimum_scale=min(minimum_scale,min(b.scale))
                for channel in ('location','rotation_quaternion','scale'):
                    b.keyframe_insert(data_path=channel,frame=frame,group=n)
        if max_error>.001 or maximum_location>.001 or minimum_scale<.999:
            raise RuntimeError(f'Invalid IK: ankle={max_error:.6g}m, joint translation={maximum_location:.6g}m, scale={minimum_scale:.6g}')
        for layer in action.layers:
            for strip in layer.strips:
                if strip.type=='KEYFRAME':
                    bag=strip.channelbag(rig.animation_data.action_slot)
                    if bag:
                        for curve in bag.fcurves:
                            for key in curve.keyframe_points:key.interpolation='LINEAR'
        scene.frame_start=1;scene.frame_end=math.ceil(end_frame);scene.frame_set(1)
        action['validation_max_ankle_error_m']=max_error
        action['validation_rest_fit_error']=fit_error
        print(f'CREATED {action.name}: {len(frames)} samples, {duration:.6f}s, {FPS}fps; ankle error {max_error:.8f}m')
        if not action['unity_duration_matches_source']:
            print('PREVIEW DURATION: old Unity exporter requires MATCH_SOURCE_DURATION=True; original JSON is unchanged.')
        return rig,action
    except Exception:
        rig.animation_data.action=old_action
        for n in names:
            rig.pose.bones[n].rotation_mode=saved_modes[n];rig.pose.bones[n].matrix_basis=saved_basis[n]
        scene.frame_start,scene.frame_end,scene.render.fps,scene.render.fps_base=old_range
        scene.frame_set(old_frame);bpy.data.actions.remove(action)
        raise


if __name__=='__main__':
    make_approach()
