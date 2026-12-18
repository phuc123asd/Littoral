"""Create a defensive left shuffle at 60 fps from Downloads/Left.json."""

import math
import runpy
from pathlib import Path

import bpy


LEFT_JSON = Path.home() / "Downloads" / "Left.json"
STEP_LENGTH_RATIO = .42  # Distance per shuffle as a fraction of leg length.
SIDES = ("Left", "Right")


def tools_folder():
    text = getattr(bpy.context, "edit_text", None) or getattr(bpy.context.space_data, "text", None)
    paths = [Path(__file__).resolve().parent, Path.cwd() / "Tools" / "Littoral",
             Path.home() / "Documents" / "unity" / "My project" / "Tools" / "Littoral"]
    if text and text.filepath:
        paths.insert(0, Path(bpy.path.abspath(text.filepath)).resolve().parent)
    folder = next((path for path in paths if (path / "SmoothBack60.py").is_file()), None)
    if folder is None:
        raise FileNotFoundError("Mở SmoothLeft60.py từ thư mục Tools/Littoral của dự án.")
    return folder


def swing_progress(phase, start, end):
    return max(0.0, min(1.0, (phase - start) / (end - start)))


def aim_bone(bone, current, target):
    pose = bone.matrix.to_quaternion()
    swing = current.rotation_difference(target)
    bone.rotation_quaternion = (bone.rotation_quaternion @ (pose.inverted() @ swing @ pose)).normalized()


def place_ankle(thigh, shin, foot, target, pole, foot_rotation):
    origin = thigh.head.copy()
    upper_length = (shin.head - origin).length
    lower_length = (foot.head - shin.head).length
    direction = (target - origin).normalized()
    distance = min((target - origin).length, (upper_length + lower_length) * .997)
    distance = max(distance, abs(upper_length - lower_length) + .001)
    along = (upper_length**2 - lower_length**2 + distance**2) / (2 * distance)
    bend = (pole - direction * pole.dot(direction)).normalized()
    knee = origin + along * direction + math.sqrt(max(0, upper_length**2 - along**2)) * bend
    ankle = origin + distance * direction

    view = bpy.context.view_layer
    aim_bone(thigh, shin.head - origin, knee - origin)
    view.update()
    aim_bone(shin, foot.head - shin.head, ankle - shin.head)
    view.update()
    foot_pose = foot.matrix.to_quaternion()
    foot.rotation_quaternion = (foot.rotation_quaternion @ (foot_pose.inverted() @ foot_rotation)).normalized()


def shape_lateral_shuffle(rig, frame_count, lead_side):
    scene = bpy.context.scene
    bones, rest = rig.pose.bones, rig.data.bones
    hips = bones["mixamorig:Hips"]
    up = (rest["mixamorig:Neck"].head_local - rest["mixamorig:Hips"].head_local).normalized()
    across = rest["mixamorig:LeftUpLeg"].head_local - rest["mixamorig:RightUpLeg"].head_local
    left = (across - up * across.dot(up)).normalized()
    travel = left if lead_side == "Left" else -left
    toes = rest["mixamorig:LeftToeBase"].head_local - rest["mixamorig:LeftFoot"].head_local
    forward = (toes - up * toes.dot(up) - left * toes.dot(left)).normalized()
    sides = SIDES if lead_side == "Left" else SIDES[::-1]
    legs = [[bones[f"mixamorig:{side}{name}"] for name in ("UpLeg", "Leg", "Foot")] for side in sides]

    scene.frame_set(1)
    hips_position = hips.head.copy()
    thigh, shin, ankle = [rest[f"mixamorig:Left{name}"].head_local for name in ("UpLeg", "Leg", "Foot")]
    leg_length = (shin - thigh).length + (ankle - shin).length
    half_stance = .27 * leg_length
    step = STEP_LENGTH_RATIO * leg_length
    foot_lift = .065 * leg_length
    feet = [leg[2] for leg in legs]
    foot_forward = [foot.head.dot(forward) for foot in feet]
    foot_rotations = [foot.matrix.to_quaternion() for foot in feet]
    ground = [foot.head.dot(up) for foot in feet]
    hip_heights = []
    for frame in range(1, frame_count + 1):
        scene.frame_set(frame)
        hip_heights.append(hips.head.dot(up))
        ground = [min(height, foot.head.dot(up)) for height, foot in zip(ground, feet)]
    hip_base = sum(hip_heights) / frame_count

    previous = {}
    for frame, source_height in enumerate(hip_heights, start=1):
        phase = ((frame - 1) % (frame_count - 1)) / (frame_count - 1)
        scene.frame_set(frame)
        # Match the low stance while keeping the Armature object stationary.
        pelvis = hips.matrix.copy()
        bob = .22 * (source_height - hip_base)
        shift = .035 * leg_length * math.sin(math.tau * (phase - .20))
        pelvis.translation = hips_position + up * (hip_base + bob - hips_position.dot(up)) + travel * shift
        hips.matrix = pelvis
        hips.keyframe_insert("location", frame=frame, group=hips.name)
        bpy.context.view_layer.update()

        for i, (thigh, shin, foot) in enumerate(legs):
            swing = swing_progress(phase, .06, .42) if i == 0 else swing_progress(phase, .50, .88)
            advance = swing * swing * (3 - 2 * swing)
            # Cancel constant travel here. Adding it back for a GIF keeps the stance foot planted.
            lateral = hips_position.dot(travel) + (1 - 2 * i) * half_stance + step * (advance - phase)
            height = ground[i] + foot_lift * math.sin(math.pi * swing)**2
            target = travel * lateral + forward * foot_forward[i] + up * height
            pole = forward + (1 - 2 * i) * .22 * travel
            place_ankle(thigh, shin, foot, target, pole, foot_rotations[i])
            for bone in (thigh, shin, foot):
                rotation = bone.rotation_quaternion.copy()
                if bone.name in previous and previous[bone.name].dot(rotation) < 0:
                    rotation.negate()
                    bone.rotation_quaternion = rotation
                previous[bone.name] = rotation
                bone.keyframe_insert("rotation_quaternion", frame=frame, group=bone.name)
    scene.frame_set(1)


def smooth_left(json_path=LEFT_JSON, rig=None):
    return smooth_lateral(json_path, "Left", rig)


def smooth_lateral(json_path, clip_name, rig=None):
    if clip_name not in SIDES:
        raise ValueError("Chọn hướng Left hoặc Right.")
    folder = tools_folder()
    smoother = runpy.run_path(str(folder / "SmoothBack60.py"))
    if rig is None:
        rig = smoother["selected_armature"](smoother["importer_script"]())
    smoother["smooth_locomotion"](json_path, clip_name, rig)
    shape_lateral_shuffle(rig, smoother["FRAME_COUNT"], clip_name)
    arms = runpy.run_path(str(folder / "AdjustBackArms.py"))
    return arms["adjust_back_arms"](rig, defensive_stance=True, clip_name=clip_name)


if __name__ == "__main__":
    smooth_left()
