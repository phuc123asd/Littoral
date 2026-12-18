"""Blender 5.3: sửa trực tiếp action sh thành bước tiến nối chân.

Chạy trong Blender > Scripting > Text > Open > Run Script.
Chân trái bước và đặt xuống, sau đó chân phải tiến lên cùng hàng.
Kết thúc với hai chân rộng khoảng 0,40 m, 90 frame ở 60 fps.
Hãy dùng File > Save As để lưu một bản .blend mới sau khi xem thử.
"""
import bpy
import math
from mathutils import Vector

scene = bpy.context.scene
FRAME_COUNT = 90
STEP_LENGTH = 0.50
STANCE_WIDTH = 0.40
action = bpy.data.actions.get('sh')
if action is None:
    raise RuntimeError('Không có action sh trong file đang mở.')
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
mesh = next((obj for obj in scene.objects if obj.type == 'MESH'
             and any(mod.type == 'ARMATURE' and mod.object == rig for mod in obj.modifiers)), None)
if mesh is None:
    raise RuntimeError('Không tìm thấy mesh của Armature.003 để đo mặt đất.')
evaluated_mesh = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
soles = {}
for upper, lower, foot in legs:
    rest[upper], rest[lower], rest[foot] = world(upper), world(lower), world(foot)
    rest[upper+'_len'] = (rest[lower]-rest[upper]).length
    rest[lower+'_len'] = (rest[foot]-rest[lower]).length
    rest[foot+'_rot'] = rig.pose.bones[foot].matrix.to_3x3().copy()
    group_indices = {group.index for group in mesh.vertex_groups
                     if group.name in (foot, foot[:2] + 'toebase_JNT')}
    soles[foot] = min((evaluated_mesh.matrix_world @ evaluated_mesh.data.vertices[v.index].co).z
                      for v in mesh.data.vertices
                      if any(g.group in group_indices and g.weight > 0.45 for g in v.groups))
ground_height = min(soles.values())

def ease(a,b,t):
    u=max(0., min(1., (t-a)/(b-a)))
    return u*u*(3-2*u)

def knee(hip, ankle, upper, lower, pole):
    axis=ankle-hip
    d=axis.length
    if d > upper+lower-0.004:
        axis *= (upper+lower-0.004)/d
        d=axis.length
    direct=axis.normalized()
    along=(upper*upper-lower*lower+d*d)/(2*d)
    height=math.sqrt(max(0.,upper*upper-along*along))
    bend = pole - direct * pole.dot(direct)
    return hip + direct * along + bend.normalized() * height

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
world_inverse = rig.matrix_world.inverted().to_3x3()
hips = rig.pose.bones['hips_JNT']
# Dịch chuyển hông theo trục thế giới rồi đổi sang trục location của xương gốc.
hip_location_inverse = hips.bone.matrix_local.to_3x3().inverted() @ world_inverse
center = world('hips_JNT').x
landing_y = rest['l_foot_JNT'].y - STEP_LENGTH
forward = Vector((0, -1, 0))
poles = {}
for upper, lower, foot in legs:
    axis = (rest[foot] - rest[upper]).normalized()
    to_knee = rest[lower] - rest[upper]
    poles[lower] = (to_knee - axis * to_knee.dot(axis)).normalized()

for frame in range(1, FRAME_COUNT + 1):
    scene.frame_set(frame)
    for name,(loc,quat,scale) in base.items():
        p=rig.pose.bones[name]
        p.location,p.rotation_quaternion,p.scale=loc.copy(),quat.copy(),scale.copy()
    bpy.context.view_layer.update()

    # Đổi trọng tâm sang chân phải, sang chân trái rồi về giữa khi cả hai chạm đất.
    sideways = (-0.07 * ease(1, 17, frame) + 0.15 * ease(26, 56, frame)
                - 0.08 * ease(66, 88, frame))
    advance = STEP_LENGTH * (0.32 * ease(10, 43, frame) + 0.68 * ease(35, 86, frame))
    crouch = (0.025 * ease(1, 18, frame) - 0.025 * ease(70, 90, frame)
              + 0.024 * (ease(22, 39, frame) - ease(48, 65, frame)))
    hips.location += hip_location_inverse @ Vector((sideways, -advance, -crouch))
    bpy.context.view_layer.update()

    for upper,lower,foot in legs:
        leading = upper.startswith('l_')
        start, end = (12, 42) if leading else (47, 79)
        progress = ease(start, end, frame)
        lift = 0.05 * math.sin(math.pi * progress)
        final_x = center + (STANCE_WIDTH / 2 if leading else -STANCE_WIDTH / 2)
        # Hai cổ chân đến cùng tọa độ trước/sau. Chân trái giữ nguyên sau khi đáp.
        landing = Vector((final_x, landing_y, rest[foot].z + ground_height - soles[foot]))
        target = rest[foot].lerp(landing, progress)
        target.z += lift
        hip=world(upper)
        pole = poles[lower].lerp(forward, ease(1, 22, frame))
        target_knee = knee(hip, target, rest[upper+'_len'], rest[lower+'_len'], pole)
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
    curve.keyframe_points.add(FRAME_COUNT)
    for key,frame,value in zip(curve.keyframe_points,range(1,FRAME_COUNT+1),v):
        key.co=(frame,value)
        key.interpolation='LINEAR'
    curve.update()

scene.render.fps=60
scene.render.fps_base=1.0
scene.frame_start = 1
scene.frame_end = max(scene.frame_end, FRAME_COUNT)
scene.frame_set(1)
if tuple(action.frame_range) != (1.0, FRAME_COUNT) or any(len(c.keyframe_points)!=FRAME_COUNT for c in curves):
    raise RuntimeError('Chưa ghi đủ keyframe cho sh; kiểm tra Blender Console.')
print('Đã sửa action sh. Chân trái đặt xuống ở frame 42, chân phải tiến và đặt xuống ở frame 79.')
if not bpy.app.background:
    def message(self, context):
        self.layout.label(text='sh · Trái bước trước, phải bước lên ngang · 90 frame / 60 fps')
    bpy.context.window_manager.popup_menu(message, title='Đã cập nhật sh', icon='INFO')
