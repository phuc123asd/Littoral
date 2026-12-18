"""Duỗi khuỷu cho action Forearm_Pass trên rig hiện tại.

Mở trong Blender > Scripting > Text Editor > Open rồi bấm Run Script.
Sửa góc xoay tay trong đoạn đỡ bóng. Thế nắm đi theo cùng một khối.
"""

from math import cos, radians, sqrt
import re

import bpy


ARM_NAMES = {side: tuple(f'{side}_{part}_JNT' for part in ('arm', 'forearm', 'hand'))
             for side in ('l', 'r')}
CONTACT_ANGLE = radians(177)


def locate_action():
    candidates = []
    for rig in bpy.context.view_layer.objects:
        if rig.type != 'ARMATURE' or not rig.animation_data or not rig.animation_data.action:
            continue
        action = rig.animation_data.action
        name = re.sub(r'\.\d+$', '', action.name)
        if re.sub(r'[\s_-]+', '', name).casefold() == 'forearmpass':
            candidates.append((rig, action))
    active = bpy.context.view_layer.objects.active
    selected = next((pair for pair in candidates if pair[0] == active), None)
    if selected is not None:
        return selected
    if len(candidates) == 1:
        return candidates[0]
    raise RuntimeError('Chọn rig đang dùng Forearm_Pass trong Action Editor rồi chạy lại.')


