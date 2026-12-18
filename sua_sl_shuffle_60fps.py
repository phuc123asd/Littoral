"""Chạy trong Blender > Scripting > New > dán mã > Run Script.

Mở file có action `sl` trước. Script tạo action mới, không ghi đè `sl`.
Sau khi xem thử, dùng File > Save As để lưu một bản .blend mới.
"""

import bpy
import math
from mathutils import Vector, Matrix

scene = bpy.context.scene
source = bpy.data.actions.get('sl')
if source is None:
    raise RuntimeError('Không tìm thấy action sl. Hãy mở đúng file .blend đã lưu.')
rig = next((obj for obj in bpy.data.objects
            if obj.type == 'ARMATURE' and obj.animation_data
            and obj.animation_data.action == source), None)
if rig is None:
    rig = bpy.data.objects.get('Armature.001')
if rig is None or rig.type != 'ARMATURE':
    raise RuntimeError('Không tìm thấy Armature.001 để sửa action sl.')

# Chạy được cả khi Blender đang ở Pose Mode và lần chạy trước để lại action trống.
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.objects.active = rig
old = bpy.data.actions.get('sl_shuffle_left_60fps')
if old:
    count = sum(len(strip.channelbag(slot).fcurves)
                for slot in old.slots for layer in old.layers for strip in layer.strips
                if strip.channelbag(slot))
    if count:
        raise RuntimeError('Action mới đã có keyframe. Mở Action Editor để xem; không chạy lại script.')
    rig.animation_data.action = source
    bpy.data.actions.remove(old)
else:
    rig.animation_data.action = source
scene.frame_set(1)
bpy.context.view_layer.update()
bone_names = [p.name for p in rig.pose.bones]
base = {p.name: (p.location.copy(), p.rotation_quaternion.copy(), p.scale.copy()) for p in rig.pose.bones}
leg_names = [('r_upleg_JNT','r_leg_JNT','r_foot_JNT'), ('l_upleg_JNT','l_leg_JNT','l_foot_JNT')]
base_world = {}
for thigh, shin, foot in leg_names:
    base_world[foot] = (rig.matrix_world @ rig.pose.bones[foot].matrix).translation.copy()
    base_world[shin] = (rig.matrix_world @ rig.pose.bones[shin].matrix).translation.copy()
    base_world[thigh] = (rig.matrix_world @ rig.pose.bones[thigh].matrix).translation.copy()
    base_world[foot+'_rotation'] = rig.pose.bones[foot].matrix.to_3x3().copy()
    base_world[thigh+'_length'] = (base_world[shin]-base_world[thigh]).length
    base_world[shin+'_length'] = (base_world[foot]-base_world[shin]).length

rig.animation_data.action = None
new_action = bpy.data.actions.new('sl_shuffle_left_60fps')
rig.animation_data.action = new_action

def ease(a,b,t):
    u = max(0., min(1., (t-a)/(b-a)))
    return u*u*(3-2*u)

def point(name):
    return (rig.matrix_world @ rig.pose.bones[name].matrix).translation.copy()

def rotate_bone_to_child(parent_name, child_name, target):
    p, c = rig.pose.bones[parent_name], rig.pose.bones[child_name]
    start = p.head.copy()
    current = c.head-start
    wanted = rig.matrix_world.inverted() @ target - start
    if current.length < 0.001 or wanted.length < 0.001: return
    rot = current.rotation_difference(wanted)
    m = p.matrix.copy()
    position = m.translation.copy()
    m.translation = Vector((0,0,0))
    m = rot.to_matrix().to_4x4() @ m
    m.translation = position
    p.matrix = m
    bpy.context.view_layer.update()

def solve_knee(hip, foot, original_knee, upper_length, lower_length):
    axis = foot-hip
    d = axis.length
    if d > upper_length+lower_length-0.004:
        # Safety clamp when the stance is temporarily close to full extension.
        foot = hip + axis.normalized()*(upper_length+lower_length-0.004)
        axis = foot-hip
        d = axis.length
    direction = axis.normalized()
    along = (upper_length**2-lower_length**2+d*d)/(2*d)
    height = math.sqrt(max(0.,upper_length**2-along**2))
    preference = original_knee - (hip + direction*(original_knee-hip).dot(direction))
    if preference.length < 0.001: preference = Vector((0,-1,0))
    return hip+direction*along+preference.normalized()*height

inv3 = rig.matrix_world.inverted().to_3x3()
for frame in range(1,67):
    scene.frame_set(frame)
    t = (frame-1)/65
    for name in bone_names:
        p = rig.pose.bones[name]
        loc, quat, scale = base[name]
        p.location, p.rotation_quaternion, p.scale = loc.copy(), quat.copy(), scale.copy()
    bpy.context.view_layer.update()

    # The character faces the viewer: its anatomical left is world +X.
    # The left leg leads, followed by the right, without crossing.
    travel = .55*ease(.06,.90,t)
    h = rig.pose.bones['hips_JNT']
    h.location += inv3 @ Vector((travel,0,-.025*math.sin(math.pi*t)**2))
    bpy.context.view_layer.update()

    for thigh, shin, foot in leg_names:
        lead = thigh.startswith('l_')
        start_t, end_t = (.09,.57) if lead else (.37,.88)
        progress = ease(start_t,end_t,t)
        lift = .036*math.sin(math.pi*progress) if 0<progress<1 else 0
        target = base_world[foot] + Vector((.55*progress,0,lift))
        hip = point(thigh)
        knee = solve_knee(hip,target,base_world[shin],base_world[thigh+'_length'],base_world[shin+'_length'])
        rotate_bone_to_child(thigh,shin,knee)
        rotate_bone_to_child(shin,foot,target)
        p=rig.pose.bones[foot]
        m=p.matrix.copy()
        pos=m.translation.copy()
        m=base_world[foot+'_rotation'].to_4x4()
        m.translation=pos
        p.matrix=m
        bpy.context.view_layer.update()

    for name in bone_names:
        p=rig.pose.bones[name]
        for channel in ('location','rotation_quaternion','scale'):
            p.keyframe_insert(data_path=channel,frame=frame,group=name)

scene.render.fps = 60
scene.render.fps_base = 1.0
scene.frame_start = 1
scene.frame_end = 66
scene.frame_set(1)
slot = rig.animation_data.action_slot
bag = next((strip.channelbag(slot) for layer in new_action.layers
            for strip in layer.strips if strip.channelbag(slot)), None)
if bag is None or not bag.fcurves or tuple(new_action.frame_range) != (1.0, 66.0):
    raise RuntimeError('Chưa ghi đủ keyframe; hãy xem lỗi trong Blender Console.')
print('ĐÃ TẠO',new_action.name,tuple(new_action.frame_range),scene.render.fps, 'fps')
for frame in [1,14,27,40,53,66]:
    scene.frame_set(frame)
    print('KIỂM TRA',frame,[(n,tuple(round(x,3) for x in point(n))) for n in ('hips_JNT','r_foot_JNT','l_foot_JNT')])
print('Nhấn Space để xem, rồi File > Save As để lưu bản mới.')
