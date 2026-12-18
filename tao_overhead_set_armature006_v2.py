"""Tạo animation chuyền bóng cao tay cho Armature.006 trong Blender 5.3.

Chạy trong Scripting > Text Editor > Open > Run Script.
Action Overhead_Set: 45 frame ở 60 fps, bóng rời tay ở frame 29.
"""

from math import cos, radians, sin, sqrt

import bpy
from mathutils import Matrix, Quaternion, Vector


RIG_NAME = 'Armature.006'
ACTION_NAME = 'Overhead_Set'
FRAME_COUNT = 45
CONTACT_FRAME = 24
RELEASE_FRAME = 29
SIDES = ('l', 'r')
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')
UP = Vector((0, 1, 0))
FORWARD = Vector((0, 0, 1))
LATERAL = Vector((1, 0, 0))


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


def find_meshes(scene, rig, required):
    meshes, links = [], []
    for obj in scene.objects:
        if obj.type != 'MESH':
            continue
        armature_modifiers = [modifier for modifier in obj.modifiers if modifier.type == 'ARMATURE']
        if any(modifier.object == rig for modifier in armature_modifiers):
            meshes.append(obj)
            continue
        if obj.parent != rig or len(armature_modifiers) != 1:
            continue
        modifier = armature_modifiers[0]
        source = modifier.object
        if source is None or source.type != 'ARMATURE' or not all(name in source.data.bones and
                (source.data.bones[name].head_local - rig.data.bones[name].head_local).length < .005
                for name in required):
            continue
        if not all(f'{side}_foot_JNT' in obj.vertex_groups for side in SIDES):
            continue
        # Mesh con của rig sao chép đôi khi vẫn trỏ về bộ xương gốc.
        meshes.append(obj)
        links.append(modifier)
    return meshes, links


def measure_feet(rig, meshes, unit):
    feet = {}
    for side in SIDES:
        sign = 1 if side == 'l' else -1
        name = f'{side}_foot_JNT'
        toe_name = f'{side}_toebase_JNT'
        foot = rig.pose.bones[name]
        sole_samples = []
        for mesh in meshes:
            transform = rig.matrix_world.inverted() @ mesh.matrix_world
            group_ids = {group.index for group in mesh.vertex_groups if group.name in (name, toe_name)}
            if group_ids:
                sole_samples.extend((transform @ v.co).y for v in mesh.data.vertices
                                    if any(g.group in group_ids and g.weight > .45 for g in v.groups))
        sole = min(sole_samples, default=rig.data.bones[toe_name].head_local.y)
        target = Vector((23 * unit * sign, foot.bone.head_local.y - sole, 0))
        rotation = Quaternion(UP, radians(8 * sign)) @ foot.bone.matrix_local.to_quaternion()
        feet[side] = target, rotation
    return feet


# frame, độ cao hông, vị trí hông trước/sau, nửa độ rộng cổ tay,
# độ cao và độ tiến của cổ tay so với vai. Đơn vị theo kích thước rig.
POSES = (
    (1, 88, -4, 17, -30, 22),
    (14, 84, -2, 12.5, 24, 19),
    (24, 82.5, -1, 12, 21, 20),
    (29, 93, 2, 11.2, 40.5, 26.5),
    (33, 94, 2, 12, 41, 26.5),
    (45, 88, -4, 17, -30, 22),
)


def pose_values(frame):
    for before, after in zip(POSES, POSES[1:]):
        if frame <= after[0]:
            influence = smooth(before[0], after[0], frame)
            return [a + (b - a) * influence for a, b in zip(before[1:], after[1:])]
    return POSES[-1][1:]


def set_hand(bones, rest, side, raise_hands, extend):
    sign = 1 if side == 'l' else -1
    inward = -LATERAL * sign
    hand = bones[f'{side}_hand_JNT']
    forearm = bones[f'{side}_forearm_JNT']
    forearm_axis = (hand.head - forearm.head).normalized()
    along_reach = (UP * .84 + FORWARD * (.39 + .17 * extend) + inward * .22).normalized()
    along = forearm_axis.lerp(along_reach, raise_hands).normalized()
    palm = inward.lerp((inward * .63 + UP * .66 + FORWARD * .48).normalized(), raise_hands)
    radial = palm.cross(along).normalized() * sign
    if radial.length < 0.001:
        radial = along.orthogonal()
    palm = along.cross(radial) * sign

    index = rest[f'{side}_handIndex1_JNT']
    pinky = rest[f'{side}_handPinky1_JNT']
    rest_radial = index - pinky
    rest_along = rest[f'{side}_handMiddle1_JNT'] - rest[hand.name]

    current_radial = forearm.matrix.to_3x3() @ (forearm.bone.matrix_local.to_3x3().inverted() @ rest_radial)
    twist = (basis(forearm_axis, radial) @ basis(forearm_axis, current_radial).transposed()).to_quaternion()
    if twist.w < 0:
        twist.negate()
    apply_rotation(forearm, Quaternion().slerp(twist, 0.65))

    hand_transform = hand.matrix.to_3x3() @ hand.bone.matrix_local.to_3x3().inverted()
    delta = basis(along, radial) @ basis(hand_transform @ rest_along, hand_transform @ rest_radial).transposed()
    apply_rotation(hand, delta.to_quaternion())

    for finger in FINGERS:
        names = finger_names(side, finger)
        spread = {'Index': .12, 'Middle': .045, 'Ring': -.055, 'Pinky': -.15}.get(finger, 0)
        for index, name in enumerate(names):
            if finger == 'Thumb':
                direction = (along * (.65 + .38 * index) + radial * (.62 - .14 * index)
                             + palm * (.13 + .11 * index))
            else:
                bend = (18, 32, 42)[index] * (1 - raise_hands) + (10, 24, 32)[index] * raise_hands
                bend *= 1 - .73 * extend
                direction = (along * cos(radians(bend)) + palm * sin(radians(bend))
                             + radial * spread * raise_hands)
            if index < 2:
                rest_direction = rest[names[index + 1]] - rest[name]
            else:
                rest_direction = rest[name] - rest[names[index - 1]]
            aim(bones[name], rest_direction, direction)


