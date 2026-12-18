import bpy
import json
import os


ARMATURE_NAME = "Armature.001"
OUTPUT_PATH = os.path.expanduser("~/Downloads/Armature.001_animation_structure.json")


def vec3(value):
    return [round(float(v), 6) for v in value]


def keyframe_data(fcurve):
    result = []
    for key in fcurve.keyframe_points:
        result.append({
            "frame": round(float(key.co.x), 4),
            "value": round(float(key.co.y), 6),
            "interpolation": key.interpolation,
            "handle_left_type": key.handle_left_type,
            "handle_right_type": key.handle_right_type,
        })
    return result


def fcurve_data(fcurve):
    return {
        "data_path": fcurve.data_path,
        "array_index": int(fcurve.array_index),
        "group": fcurve.group.name if fcurve.group else None,
        "keyframes": keyframe_data(fcurve),
    }


def collect_fcurves(action):
    """Support both legacy Actions and Blender 4.x/5.x slotted Actions."""
    curves = []

    # Blender versions with the legacy Action API.
    legacy_curves = getattr(action, "fcurves", None)
    if legacy_curves is not None:
        return [fcurve_data(curve) for curve in legacy_curves]

    # Blender 5.x layered/slotted Action API.
    for layer in getattr(action, "layers", []):
        for strip in getattr(layer, "strips", []):
            for slot in getattr(action, "slots", []):
                try:
                    channelbag = strip.channelbag(slot)
                except Exception:
                    channelbag = None
                if channelbag is None:
                    continue
                for curve in getattr(channelbag, "fcurves", []):
                    item = fcurve_data(curve)
                    item["layer"] = layer.name
                    item["strip"] = strip.name
                    item["slot"] = slot.name
                    curves.append(item)
    return curves


def collect_nla(armature):
    tracks = []
    animation_data = armature.animation_data
    if animation_data is None:
        return tracks
    for track in animation_data.nla_tracks:
        strips = []
        for strip in track.strips:
            strips.append({
                "name": strip.name,
                "action": strip.action.name if strip.action else None,
                "frame_start": float(strip.frame_start),
                "frame_end": float(strip.frame_end),
                "action_frame_start": float(strip.action_frame_start),
                "action_frame_end": float(strip.action_frame_end),
                "blend_type": strip.blend_type,
                "extrapolation": strip.extrapolation,
                "influence": float(strip.influence),
                "mute": bool(strip.mute),
            })
        tracks.append({"name": track.name, "mute": bool(track.mute), "strips": strips})
    return tracks


def write_animation_structure():
    armature = bpy.data.objects.get(ARMATURE_NAME)
    if armature is None or armature.type != "ARMATURE":
        raise RuntimeError(f"Không tìm thấy armature: {ARMATURE_NAME}")

    scene = bpy.context.scene
    animation_data = armature.animation_data
    active_action = animation_data.action if animation_data else None

    bones = []
    for bone in armature.data.bones:
        bones.append({
            "name": bone.name,
            "parent": bone.parent.name if bone.parent else None,
            "children": [child.name for child in bone.children],
            "use_deform": bool(bone.use_deform),
            "head": vec3(bone.head_local),
            "tail": vec3(bone.tail_local),
            "length": round(float(bone.length), 6),
        })

    actions = []
    for action in bpy.data.actions:
        users = [obj.name for obj in bpy.data.objects
                 if obj.animation_data and obj.animation_data.action == action]
        if action == active_action or users:
            actions.append({
                "name": action.name,
                "users": users,
                "frame_start": float(action.frame_start),
                "frame_end": float(action.frame_end),
                "fcurves": collect_fcurves(action),
            })

    output = {
        "armature": armature.name,
        "object_type": armature.type,
        "scene_fps": scene.render.fps / scene.render.fps_base,
        "scene_frame_start": scene.frame_start,
        "scene_frame_end": scene.frame_end,
        "active_action": active_action.name if active_action else None,
        "bones": bones,
        "actions": actions,
        "nla_tracks": collect_nla(armature),
    }

    with open(OUTPUT_PATH, "w", encoding="utf-8") as file:
        json.dump(output, file, ensure_ascii=False, indent=2)

    print(f"Đã ghi cấu trúc animation vào: {OUTPUT_PATH}")
    print(f"Active action: {output['active_action']}")
    print(f"Số bone: {len(bones)} | Số action: {len(actions)}")


if __name__ == "__main__":
    write_animation_structure()
