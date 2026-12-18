"""Sửa chuyển động toàn thân trong action Forearm_Pass ở 60 fps.

Mở trong Blender > Scripting > Text Editor > Open > Run Script.
Bắt đầu và kết thúc ở tư thế thủ, hai chân bám sàn trong khi đệm tại chỗ.
"""

from math import cos, radians, sin, sqrt
import re

import bpy
from mathutils import Matrix, Quaternion, Vector


ACTION_NAME = 'Forearm_Pass'
UP = Vector((0, 1, 0))  # Trục đứng trong không gian armature của nhân vật.
SIDES = ('l', 'r')
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')
FRAME_COUNT = 95
CONTACT_FRAME = 52
FORWARD = Vector((0, 0, 1))
RIGHT_AXIS = Vector((1, 0, 0))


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


def make_grip(bones, rest, palm_axes, width_unit, wrist_center):
    shoulder = {s: bones[f'{s}_arm_JNT'].head.copy() for s in SIDES}
    elbow = {s: bones[f'{s}_forearm_JNT'].head.copy() for s in SIDES}
    wrist = {s: bones[f'{s}_hand_JNT'].head.copy() for s in SIDES}
    shoulder_center = (shoulder['l'] + shoulder['r']) * 0.5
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


def solve_limb(bones, rest, names, target, pole):
    upper_name, lower_name, end_name = names
    upper, lower, end = (bones[name] for name in names)
    origin = upper.head.copy()
    upper_length = (lower.head - origin).length
    lower_length = (end.head - lower.head).length
    offset = target - origin
    direction = offset.normalized()
    span = min(offset.length, upper_length + lower_length - 0.04)
    along = (upper_length**2 - lower_length**2 + span**2) / (2 * span)
    bend = (pole - direction * pole.dot(direction)).normalized()
    joint = origin + direction * along + bend * sqrt(max(0, upper_length**2 - along**2))
    aim(upper, rest[lower_name] - rest[upper_name], joint - origin)
    aim(lower, rest[end_name] - rest[lower_name], target - lower.head)


def measure_feet(scene, rig):
    mesh = next((obj for obj in scene.objects if obj.type == 'MESH'
                 and any(mod.type == 'ARMATURE' and mod.object == rig for mod in obj.modifiers)), None)
    if mesh is None:
        raise RuntimeError('Không tìm thấy mesh của rig để canh bàn chân với sàn.')
    transform = rig.matrix_world.inverted() @ mesh.matrix_world
    feet = {}
    for side in SIDES:
        sign = 1 if side == 'l' else -1
        name = f'{side}_foot_JNT'
        foot = rig.pose.bones[name]
        group_ids = {group.index for group in mesh.vertex_groups
                     if group.name in (name, f'{side}_toebase_JNT')}
        sole_vertices = [v for v in mesh.data.vertices
                         if any(g.group in group_ids and g.weight > .45 for g in v.groups)]
        if not sole_vertices:
            raise RuntimeError(f'Không tìm thấy nhóm weight của bàn chân {name}.')
        sole = min((transform @ v.co).y for v in sole_vertices)
        target = Vector((24 * sign, foot.bone.head_local.y - sole, 0))
        rotation = Quaternion(UP, radians(8 * sign)) @ foot.bone.matrix_local.to_quaternion()
        feet[side] = target, rotation
    return feet


def pose_frame(bones, rest, base, feet, palm_axes, frame):
    for name, (location, rotation, scale) in base.items():
        bone = bones[name]
        bone.location, bone.rotation_quaternion, bone.scale = location, rotation, scale
    bpy.context.view_layer.update()

    load = smooth(6, 38, frame) - smooth(42, 60, frame)
    follow = smooth(42, 60, frame) - smooth(67, 91, frame)
    hips = bones['hips_JNT']
    hips_target = Vector((0, 88 - 6 * load + 2.5 * follow, -4 + 2.5 * load + 3 * follow))
    hips.location += hips.bone.matrix_local.to_3x3().inverted() @ (hips_target - hips.head)
    bpy.context.view_layer.update()
    apply_rotation(hips, Quaternion(RIGHT_AXIS, radians(2.5 * load - 1.5 * follow)))
    apply_rotation(bones['spine1_JNT'], Quaternion(RIGHT_AXIS, radians(3 * load - 2.5 * follow)))
    apply_rotation(bones['neck_JNT'], Quaternion(RIGHT_AXIS, radians(-4 * load + 3 * follow)))
    head = bones['head_JNT']
    head_transform = head.matrix.to_3x3() @ head.bone.matrix_local.to_3x3().inverted()
    gaze = Vector((0, -0.06 + 0.13 * smooth(38, 59, frame) * (1 - smooth(69, 91, frame)), 1))
    apply_rotation(head, (head_transform @ FORWARD).rotation_difference(gaze))

    for side in SIDES:
        sign = 1 if side == 'l' else -1
        leg = tuple(f'{side}_{part}_JNT' for part in ('upleg', 'leg', 'foot'))
        ankle, foot_rotation = feet[side]
        solve_limb(bones, rest, leg, ankle, FORWARD + RIGHT_AXIS * (0.12 * sign))
        foot = bones[leg[-1]]
        apply_rotation(foot, foot_rotation @ foot.matrix.to_quaternion().inverted())
        bones[f'{side}_toebase_JNT'].rotation_quaternion = Quaternion()
    bpy.context.view_layer.update()

    shoulder_mid = (bones['l_arm_JNT'].head + bones['r_arm_JNT'].head) * 0.5
    for side in SIDES:
        sign = 1 if side == 'l' else -1
        arm = tuple(f'{side}_{part}_JNT' for part in ('arm', 'forearm', 'hand'))
        target = shoulder_mid + Vector((16 * sign, -36, 18))
        solve_limb(bones, rest, arm, target, -FORWARD + RIGHT_AXIS * (0.55 * sign))
        hand = bones[arm[-1]]
        forearm = bones[arm[1]]
        along, radial = palm_axes[side]
        posed = hand.matrix.to_3x3() @ hand.bone.matrix_local.to_3x3().inverted()
        palm = basis(hand.head - forearm.head, FORWARD)
        delta = palm @ basis(posed @ along, posed @ radial).transposed()
        apply_rotation(hand, delta.to_quaternion())

    grip_weight = smooth(8, 35, frame) * (1 - smooth(65, 90, frame))
    if grip_weight == 0.0:
        return
    arm_names = [name for name in bones.keys()
                 if name.startswith(('l_', 'r_')) and ('hand' in name or name.endswith('_arm_JNT') or name.endswith('_forearm_JNT'))]
    open_pose = {name: bones[name].rotation_quaternion.copy() for name in arm_names}
    lift = smooth(35, 60, frame)
    # Mặt đệm nâng ít. Phần lớn chuyển động đi lên đến từ hông và gối.
    goal = shoulder_mid + Vector((0, -35 + 6 * lift, 30 + 6 * lift))
    make_grip(bones, rest, palm_axes, 1.0, goal)
    for name in arm_names:
        bone = bones[name]
        bone.rotation_quaternion = open_pose[name].normalized().slerp(bone.rotation_quaternion.normalized(), grip_weight)
    bpy.context.view_layer.update()