def build_pose(rig, rest, feet, unit, frame):
    bones = rig.pose.bones
    for bone in bones:
        bone.matrix_basis = Matrix.Identity(4)

    hip_y, hip_z, hand_width, hand_y, hand_z = pose_values(frame)
    load = smooth(1, 24, frame) * (1 - smooth(24, 30, frame))
    raised = smooth(1, 14, frame) * (1 - smooth(33, 45, frame))
    extend = smooth(24, 30, frame) * (1 - smooth(34, 43, frame))
    hips = bones['hips_JNT']
    hips.location = hips.bone.matrix_local.to_3x3().inverted() @ (Vector((0, hip_y, hip_z)) * unit - rest[hips.name])
    bpy.context.view_layer.update()

    apply_rotation(hips, Quaternion(LATERAL, radians(8 + 5 * load - 4 * extend)))
    apply_rotation(bones['spine1_JNT'], Quaternion(LATERAL, radians(-3 - 4 * load)))
    head = bones['head_JNT']
    head_transform = head.matrix.to_3x3() @ head.bone.matrix_local.to_3x3().inverted()
    gaze = Vector((0, .06 + .40 * raised, 1))
    apply_rotation(head, (head_transform @ FORWARD).rotation_difference(gaze))

    for side in SIDES:
        sign = 1 if side == 'l' else -1
        leg = tuple(f'{side}_{part}_JNT' for part in ('upleg', 'leg', 'foot'))
        ankle, orientation = feet[side]
        solve_limb(bones, rest, leg, ankle, FORWARD + LATERAL * (.13 * sign))
        foot = bones[leg[-1]]
        apply_rotation(foot, orientation @ foot.matrix.to_quaternion().inverted())

    shoulders = (bones['l_arm_JNT'].head + bones['r_arm_JNT'].head) * .5
    for side in SIDES:
        sign = 1 if side == 'l' else -1
        arm = tuple(f'{side}_{part}_JNT' for part in ('arm', 'forearm', 'hand'))
        target = shoulders + Vector((hand_width * sign, hand_y, hand_z)) * unit
        elbow_pole = (LATERAL * (.66 * sign) - FORWARD * .70).lerp(
            LATERAL * (.93 * sign) + FORWARD * .22 - UP * .32, raised)
        solve_limb(bones, rest, arm, target, elbow_pole)
        set_hand(bones, rest, side, raised, extend)


def collect_keys(rig, rest, feet, unit):
    bones = rig.pose.bones
    saved_pose = {bone.name: bone.matrix_basis.copy() for bone in bones}
    anim = rig.animation_data_create()
    old_action, old_slot, old_nla = anim.action, anim.action_slot, anim.use_nla
    rotation_property = {}
    for bone in bones:
        rotation_property[bone.name] = {'QUATERNION': 'rotation_quaternion',
                                        'AXIS_ANGLE': 'rotation_axis_angle'}.get(bone.rotation_mode, 'rotation_euler')
    samples = {(bone.name, prop): [] for bone in bones
               for prop in ('location', rotation_property[bone.name], 'scale')}
    try:
        anim.use_nla = False
        anim.action = None
        for frame in range(1, FRAME_COUNT + 1):
            build_pose(rig, rest, feet, unit, frame)
            for (name, prop), values in samples.items():
                bone = bones[name]
                value = tuple(bone.rotation_axis_angle) if prop == 'rotation_axis_angle' else getattr(bone, prop).copy()
                if prop == 'rotation_quaternion':
                    value.normalize()
                    if values and value.dot(values[-1]) < 0:
                        value.negate()
                elif prop == 'rotation_euler' and values:
                    value.make_compatible(values[-1])
                values.append(value)
    finally:
        anim.action = old_action
        if old_action is not None:
            anim.action_slot = old_slot
        anim.use_nla = old_nla
        for name, matrix in saved_pose.items():
            bones[name].matrix_basis = matrix
        bpy.context.view_layer.update()
    return samples


