"""Blender 5.x: open this .py in the Text Editor and run it on the Athlete rig.
The input is Back.json in Downloads. A new 90-frame Action is created at 60 fps.
"""

import bisect
import json
import math
from pathlib import Path
import runpy

import bpy


BACK_JSON = Path.home() / "Downloads" / "Back.json"
FPS = 60
FRAME_COUNT = 90
SEAM_SECONDS = 0.12
LEG_BONES = ("UpLeg", "Leg", "Foot", "Toe")


def importer_script():
    project_tools = Path.home() / "Documents" / "unity" / "My project" / "Tools" / "Littoral"
    folders = [Path.cwd() / "Tools" / "Littoral", project_tools]
    if globals().get("__file__"):
        folders.insert(0, Path(__file__).resolve().parent)
    text = getattr(bpy.context.space_data, "text", None)
    if text and text.filepath:
        folders.insert(0, Path(bpy.path.abspath(text.filepath)).resolve().parent)
    for folder in folders:
        script = folder / "ImportUnityAnimation.py"
        if script.is_file():
            return script
    raise FileNotFoundError("Không tìm thấy ImportUnityAnimation.py. Mở SmoothBack60.py trực tiếp từ Tools/Littoral.")


def selected_armature(importer):
    obj = bpy.context.object
    if obj and obj.type == "ARMATURE":
        return obj
    rig = obj.find_armature() if obj and obj.type == "MESH" else None
    if rig is not None:
        return rig
    armatures = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if not armatures:
        fbx = importer.parents[2] / "Assets" / "Littoral" / "Characters" / "Athlete.fbx"
        bpy.ops.import_scene.fbx(filepath=str(fbx), automatic_bone_orientation=False, use_anim=False)
        armatures = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if len(armatures) == 1:
        return armatures[0]
    raise ValueError("Có nhiều Armature trong cảnh. Chọn rig Athlete hoặc mesh của nó rồi chạy lại.")


def smooth_back(json_path=BACK_JSON, rig=None):
    return smooth_locomotion(json_path, "Back", rig)


def smooth_locomotion(json_path, clip_name, rig=None, start_phase=0.0):
    path = Path(json_path).expanduser().resolve()
    data = json.loads(path.read_text(encoding="utf-8"))
    if data.get("source") != f"Assets/Littoral/Animations/{clip_name}.anim":
        raise ValueError(f"Chọn JSON gốc xuất từ clip {clip_name} trong Unity.")
    duration = float(data["duration"])
    if not math.isfinite(duration) or duration <= 2 / FPS:
        raise ValueError(f"Thời lượng {clip_name}.json không hợp lệ.")
    source_times = [float(frame["time"]) for frame in data["frames"]]
    if (not source_times or not all(map(math.isfinite, source_times))
            or abs(source_times[0]) > 0.00001 or abs(source_times[-1] - duration) > 0.00001
            or any(a >= b for a, b in zip(source_times, source_times[1:]))):
        raise ValueError(f"Timestamp trong {clip_name}.json không hợp lệ.")
    if not 0 <= start_phase < 1 or (start_phase and not data.get("loop")):
        raise ValueError("Điểm bắt đầu lệch pha chỉ dùng cho Action lặp.")

    importer = importer_script()
    if bpy.context.object is not None and bpy.context.object.mode != "OBJECT":
        raise ValueError("Chuyển Blender về Object Mode rồi chạy lại.")
    rig = rig if rig is not None else selected_armature(importer)
    scene = bpy.context.scene
    source_action = runpy.run_path(str(importer))["import_animation"](path, rig)
    source_action.use_fake_user = True

    bones = [rig.pose.bones[record["name"]] for record in data["bones"]]
    samples = []
    for time in source_times:
        frame = 1 + time * FPS
        scene.frame_set(int(frame), subframe=frame % 1)
        samples.append([(bone.location.copy(), bone.rotation_quaternion.normalized(), bone.scale.copy())
                        for bone in bones])

    def pose_at(time):
        right = bisect.bisect_right(source_times, time)
        if right == 0:
            return samples[0]
        if right == len(samples):
            return samples[-1]
        left = right - 1
        weight = (time - source_times[left]) / (source_times[right] - source_times[left])
        return [(p.lerp(q, weight), r.slerp(s, weight), a.lerp(b, weight))
                for (p, r, a), (q, s, b) in zip(samples[left], samples[right])]

    action = bpy.data.actions.new(f"{clip_name}_Smooth_{FRAME_COUNT}f_{FPS}fps")
    rig.animation_data.action = action
    action.use_fake_user = True
    action["unity_source"] = data["source"]
    action["unity_source_json"] = str(path)
    action["unity_loop"] = bool(data.get("loop"))
    seam_window = min(SEAM_SECONDS, duration / 4)
    previous_rotations = [None] * len(bones)

    for frame in range(1, FRAME_COUNT + 1):
        phase = (frame - 1) / (FRAME_COUNT - 1)
        if start_phase:
            phase = (phase + start_phase) % 1
        time = duration * phase
        scene.frame_set(frame)
        current = pose_at(time)
        before = pose_at(time - 1 / FPS)
        after = pose_at(time + 1 / FPS)
        if action["unity_loop"]:
            phase = min(1.0, min(time, duration - time) / seam_window)
            seam_weight = 1 - phase * phase * (3 - 2 * phase)
        else:
            seam_weight = 0

        for i, bone in enumerate(bones):
            location, rotation, scale = current[i]
            is_hip = bone.name == "mixamorig:Hips"
            # Preserve the push-off and foot timing with a lighter leg filter.
            strength = 0.22 if bone.name.endswith(LEG_BONES) else 0.5
            rotation = rotation.slerp(before[i][1].slerp(after[i][1], 0.5), strength)
            if is_hip:
                location = location.lerp(before[i][0].lerp(after[i][0], 0.5), 0.35)
            if seam_weight:
                first_pos, first_rot, first_scale = samples[0][i]
                last_pos, last_rot, last_scale = samples[-1][i]
                rotation = rotation.slerp(first_rot.slerp(last_rot, 0.5), seam_weight)
                location = location.lerp(first_pos.lerp(last_pos, 0.5), seam_weight)
                scale = scale.lerp(first_scale.lerp(last_scale, 0.5), seam_weight)
            previous = previous_rotations[i]
            if previous is not None and previous.dot(rotation) < 0:
                rotation.negate()
            previous_rotations[i] = rotation
            bone.location, bone.rotation_quaternion, bone.scale = location, rotation, scale
            for channel in ("location", "rotation_quaternion", "scale"):
                bone.keyframe_insert(channel, frame=frame, group=bone.name)

    for layer in action.layers:
        for strip in layer.strips:
            for curve in strip.channelbag(rig.animation_data.action_slot).fcurves:
                for key in curve.keyframe_points:
                    key.interpolation = "LINEAR"

    scene.frame_start, scene.frame_end = 1, FRAME_COUNT
    scene.frame_set(1)
    print(f"{action.name}: frames 1–{FRAME_COUNT}, {FPS} fps")
    return action


if __name__ == "__main__":
    smooth_back()