def smooth(a, b, value):
    t = max(0.0, min(1.0, (value - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def rotate_pose_bone(bone, delta):
    location, scale = bone.location.copy(), bone.scale.copy()
    matrix = delta.to_matrix().to_4x4() @ bone.matrix
    matrix.translation = bone.head
    bone.matrix = matrix
    bone.location, bone.scale = location, scale
    bpy.context.view_layer.update()


def swing_to(bone, child, target):
    current = child.head - bone.head
    delta = current.rotation_difference(target - bone.head)
    rotate_pose_bone(bone, delta)


def straighten(arms, weight):
    shoulder, elbow, wrist, wrist_rotation, lengths = {}, {}, {}, {}, {}
    for side, (upper, forearm, hand) in arms.items():
        shoulder[side], elbow[side], wrist[side] = (bone.head.copy() for bone in (upper, forearm, hand))
        wrist_rotation[side] = hand.matrix.to_quaternion()
        lengths[side] = ((shoulder[side] - elbow[side]).length, (elbow[side] - wrist[side]).length)

    current_center = (wrist['l'] + wrist['r']) * 0.5
    offsets = {side: wrist[side] - current_center for side in arms}
    reach_centers = {side: shoulder[side] - offsets[side] for side in arms}
    axis = reach_centers['r'] - reach_centers['l']
    separation = axis.length
    direction = axis.normalized()
    desired_reach = {}
    for side, (upper, lower) in lengths.items():
        current_reach = (wrist[side] - shoulder[side]).length
        extended = sqrt(upper**2 + lower**2 - 2 * upper * lower * cos(CONTACT_ANGLE))
        desired_reach[side] = current_reach + (extended - current_reach) * weight

    # Tìm tâm mới của thế nắm sao cho cả hai cổ tay nằm đúng tầm với.
    left_reach, right_reach = desired_reach['l'], desired_reach['r']
    if separation < 1e-5 or not abs(left_reach - right_reach) < separation < left_reach + right_reach:
        raise RuntimeError('Không thể duỗi hai tay cùng lúc với khung vai hiện tại.')
    along = (left_reach**2 - right_reach**2 + separation**2) / (2 * separation)
    circle_center = reach_centers['l'] + direction * along
    toward_original = current_center - circle_center
    radial = (toward_original - direction * toward_original.dot(direction)).normalized()
    center = circle_center + radial * sqrt(max(0.0, left_reach**2 - along**2))

    for side, (upper, forearm, hand) in arms.items():
        target = center + offsets[side]
        span = desired_reach[side]
        axis = (target - shoulder[side]).normalized()
        first, second = lengths[side]
        along = (first**2 - second**2 + span**2) / (2 * span)
        bend = elbow[side] - shoulder[side]
        bend = (bend - axis * bend.dot(axis)).normalized()
        joint = shoulder[side] + axis * along + bend * sqrt(max(0.0, first**2 - along**2))
        swing_to(upper, forearm, joint)
        swing_to(forearm, hand, target)
        rotate_pose_bone(hand, wrist_rotation[side] @ hand.matrix.to_quaternion().inverted())


def main():
    scene = bpy.context.scene
    rig, action = locate_action()
    anim = rig.animation_data
    if anim.use_tweak_mode:
        raise RuntimeError('Thoát Tweak Mode trong NLA rồi chạy lại script.')
    names = tuple(name for arm in ARM_NAMES.values() for name in arm)
    if any(name not in rig.pose.bones or rig.pose.bones[name].rotation_mode != 'QUATERNION' for name in names):
        raise RuntimeError('Rig hiện tại không có đủ các xương tay dùng trong Forearm_Pass.')
    slot = anim.action_slot
    bags = [bag for layer in action.layers for strip in layer.strips
            if slot is not None and (bag := strip.channelbag(slot)) is not None]
    if len(bags) != 1:
        raise RuntimeError('Không tìm thấy bộ keyframe của tay trong action hiện tại.')
    curves = {(curve.data_path, curve.array_index): curve for curve in bags[0].fcurves}
    bones = rig.pose.bones
    rotations = {name: [curves.get((bones[name].path_from_id('rotation_quaternion'), index)) for index in range(4)]
                 for name in names}
    if any(c is None or c.modifiers or c.sampled_points for group in rotations.values() for c in group):
        raise RuntimeError('Action thiếu kênh quaternion hoặc có F-Curve Modifier trên tay.')

    start, end = map(round, action.curve_frame_range)
    if end - start < 12:
        raise RuntimeError('Action chưa đủ keyframe để làm mượt pha duỗi tay.')
    contact = round(start + (end - start) * 55 / 94)
    arms = {side: tuple(bones[name] for name in arm) for side, arm in ARM_NAMES.items()}
    samples = {name: {} for name in names}
    previous_frame, previous_subframe = scene.frame_current, scene.frame_subframe
    previous_nla = anim.use_nla
    try:
        anim.use_nla = False
        for frame in range(start, end + 1):
            phase = (frame - start) / (end - start)
            weight = smooth(.34, .46, phase) * (1 - smooth(.68, .83, phase))
            if weight == 0.0:
                continue
            scene.frame_set(frame)
            bpy.context.view_layer.update()
            reference = {name: bones[name].rotation_quaternion.copy() for name in names}
            straighten(arms, weight)
            for name in names:
                rotation = bones[name].rotation_quaternion.normalized()
                if rotation.dot(reference[name]) < 0:
                    rotation.negate()
                samples[name][frame] = rotation
    finally:
        anim.use_nla = previous_nla
        scene.frame_set(previous_frame, subframe=previous_subframe)

    for name, group in rotations.items():
        for index, curve in enumerate(group):
            keyed = {point.co.x: point for point in curve.keyframe_points}
            for frame, rotation in samples[name].items():
                if frame in keyed:
                    keyed[frame].co_ui = frame, rotation[index]
            for frame, rotation in samples[name].items():
                if frame not in keyed:
                    point = curve.keyframe_points.insert(frame, rotation[index], options={'FAST'})
                    point.interpolation = 'LINEAR'
            curve.update()

    scene.frame_set(contact)
    message = f'{action.name}: đã duỗi hai khuỷu ở pha đỡ bóng. Xem frame {contact}.'
    print(message)
    if not bpy.app.background and bpy.context.window:
        def draw(self, _context):
            self.layout.label(text=message)

        bpy.context.window_manager.popup_menu(draw, title='Đã duỗi tay Forearm Pass', icon='INFO')


main()