def main():
    scene = bpy.context.scene
    rig, action, slot = find_target()
    anim = rig.animation_data
    if anim is None or anim.action != action or anim.use_tweak_mode:
        raise RuntimeError('Chọn Forearm_Pass làm action đang dùng trong Action Editor rồi chạy lại.')
    if slot is None and len(action.slots) == 1:
        slot = action.slots[0]
    bags = [bag for layer in action.layers for strip in layer.strips
            if slot is not None and (bag := strip.channelbag(slot)) is not None]
    if len(bags) != 1:
        raise RuntimeError('Không tìm thấy bộ keyframe của Forearm_Pass trên rig.')

    bones = rig.pose.bones
    required = {'hips_JNT', 'spine1_JNT', 'neck_JNT', 'head_JNT'}
    for side in SIDES:
        required.update(f'{side}_{part}_JNT' for part in ('arm', 'forearm', 'hand', 'upleg', 'leg', 'foot', 'toebase'))
        for finger in FINGERS:
            required.update(finger_names(side, finger))
    if not required.issubset(bones.keys()) or any(bones[name].rotation_mode != 'QUATERNION' for name in required):
        raise RuntimeError('Rig hiện tại khác bộ xương Forearm_Pass đã kiểm tra.')

    channels = {bone.path_from_id(prop): (bone.name, prop) for bone in bones
                for prop in ('location', 'rotation_quaternion', 'scale')}
    curves = list(bags[0].fcurves)
    if not curves or any(curve.data_path not in channels or curve.modifiers or curve.sampled_points for curve in curves):
        raise RuntimeError('Các kênh của action khác bản Forearm_Pass đã kiểm tra.')
    curve_channels = [(*channels[curve.data_path], curve.array_index) for curve in curves]
    rest = {bone.name: bone.bone.head_local.copy() for bone in bones}
    palm_axes = {s: (rest[f'{s}_handMiddle1_JNT'] - rest[f'{s}_hand_JNT'],
                    rest[f'{s}_handIndex1_JNT'] - rest[f'{s}_handPinky1_JNT']) for s in SIDES}
    feet = measure_feet(scene, rig)
    samples = [[] for _ in curves]
    previous_rotations = {}
    previous_frame, previous_subframe, previous_nla = scene.frame_current, scene.frame_subframe, anim.use_nla

    try:
        anim.use_nla = False
        scene.frame_set(round(action.curve_frame_range[0]))
        bpy.context.view_layer.update()
        base = {bone.name: (bone.location.copy(), bone.rotation_quaternion.copy(), bone.scale.copy()) for bone in bones}
        for frame in range(1, FRAME_COUNT + 1):
            pose_frame(bones, rest, base, feet, palm_axes, frame)
            for bone in bones:
                q = bone.rotation_quaternion.normalized()
                if bone.name in previous_rotations and q.dot(previous_rotations[bone.name]) < 0:
                    q.negate()
                previous_rotations[bone.name] = q
            for values, (name, prop, index) in zip(samples, curve_channels):
                value = previous_rotations[name] if prop == 'rotation_quaternion' else getattr(bones[name], prop)
                values.append(value[index])
    finally:
        anim.use_nla = previous_nla
        scene.frame_set(previous_frame, subframe=previous_subframe)

    for curve, values in zip(curves, samples):
        points = curve.keyframe_points
        points.clear()
        points.add(FRAME_COUNT)
        for frame, (point, value) in enumerate(zip(points, values), start=1):
            point.co = frame, value
            point.interpolation = 'LINEAR'
        curve.update()
    if action.use_frame_range:
        action.frame_start, action.frame_end = 1, FRAME_COUNT
    scene.render.fps, scene.render.fps_base = 60, 1
    scene.frame_end = max(scene.frame_end, FRAME_COUNT)
    scene.frame_set(CONTACT_FRAME)
    message = f'Đã sửa {action.name}: hai chân bám sàn, đệm bóng tại chỗ, 95 frame ở 60 fps.'
    print(message)
    if not bpy.app.background and bpy.context.window:
        def draw(self, _context):
            self.layout.label(text=message)

        bpy.context.window_manager.popup_menu(draw, title='Đã sửa Forearm Pass', icon='INFO')


main()

