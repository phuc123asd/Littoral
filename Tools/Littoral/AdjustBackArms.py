"""Angle the upper arms forward on the active 90-frame Back Action."""

import math
import bpy
from mathutils import Quaternion


def adjust_back_arms(rig=None, biceps_up=False, defensive_stance=False, *, clip_name="Back"):
    scene = bpy.context.scene
    source_path = f"Assets/Littoral/Animations/{clip_name}.anim"
    if rig is None:
        obj = bpy.context.object
        if obj and obj.type == "ARMATURE":
            rig = obj
        elif obj and obj.type == "MESH":
            rig = obj.find_armature()
        if rig is None:
            candidates = [o for o in scene.objects if o.type == "ARMATURE" and o.animation_data
                          and o.animation_data.action
                          and o.animation_data.action.get("unity_source") == source_path]
            if len(candidates) == 1:
                rig = candidates[0]
    if rig is None or not rig.animation_data or not rig.animation_data.action:
        raise ValueError(f"Chọn rig Athlete đang phát Action {clip_name} 90 frame.")
    animation = rig.animation_data
    source = animation.action
    if (source.get("unity_source") != source_path
            or tuple(source.frame_range) != (1, 90)
            or any(not track.mute for track in animation.nla_tracks)):
        raise ValueError(f"Chọn Action {clip_name} 1–90 đang dùng trực tiếp trên rig Athlete.")

    names = ["mixamorig:LeftArm", "mixamorig:RightArm"]
    arms = [rig.pose.bones[name] for name in names]
    elbows = [rig.pose.bones[arm.name.replace("Arm", "ForeArm")] for arm in arms]
    hands = [rig.pose.bones[arm.name.replace("Arm", "Hand")] for arm in arms]
    rest = rig.data.bones
    up = (rest["mixamorig:Neck"].head_local - rest["mixamorig:Hips"].head_local).normalized()
    toe_direction = sum((rest[f"mixamorig:{side}ToeBase"].head_local
                         - rest[f"mixamorig:{side}Foot"].head_local for side in ("Left", "Right")),
                        up * 0)
    forward = (toe_direction - up * toe_direction.dot(up)).normalized()
    slot = animation.action_slot
    if slot is None:
        raise ValueError(f"Action {clip_name} chưa gắn với rig Athlete.")
    channels = arms + elbows if biceps_up or defensive_stance else arms
    paths = [bone.path_from_id("rotation_quaternion") for bone in channels]
    sources = [curve for layer in source.layers for strip in layer.strips
               if (bag := strip.channelbag(slot)) for curve in bag.fcurves if curve.data_path in paths]
    if len(sources) != 4 * len(paths) or any([round(k.co.x, 4) for k in curve.keyframe_points] != list(range(1, 91))
                                for curve in sources):
        raise ValueError(f"Action {clip_name} cần có đủ key xoay cho hai cánh tay trên từ frame 1 đến 90.")

    saved_frame = scene.frame_current
    saved_subframe = scene.frame_subframe
    previous = [None] * len(paths)
    if biceps_up or defensive_stance:
        biceps_axes = []
        for arm, elbow in zip(arms, elbows):
            axis = (elbow.bone.head_local - arm.bone.head_local).normalized()
            front = (forward - axis * forward.dot(axis)).normalized()
            biceps_axes.append(arm.bone.matrix_local.to_quaternion().inverted() @ front)
    samples = []
    try:
        for frame in range(1, 91):
            scene.frame_set(frame)
            rotations = []
            forearm_rotations = []
            for i, (arm, elbow) in enumerate(zip(arms, elbows)):
                direction = (elbow.head - arm.head).normalized()
                pose_rotation = arm.matrix.to_quaternion()
                if defensive_stance:
                    outward = up.cross(forward).normalized()
                    if outward.dot(arm.head - arms[1 - i].head) < 0:
                        outward.negate()
                    # Keep some of the original swing while tucking the elbow and moving it forward.
                    aim = (-0.90 * up + (0.36 + 0.28 * direction.dot(forward)) * forward
                           + (0.09 + 0.24 * max(0, direction.dot(outward))) * outward).normalized()
                    new_direction = direction.lerp(aim, 0.82).normalized()
                    swing = direction.rotation_difference(new_direction)
                    face = swing @ (pose_rotation @ biceps_axes[i])
                    face = (face - new_direction * face.dot(new_direction)).normalized()
                    front = forward - new_direction * forward.dot(new_direction)
                    angle = math.atan2(new_direction.dot(face.cross(front)), face.dot(front))
                    delta = Quaternion(new_direction, angle) @ swing

                    # Aim the forearm down and forward so the hands stay open in front.
                    fore_direction = (hands[i].head - elbow.head).normalized()
                    fore_aim = (0.78 * forward - 0.60 * up - 0.06 * outward).normalized()
                    fore_delta = fore_direction.rotation_difference(fore_direction.lerp(fore_aim, 0.65).normalized())
                    forearm = elbow.matrix.to_quaternion()
                    forearm_rotations.append((elbow.rotation_quaternion @
                                              (forearm.inverted() @ delta.inverted() @ fore_delta @ forearm)).normalized())
                elif biceps_up:
                    front = pose_rotation @ biceps_axes[i]
                    current = (front - direction * front.dot(direction)).normalized()
                    upward = (up - direction * up.dot(direction)).normalized()
                    angle = math.atan2(direction.dot(current.cross(upward)), current.dot(upward))
                    limit = math.radians(28)
                    delta = Quaternion(direction, max(-limit, min(limit, angle)))
                    forearm = elbow.matrix.to_quaternion()
                    # Cancel upper-arm twist at the elbow to keep the wrist and hand pose.
                    forearm_rotations.append((elbow.rotation_quaternion @
                                              (forearm.inverted() @ delta.inverted() @ forearm)).normalized())
                else:
                    inward = (arms[1 - i].head - arm.head).normalized()
                    target = (direction + 0.24 * forward + 0.10 * up + 0.07 * inward).normalized()
                    delta = direction.rotation_difference(target)
                rotation = (arm.rotation_quaternion @
                            (pose_rotation.inverted() @ delta @ pose_rotation)).normalized()
                rotations.append(rotation)
            rotations.extend(forearm_rotations)
            for i, rotation in enumerate(rotations):
                if previous[i] is not None and previous[i].dot(rotation) < 0:
                    rotation.negate()
                previous[i] = rotation
            samples.append(rotations)

        action = source.copy()
        if defensive_stance:
            action.name = f"{clip_name}_90f_60fps_DefensiveArms"
        else:
            suffix = "BicepsUp" if biceps_up else "ArmsForward"
            action.name = f"{clip_name}_90f_60fps_{suffix}"
        source.use_fake_user = True
        animation.action = action
        animation.action_slot = next(s for s in action.slots if s.identifier == slot.identifier)
        for layer in action.layers:
            for strip in layer.strips:
                bag = strip.channelbag(animation.action_slot)
                if bag is None:
                    continue
                for curve in bag.fcurves:
                    if curve.data_path not in paths:
                        continue
                    side = paths.index(curve.data_path)
                    for i, key in enumerate(curve.keyframe_points):
                        key.co.y = samples[i][side][curve.array_index]
                    curve.update()
        print(f"{action.name}: đã chỉnh cánh tay trên ở toàn bộ 90 frame.")
        return action
    finally:
        scene.frame_set(saved_frame, subframe=saved_subframe)


if __name__ == "__main__":
    adjust_back_arms(defensive_stance=True)
