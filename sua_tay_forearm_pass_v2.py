"""Sửa thế nắm tay đỡ bước một trong action Forearm_Pass.

Mở trong Blender > Scripting > Text Editor > Open > Run Script.
Tay trái nắm nhẹ, tay phải bọc ngoài, hai ngón cái hướng song song.
"""

from math import cos, radians, sin, sqrt
import re

import bpy
from mathutils import Matrix, Quaternion, Vector


ACTION_NAME = 'Forearm_Pass'
UP = Vector((0, 1, 0))  # Trục đứng trong không gian armature của nhân vật.
SIDES = ('l', 'r')
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')


def finger_names(side, finger):
    return [f'{side}_hand{finger}{index}_JNT' for index in (1, 2, 3)]


def smooth(a, b, value):
    t = max(0.0, min(1.0, (value - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def basis(along, across):
    along = along.normalized()
    across = (across - along * across.dot(along)).normalized()
    return Matrix((along, across, along.cross(across))).transposed()


def apply_rotation(bone, delta):
    location, scale = bone.location.copy(), bone.scale.copy()
    matrix = delta.to_matrix().to_4x4() @ bone.matrix
    matrix.translation = bone.head
    bone.matrix = matrix
    bone.location, bone.scale = location, scale
    bpy.context.view_layer.update()


def aim(bone, rest_direction, target_direction):
    rest_local = bone.bone.matrix_local.to_3x3().inverted() @ rest_direction
    current = bone.matrix.to_3x3() @ rest_local
    apply_rotation(bone, current.rotation_difference(target_direction))


def make_grip(bones, rest, palm_axes, width_unit):
    shoulder = {s: bones[f'{s}_arm_JNT'].head.copy() for s in SIDES}
    elbow = {s: bones[f'{s}_forearm_JNT'].head.copy() for s in SIDES}
    wrist = {s: bones[f'{s}_hand_JNT'].head.copy() for s in SIDES}
    shoulder_center = (shoulder['l'] + shoulder['r']) * 0.5
    wrist_center = (wrist['l'] + wrist['r']) * 0.5
    elbow_center = (elbow['l'] + elbow['r']) * 0.5

    sideways = shoulder['l'] - shoulder['r']
    sideways = (sideways - UP * sideways.dot(UP)).normalized()
    hand_forward = (wrist_center - elbow_center).normalized()
    contact_up = hand_forward.cross(sideways).normalized()
    hand_sideways = contact_up.cross(hand_forward).normalized()
    lengths = {s: ((elbow[s] - shoulder[s]).length, (wrist[s] - elbow[s]).length)
               for s in SIDES}

    # Tay phải thấp hơn một chút để bọc dưới nắm tay trái.
    offset = (hand_sideways * 2.65 + contact_up * 1.25) * width_unit
    offsets = {'l': offset, 'r': -offset + hand_forward * (0.9 * width_unit)}

    # Giữ điểm nắm chung trong tầm với của cả hai tay.
    travel = wrist_center - shoulder_center
    low, high = 0.0, 1.0
    for _ in range(18):
        factor = (low + high) * 0.5
        center = shoulder_center + travel * factor
        if all((center + offsets[s] - shoulder[s]).length <= 0.993 * sum(lengths[s])
               for s in SIDES):
            low = factor
        else:
            high = factor
    center = shoulder_center + travel * low

    for side in SIDES:
        sign = 1 if side == 'l' else -1
        arm_name, forearm_name, hand_name = (f'{side}_{part}_JNT'
                                              for part in ('arm', 'forearm', 'hand'))
        upper, lower = lengths[side]
        wrist_target = center + offsets[side]
        reach = wrist_target - shoulder[side]
        distance = reach.length
        direction = reach.normalized()
        along = (upper**2 - lower**2 + distance**2) / (2 * distance)
        bend = -UP - sideways * (0.90 * sign)
        bend = (bend - direction * bend.dot(direction)).normalized()
        elbow_target = (shoulder[side] + direction * along
                        + bend * sqrt(max(0, upper**2 - along**2)))
        aim(bones[arm_name], rest[forearm_name] - rest[arm_name], elbow_target - shoulder[side])
        aim(bones[forearm_name], rest[hand_name] - rest[forearm_name], wrist_target - bones[forearm_name].head)

    # Hướng bàn tay theo mặt đệm sau khi đã đặt hai khuỷu.
    actual_wrist_center = sum((bones[f'{s}_hand_JNT'].head for s in SIDES), Vector()) * 0.5
    actual_elbow_center = sum((bones[f'{s}_forearm_JNT'].head for s in SIDES), Vector()) * 0.5
    hand_forward = (actual_wrist_center - actual_elbow_center).normalized()
    contact_up = hand_forward.cross(sideways).normalized()
    radial = Quaternion(hand_forward, radians(25)) @ contact_up

    for side in SIDES:
        hand = bones[f'{side}_hand_JNT']
        forearm = bones[f'{side}_forearm_JNT']
        rest_along, rest_radial = palm_axes[side]
        forearm_axis = hand.head - forearm.head
        current_radial = forearm.matrix.to_3x3() @ (forearm.bone.matrix_local.to_3x3().inverted() @ rest_radial)
        twist = (basis(forearm_axis, radial) @ basis(forearm_axis, current_radial).transposed()).to_quaternion()
        if twist.w < 0:
            twist.negate()
        apply_rotation(forearm, Quaternion().slerp(twist, 0.82))

        rest_space = hand.bone.matrix_local.to_3x3().inverted()
        posed_axes = hand.matrix.to_3x3() @ rest_space
        hand_delta = basis(hand_forward, radial) @ basis(posed_axes @ rest_along,
                                                          posed_axes @ rest_radial).transposed()
        apply_rotation(hand, hand_delta.to_quaternion())

        palm_in = hand_forward.cross(radial) * (1 if side == 'l' else -1)
        for finger in FINGERS:
            names = finger_names(side, finger)
            # Nắm nhẹ bên trái, các ngón bên phải vòng quanh bên ngoài.
            curls = (58, 115, 151) if side == 'l' else (47, 96, 128)
            for index, name in enumerate(names):
                if finger == 'Thumb':
                    direction = hand_forward + contact_up * (0.67, 0.13, 0.06)[index]
                    if index == 0:
                        direction += palm_in * 0.30
                else:
                    angle = radians(curls[index])
                    direction = hand_forward * cos(angle) + palm_in * sin(angle)
                if index < 2:
                    rest_direction = rest[names[index + 1]] - rest[name]
                else:
                    rest_direction = rest[name] - rest[names[index - 1]]
                aim(bones[name], rest_direction, direction)


def is_pass(action):
    name = re.sub(r'\.\d+$', '', action.name)
    return re.sub(r'[\s_-]+', '', name).casefold() == 'forearmpass'


def nla_actions(strips):
    for strip in strips:
        if strip.action is not None and is_pass(strip.action):
            yield strip.action, strip.action_slot
        yield from nla_actions(strip.strips)


def find_target():
    view_layer = bpy.context.view_layer
    rigs = [obj for obj in view_layer.objects if obj.type == 'ARMATURE']
    active = view_layer.objects.active

    # Ưu tiên rig có action đang chạy hoặc có strip NLA chứa động tác đệm bóng.
    pairs = {}
    for rig in rigs:
        anim = rig.animation_data
        if anim is None:
            continue
        if anim.action is not None and is_pass(anim.action):
            pairs[rig] = (anim.action, anim.action_slot)
            continue
        matches = {action: slot for track in anim.nla_tracks
                   for action, slot in nla_actions(track.strips)}
        if len(matches) == 1:
            pairs[rig] = next(iter(matches.items()))
    owner = active if active in pairs else next(iter(pairs)) if len(pairs) == 1 else None
    if owner is not None:
        return owner, *pairs[owner]
    if pairs:
        raise RuntimeError('Có nhiều rig dùng Forearm_Pass. Chọn đúng Armature trong Outliner rồi chạy lại.')

    # Action có thể đã gỡ khỏi rig và chỉ còn trong danh sách Action Editor.
    actions = [action for action in bpy.data.actions if is_pass(action)]
    if not actions:
        raise RuntimeError('File hiện tại không có action Forearm_Pass. Mở Untitled2.blend có clip đệm bóng.')
    slot_matches = [(rig, action, slot) for rig in rigs for action in actions
                    for slot in action.slots if slot.identifier == f'OB{rig.name}']
    selected_matches = [match for match in slot_matches if match[0] == active]
    matches = selected_matches or slot_matches
    if len(matches) == 1:
        return matches[0]
    if len(actions) == 1 and active in rigs and len(actions[0].slots) == 1:
        return active, actions[0], actions[0].slots[0]
    raise RuntimeError('Tìm thấy Forearm_Pass. Hãy mở Action Editor, gán action cho rig và chạy lại.')


def main():
    scene = bpy.context.scene
    rig, action, slot = find_target()
    anim = rig.animation_data_create()
    if anim.use_tweak_mode:
        raise RuntimeError('Thoát chế độ Tweak Mode trong NLA Editor bằng Tab rồi chạy lại.')
    bones = rig.pose.bones
    names = [f'{s}_{part}_JNT' for s in SIDES for part in ('arm', 'forearm', 'hand')]
    names += [name for s in SIDES for finger in FINGERS for name in finger_names(s, finger)]
    if any(name not in bones or bones[name].rotation_mode != 'QUATERNION' for name in names):
        raise RuntimeError('Tên xương hoặc kiểu xoay của tay khác rig Forearm_Pass đã kiểm tra.')
    if slot is None and len(action.slots) == 1:
        slot = action.slots[0]
    bags = [bag for layer in action.layers for strip in layer.strips
            if slot is not None and (bag := strip.channelbag(slot)) is not None]
    if len(bags) != 1:
        raise RuntimeError('Không tìm thấy một bộ kênh keyframe duy nhất cho rig.')
    curves = {(curve.data_path, curve.array_index): curve for curve in bags[0].fcurves}
    rotations = {name: [curves.get((bones[name].path_from_id('rotation_quaternion'), i))
                        for i in range(4)] for name in names}
    if any(curve is None or curve.modifiers or curve.sampled_points
           for group in rotations.values() for curve in group):
        raise RuntimeError('Action thiếu kênh xoay hoặc có modifier trên kênh xoay tay.')

    first, last = (int(frame) for frame in action.curve_frame_range)
    if last <= first:
        raise RuntimeError('Action không có đủ frame để sửa thế nắm.')
    rest = {name: bones[name].bone.head_local.copy() for name in names}
    palm_axes = {s: (rest[f'{s}_handMiddle1_JNT'] - rest[f'{s}_hand_JNT'],
                    rest[f'{s}_handIndex1_JNT'] - rest[f'{s}_handPinky1_JNT']) for s in SIDES}
    width_unit = sum(axes[1].length for axes in palm_axes.values()) / (2 * 6.12)
    samples = {name: {} for name in names}
    previous_frame = scene.frame_current
    previous_subframe = scene.frame_subframe
    previous_action = anim.action
    previous_slot = anim.action_slot
    previous_nla = anim.use_nla
    direct_preview = previous_action == action or (previous_action is None and not anim.nla_tracks)

    try:
        # Đọc các pose theo thời gian của action, kể cả khi clip nằm trong NLA.
        anim.use_nla = False
        anim.action = action
        anim.action_slot = slot
        for frame in range(first, last + 1):
            progress = (frame - first) / (last - first)
            weight = smooth(.22, .46, progress) * (1.0 - smooth(.67, .88, progress))
            if weight == 0.0:
                continue
            scene.frame_set(frame)
            bpy.context.view_layer.update()
            original = {name: bones[name].rotation_quaternion.copy() for name in names}
            make_grip(bones, rest, palm_axes, width_unit)
            for name in names:
                rotation = original[name].normalized().slerp(bones[name].rotation_quaternion.normalized(), weight)
                if rotation.dot(original[name]) < 0.0:
                    rotation.negate()
                samples[name][frame] = rotation
    finally:
        anim.action = previous_action
        if previous_action is not None:
            anim.action_slot = previous_slot
        anim.use_nla = previous_nla
        scene.frame_set(previous_frame, subframe=previous_subframe)

    # Ghi vào các kênh xoay sẵn có. Giữ các key ngoài đoạn nắm của clip gốc.
    for name, group in rotations.items():
        for index, curve in enumerate(group):
            points = curve.keyframe_points
            keyed = {point.co.x: point for point in points}
            for frame, rotation in samples[name].items():
                if frame in keyed:
                    keyed[frame].co_ui = frame, rotation[index]
            for frame, rotation in samples[name].items():
                if frame not in keyed:
                    point = points.insert(frame, rotation[index], options={'FAST'})
                    point.interpolation = 'LINEAR'
            curve.update()

    if direct_preview:
        anim.action = action
        anim.action_slot = slot
        scene.frame_set(round(first + (last - first) * .54))
    else:
        scene.frame_set(previous_frame, subframe=previous_subframe)
    message = f'Đã sửa thế nắm trong {action.name} trên {rig.name}.'
    print(message)
    if not bpy.app.background and bpy.context.window:
        show_message(message, 'Đã cập nhật Forearm Pass', 'INFO')


def show_message(message, title, icon):
    def draw(self, _context):
        self.layout.label(text=message)

    bpy.context.window_manager.popup_menu(draw, title=title, icon=icon)


try:
    main()
except RuntimeError as error:
    if not bpy.app.background and bpy.context.window:
        show_message(str(error), 'Chưa thể sửa Forearm Pass', 'ERROR')
    raise
