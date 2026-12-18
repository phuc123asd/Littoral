"""Blender 5.3: sửa trực tiếp action sh, bước tiến dài 0.50 m / 1.5 giây.

Chạy trong Blender > Scripting > Text > Open > Run Script.
Chân trái bước lên, chân phải làm trụ; kết thúc hai chân rộng khoảng 0.40 m.
Hãy dùng File > Save As để lưu một bản .blend mới sau khi xem thử.
"""
import bpy
import math
from mathutils import Vector

scene = bpy.context.scene
action = bpy.data.actions.get('sh')
if action is None:
    raise RuntimeError('Không có action sh trong file đang mở.')
# Chạy được trên sh 10 hoặc 66 frame; vẫn giữ nguyên tên action sh.
rig = bpy.data.objects.get('Armature.003')
if rig is None or rig.type != 'ARMATURE':
    raise RuntimeError('Không tìm thấy Armature.003 trong file này.')
if rig.animation_data is None or rig.animation_data.action != action:
    raise RuntimeError('Armature.003 chưa sử dụng action sh. Chọn action sh cho rig trước.')
required = ('hips_JNT','l_upleg_JNT','l_leg_JNT','l_foot_JNT',
            'r_upleg_JNT','r_leg_JNT','r_foot_JNT')
if any(name not in rig.pose.bones for name in required):
    raise RuntimeError('Armature.003 thiếu xương cần cho chuyển động bước tiến.')
print('ĐÚNG RIG:',rig.name,'data:',rig.data.name,'xương:',len(rig.pose.bones))
slot = rig.animation_data.action_slot
curves = []
for layer in action.layers:
    for strip in layer.strips:
        bag = strip.channelbag(slot)
        if bag: curves.extend(bag.fcurves)
if not curves:
    raise RuntimeError('Action sh không có keyframe.')

scene.frame_set(1)
bpy.context.view_layer.update()
base = {p.name: (p.location.copy(), p.rotation_quaternion.copy(), p.scale.copy())
        for p in rig.pose.bones}
world = lambda name: (rig.matrix_world @ rig.pose.bones[name].matrix).translation.copy()
legs = [('l_upleg_JNT','l_leg_JNT','l_foot_JNT'),
        ('r_upleg_JNT','r_leg_JNT','r_foot_JNT')]
rest = {}
for upper, lower, foot in legs:
    rest[upper], rest[lower], rest[foot] = world(upper), world(lower), world(foot)
    rest[upper+'_len'] = (rest[lower]-rest[upper]).length
    rest[lower+'_len'] = (rest[foot]-rest[lower]).length
    rest[foot+'_rot'] = rig.pose.bones[foot].matrix.to_3x3().copy()

def ease(a,b,t):
    u=max(0., min(1., (t-a)/(b-a)))
    return u*u*(3-2*u)

def knee(hip, ankle, upper, lower):
    axis=ankle-hip
    d=axis.length
    if d > upper+lower-0.004:
        axis *= (upper+lower-0.004)/d
        d=axis.length
    direct=axis.normalized()
    along=(upper*upper-lower*lower+d*d)/(2*d)
    height=math.sqrt(max(0.,upper*upper-along*along))
    # Gối hướng về phía trước của nhân vật (-Y), tránh bẻ cong ngang.
    forward=Vector((0,-1,0))-direct*Vector((0,-1,0)).dot(direct)
    if forward.length < 0.001: forward=Vector((0,0,1))
    return hip+direct*along+forward.normalized()*height

def aim(parent, child, destination):
    p=rig.pose.bones[parent]
    current=rig.pose.bones[child].head-p.head
    wanted=(rig.matrix_world.inverted() @ destination)-p.head
    if current.length < 0.001 or wanted.length < 0.001: return
    rotation=current.rotation_difference(wanted)
    matrix=p.matrix.copy()
    position=matrix.translation.copy()
    matrix.translation=Vector((0,0,0))
    matrix=rotation.to_matrix().to_4x4() @ matrix
    matrix.translation=position
    p.matrix=matrix
    bpy.context.view_layer.update()

values=[[] for _ in curves]
inverse=rig.matrix_world.inverted().to_3x3()
center=world('hips_JNT').x
for frame in range(1,91):
    scene.frame_set(frame)
    t=(frame-1)/89
    for name,(loc,quat,scale) in base.items():
        p=rig.pose.bones[name]
        p.location,p.rotation_quaternion,p.scale=loc.copy(),quat.copy(),scale.copy()
    bpy.context.view_layer.update()

    # Nhân vật quay về hướng -Y. Hông theo chân dẫn để không duỗi thẳng gối.
    advance=ease(.13,.83,t)
    h=rig.pose.bones['hips_JNT']
    h.location += inverse @ Vector((0,-.24*advance,-.014*math.sin(math.pi*t)**2))
    bpy.context.view_layer.update()

    for upper,lower,foot in legs:
        leading=upper.startswith('l_')
        start,end=(.13,.68) if leading else (.52,.91)
        progress=ease(start,end,t)
        lift=.030*math.sin(math.pi*progress) if 0<progress<1 else 0
        target=rest[foot].copy()
        target.x += (center + (.20 if leading else -.20)-target.x)*progress
        if leading: target.y -= .50*progress
        target.z += lift
        hip=world(upper)
        target_knee=knee(hip,target,rest[upper+'_len'],rest[lower+'_len'])
        aim(upper,lower,target_knee)
        aim(lower,foot,target)
        p=rig.pose.bones[foot]
        position=p.matrix.translation.copy()
        matrix=rest[foot+'_rot'].to_4x4()
        matrix.translation=position
        p.matrix=matrix
        bpy.context.view_layer.update()

    for out,curve in zip(values,curves):
        bone_name=curve.data_path.split('"')[1]
        prop=curve.data_path.rsplit('.',1)[1]
        out.append(float(getattr(rig.pose.bones[bone_name],prop)[curve.array_index]))

# Thay keyframe của chính action sh sau khi đã tính xong mọi tư thế.
for curve, v in zip(curves,values):
    while curve.keyframe_points:
        curve.keyframe_points.remove(curve.keyframe_points[-1],fast=True)
    for modifier in list(curve.modifiers): curve.modifiers.remove(modifier)
    curve.keyframe_points.add(90)
    for key,frame,value in zip(curve.keyframe_points,range(1,91),v):
        key.co=(frame,value)
        key.interpolation='LINEAR'
    curve.update()

for obj in bpy.data.objects:
    if obj.animation_data:
        for track in obj.animation_data.nla_tracks:
            for strip in track.strips:
                if strip.action == action:
                    strip.action_frame_end=90
                    strip.frame_end=strip.frame_start+89
scene.render.fps=60
scene.render.fps_base=1.0
scene.frame_start,scene.frame_end=1,90
scene.frame_set(45)  # Hiện ngay tư thế giữa bước để thấy script đã chạy.
if tuple(action.frame_range) != (1.0,90.0) or any(len(c.keyframe_points)!=90 for c in curves):
    raise RuntimeError('Chưa ghi đủ keyframe cho sh; kiểm tra Blender Console.')
print('ĐÃ XONG: Armature.003 / sh có 90 keyframe, 60 fps; một bước tiến 0.50 m.')
if not bpy.app.background:
    def message(self, context):
        self.layout.label(text='Armature.003 / sh: bước dài 0.50 m, 90 frame / 60 fps')
    bpy.context.window_manager.popup_menu(message, title='SH v4 đã chạy xong', icon='INFO')
