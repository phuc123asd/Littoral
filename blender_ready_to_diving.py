import bpy

# Run inside Blender 5.x with the scene containing the two NLA strips.
ARMATURE = "Armature"
READY = "ready stance"
DIVING = "diving"
TRANSITION_FRAMES = 15
OUTPUT_ACTION = "diving_from_ready"


def find_strip(anim, name):
    matches = [
        strip
        for track in anim.nla_tracks
        for strip in track.strips
        if strip.name == name and strip.action is not None
    ]
    if len(matches) != 1:
        raise RuntimeError(f"Expected one NLA strip named {name!r}; found {len(matches)}")
    return matches[0]


def curves_for_slot(action, slot):
    if slot is None:
        raise RuntimeError(f"Action {action.name!r} has no assigned slot")
    curves = []
    for layer in action.layers:
        for strip in layer.strips:
            if strip.type == 'KEYFRAME':
                for bag in strip.channelbags:
                    if bag.slot.identifier == slot.identifier:
                        curves.extend(bag.fcurves)
    if not curves:
        raise RuntimeError(f"No curves for slot {slot.identifier} in {action.name}")
    return curves


def rest_value(fc, fallback):
    """Value of a pose channel when the bone has no keys in ready stance."""
    path = fc.data_path
    if path.endswith(".scale"):
        return 1.0
    if path.endswith(".rotation_quaternion"):
        return 1.0 if fc.array_index == 0 else 0.0
    if path.endswith(".rotation_axis_angle"):
        return 1.0 if fc.array_index == 2 else 0.0
    if path.endswith((".location", ".rotation_euler")):
        return 0.0
    return fallback


arm = bpy.data.objects.get(ARMATURE)
if arm is None or arm.type != 'ARMATURE' or arm.animation_data is None:
    raise RuntimeError("Armature or its animation data was not found")

ready = find_strip(arm.animation_data, READY)
diving = find_strip(arm.animation_data, DIVING)
if ready.action == diving.action:
    raise RuntimeError("Ready and diving unexpectedly use the same Action")
if abs(ready.frame_end - diving.frame_start) > 0.001:
    raise RuntimeError("The strips must meet at the same timeline frame")
if abs(diving.scale - 1.0) > 0.001 or diving.repeat != 1.0 or diving.use_reverse:
    raise RuntimeError("Diving strip must have scale=1, repeat=1, and not be reversed")

ready_curves = {
    (fc.data_path, fc.array_index): fc
    for fc in curves_for_slot(ready.action, ready.action_slot)
}
old_action = diving.action
old_slot_id = diving.action_slot.identifier
old_start = diving.action_frame_start
old_end = diving.action_frame_end
ready_last = ready.action_frame_end

if old_end <= old_start or TRANSITION_FRAMES < 2:
    raise RuntimeError("Invalid action range or transition duration")

# A copy preserves the imported diving Action and all its original keys.
new_action = old_action.copy()
new_action.name = OUTPUT_ACTION
new_slot = next(
    (slot for slot in new_action.slots if slot.identifier == old_slot_id), None
)
if new_slot is None:
    raise RuntimeError("Copied Action lost the diving slot")

matched = 0
unmatched = []
for fc in curves_for_slot(new_action, new_slot):
    key = (fc.data_path, fc.array_index)
    original_first_value = fc.evaluate(old_start)
    source = ready_curves.get(key)
    first_value = (
        source.evaluate(ready_last)
        if source else rest_value(fc, original_first_value)
    )
    if source:
        matched += 1
    else:
        unmatched.append(key)

    # Move every original diving key forward in the copied Action.
    for point in fc.keyframe_points:
        point.co.x += TRANSITION_FRAMES
        point.handle_left.x += TRANSITION_FRAMES
        point.handle_right.x += TRANSITION_FRAMES

    # First pose exactly matches ready's final keyed pose on shared channels.
    point = fc.keyframe_points.insert(old_start, first_value, options={'FAST'})
    point.interpolation = 'BEZIER'
    fc.update()

# Assign only this NLA strip to the new Action and its corresponding slot.
diving.action = new_action
diving.action_slot = new_slot
diving.action_frame_start = old_start
diving.action_frame_end = old_end + TRANSITION_FRAMES
diving.frame_end = diving.frame_start + (old_end - old_start) + TRANSITION_FRAMES
diving.blend_in = 0
diving.blend_out = 0
diving.extrapolation = 'NOTHING'
ready.blend_out = 0
ready.extrapolation = 'NOTHING'

bpy.context.scene.frame_end = max(
    bpy.context.scene.frame_end, int(diving.frame_end)
)
bpy.context.scene.frame_set(int(diving.frame_start))

print(f"Created {new_action.name}: {matched} matching channels")
print(f"Unmatched channels begin at rest values where possible: {unmatched}")
print(f"Transition: scene frames {diving.frame_start:g} to "
      f"{diving.frame_start + TRANSITION_FRAMES:g}")
print("Original diving Action is unchanged. Save As a new .blend after inspection.")