def create_action(rig, samples):
    action = bpy.data.actions.new(ACTION_NAME)
    try:
        slot = action.slots.new('OBJECT', rig.name)
        layer = action.layers.new('Overhead Set')
        strip = layer.strips.new(type='KEYFRAME')
        bag = strip.channelbag(slot, ensure=True)
        for (name, prop), values in samples.items():
            path = rig.pose.bones[name].path_from_id(prop)
            for index in range(len(values[0])):
                curve = bag.fcurves.new(path, index=index, group_name=name)
                curve.keyframe_points.add(FRAME_COUNT)
                for frame, (point, value) in enumerate(zip(curve.keyframe_points, values), start=1):
                    point.co = frame, value[index]
                    point.interpolation = 'LINEAR'
                curve.update()
        for name, frame in (('BallContact', CONTACT_FRAME), ('BallRelease', RELEASE_FRAME)):
            action.pose_markers.new(name).frame = frame
        action.use_fake_user = True
        action['overhead_set_rig'] = rig.name
    except Exception:
        bpy.data.actions.remove(action)
        raise
    return action, slot


def main():
    scene = bpy.context.scene
    rig = bpy.context.view_layer.objects.get(RIG_NAME)
    if rig is None or rig.type != 'ARMATURE':
        raise RuntimeError(f'Không tìm thấy rig {RIG_NAME}. Chạy trong file Blender có nhân vật này.')
    anim = rig.animation_data_create()
    if anim.use_tweak_mode:
        raise RuntimeError('Thoát Tweak Mode trong NLA rồi chạy lại.')
    required = {'hips_JNT', 'spine1_JNT', 'head_JNT'}
    for side in SIDES:
        required.update(f'{side}_{part}_JNT' for part in ('arm', 'forearm', 'hand', 'upleg', 'leg', 'foot', 'toebase'))
        for finger in FINGERS:
            required.update(finger_names(side, finger))
    if not required.issubset(rig.pose.bones.keys()):
        raise RuntimeError(f'Rig {RIG_NAME} có tên xương khác kiểu mannequin đang dùng.')
    constrained = [name for name in sorted(required)
                   if any(not item.mute and item.influence > 0 for item in rig.pose.bones[name].constraints)]
    if constrained:
        raise RuntimeError('Constraint đang điều khiển xương: ' + ', '.join(constrained[:4]))

    action = anim.action
    meshes, links = find_meshes(scene, rig, required)
    if action is None or action.get('overhead_set_rig') != rig.name:
        previous = next((item for item in bpy.data.actions
                         if item.get('overhead_set_rig') == rig.name and tuple(item.frame_range) == (1, FRAME_COUNT)
                         and len(item.slots) == 1 and item.slots[0].identifier == 'OB' + rig.name), None)
        if previous is None:
            rest = {bone.name: bone.bone.head_local.copy() for bone in rig.pose.bones}
            unit = (rest['hips_JNT'].y - rest['l_foot_JNT'].y) / 93.1
            feet = measure_feet(rig, meshes, unit)
            samples = collect_keys(rig, rest, feet, unit)
            action, slot = create_action(rig, samples)
        else:
            action, slot = previous, previous.slots[0]
        if anim.action is not None:
            anim.action.use_fake_user = True
        anim.action = action
        anim.action_slot = slot
    if anim.action != action or anim.action_slot is None:
        raise RuntimeError('Đã tạo action nhưng Blender chưa gán được slot cho Armature.006.')
    for modifier in links:
        modifier.object = rig
    anim.action_blend_type = 'REPLACE'
    anim.action_influence = 1.0

    scene.render.fps, scene.render.fps_base = 60, 1
    scene.frame_end = max(scene.frame_end, FRAME_COUNT)
    scene.frame_set(CONTACT_FRAME)
    message = f'{action.name} trên {rig.name}: 45 frame / 60 fps, BallRelease ở frame 29.'
    print(message)
    if links:
        print('Đã nối lại mesh con với Armature.006.')
    if not meshes:
        print('Action đã gán cho xương. Chưa thấy mesh dùng Armature.006.')
    detail = 'Đã nối lại mesh con với Armature.006.' if links else ''
    if not meshes:
        detail = 'Chưa thấy mesh gắn với rig. Kiểm tra mục Armature Modifier.'
    show_message('Đã gán Overhead Set', message, 'INFO', detail)


def show_message(title, message, icon, detail=''):
    if bpy.app.background or not bpy.context.window:
        return

    def draw(self, _context):
        self.layout.label(text=message)
        if detail:
            self.layout.label(text=detail)

    bpy.context.window_manager.popup_menu(draw, title=title, icon=icon)


try:
    main()
except Exception as error:
    show_message('Chưa tạo được Overhead Set', str(error), 'ERROR')
    raise


