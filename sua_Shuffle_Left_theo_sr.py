"""Blender 5.3: phản chiếu sr sang Shuffle_Left, sửa action cũ tại chỗ.

Mở file .blend chứa cả sr và Shuffle_Left, chạy trong Scripting > Run Script.
Nên dùng File > Save As để giữ một bản sao trước khi lưu kết quả.
"""
import bpy
import math
from mathutils import Matrix

scene = bpy.context.scene
right = bpy.data.actions.get('sr')
left = bpy.data.actions.get('Shuffle_Left')
if right is None or left is None:
    raise RuntimeError('Cần có cả hai action sr và Shuffle_Left trong file.')

def owner(action):
    for obj in bpy.data.objects:
        if obj.type == 'ARMATURE' and obj.animation_data and obj.animation_data.action == action:
            return obj
    return None

source, target = owner(right), owner(left)
if not source or not target:
    raise RuntimeError('Hãy gắn sr và Shuffle_Left làm action đang dùng của hai Armature.')

def other_side(name):
    if name.startswith('l_'): return 'r_' + name[2:]
    if name.startswith('r_'): return 'l_' + name[2:]
    return name

bones = sorted(target.pose.bones, key=lambda p: len(p.parent_recursive))
if any(other_side(p.name) not in source.pose.bones for p in bones):
    raise RuntimeError('Hai bộ xương không có đủ các tên xương tương ứng.')

slot = target.animation_data.action_slot
curves = []
for layer in left.layers:
    for strip in layer.strips:
        bag = strip.channelbag(slot)
        if bag: curves.extend(bag.fcurves)
if not curves:
    raise RuntimeError('Action Shuffle_Left không có kênh keyframe để cập nhật.')

# Phản chiếu theo trục X riêng của armature. Hai rig có cùng rest pose.
mirror = Matrix.Diagonal((-1.0, 1.0, 1.0, 1.0))
start, end = map(float, right.frame_range)
samples = [[] for _ in curves]
old_frame = scene.frame_current

for frame in range(1, 67):
    t = start + (frame-1) * (end-start) / 65.0
    integer = math.floor(t)
    scene.frame_set(integer, subframe=t-integer)
    bpy.context.view_layer.update()
    source_matrices = {p.name: p.matrix.copy() for p in source.pose.bones}

    # Đặt xương cha trước xương con để Blender tính được pose chính xác.
    for p in bones:
        p.matrix = mirror @ source_matrices[other_side(p.name)] @ mirror
        bpy.context.view_layer.update()

    for values, curve in zip(samples, curves):
        path = curve.data_path
        bone_name = path.split('"')[1]
        prop = path.rsplit('.', 1)[1]
        values.append(float(getattr(target.pose.bones[bone_name], prop)[curve.array_index]))

# Chỉ sau khi lấy mẫu xong mới thay keyframe của Shuffle_Left.
for curve, values in zip(curves, samples):
    while curve.keyframe_points:
        curve.keyframe_points.remove(curve.keyframe_points[-1], fast=True)
    for mod in list(curve.modifiers):
        curve.modifiers.remove(mod)
    curve.keyframe_points.add(66)
    for key, frame, value in zip(curve.keyframe_points, range(1, 67), values):
        key.co = (frame, value)
        key.interpolation = 'LINEAR'
    curve.update()

for obj in bpy.data.objects:
    if obj.animation_data:
        for track in obj.animation_data.nla_tracks:
            for strip in track.strips:
                if strip.action == left:
                    strip.action_frame_end = 66
                    strip.frame_end = strip.frame_start + 65

scene.render.fps = 60
scene.render.fps_base = 1.0
scene.frame_start, scene.frame_end = 1, 66
scene.frame_set(1)
print('ĐÃ XONG: phản chiếu sr vào Shuffle_Left; 66 frame / 60 fps.')
print('Không tạo action mới. Hãy xem bằng Space và lưu bằng File > Save As.')
