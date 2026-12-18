import bpy
from mathutils import Euler


# Procedural volleyball shuffle-left animation.
# Expected armature and bone names come from skeleton.json.
ARMATURE_NAME = "Armature"
ACTION_NAME = "shuffle_left_in_place"
FRAME_START = 1
FRAME_END = 55
FPS = 60

# No root translation is animated here. Unity can drive the character's
# horizontal movement separately while this action supplies only the pose.
LEFT_SIGN = -1.0


def bone(armature, name):
    result = armature.pose.bones.get(name)
    if result is None:
        raise RuntimeError(f"Missing pose bone: {name}")
    return result


def set_pose(armature, frame, *, root_x, hip_z, knee_left, knee_right,
             ankle_left, ankle_right, torso_y, arm_y, arm_z):
    """Set a readable ready-position pose and keyframe it."""
    scene = bpy.context.scene
    scene.frame_set(frame)

    hips = bone(armature, "hips_JNT")
    spine = bone(armature, "spine_JNT")
    spine1 = bone(armature, "spine1_JNT")
    spine2 = bone(armature, "spine2_JNT")

    l_upleg = bone(armature, "l_upleg_JNT")
    l_leg = bone(armature, "l_leg_JNT")
    l_foot = bone(armature, "l_foot_JNT")
    r_upleg = bone(armature, "r_upleg_JNT")
    r_leg = bone(armature, "r_leg_JNT")
    r_foot = bone(armature, "r_foot_JNT")

    l_arm = bone(armature, "l_arm_JNT")
    l_forearm = bone(armature, "l_forearm_JNT")
    r_arm = bone(armature, "r_arm_JNT")
    r_forearm = bone(armature, "r_forearm_JNT")

    # Intentionally do not keyframe armature.location. This is an in-place
    # animation; Unity should control the character's horizontal movement.

    # Pose bones use quaternion rotation, matching skeleton.json.
    # X = forward/back tilt, Y = lateral lean, Z = twist/foot direction.
    hips.rotation_mode = "XYZ"
    hips.rotation_euler = Euler((0.0, hip_z, 0.0), "XYZ")
    spine.rotation_mode = "XYZ"
    spine.rotation_euler = Euler((torso_y, 0.0, 0.0), "XYZ")
    spine1.rotation_mode = "XYZ"
    spine1.rotation_euler = Euler((torso_y * 0.45, 0.0, 0.0), "XYZ")
    spine2.rotation_mode = "XYZ"
    spine2.rotation_euler = Euler((torso_y * 0.25, 0.0, 0.0), "XYZ")

    # Bent knees and feet kept low for a volleyball ready stance.
    l_upleg.rotation_mode = "XYZ"
    l_upleg.rotation_euler = Euler((knee_left * 0.45, 0.0, -0.04), "XYZ")
    l_leg.rotation_mode = "XYZ"
    l_leg.rotation_euler = Euler((knee_left, 0.0, 0.0), "XYZ")
    l_foot.rotation_mode = "XYZ"
    l_foot.rotation_euler = Euler((ankle_left, 0.0, 0.0), "XYZ")

    r_upleg.rotation_mode = "XYZ"
    r_upleg.rotation_euler = Euler((knee_right * 0.45, 0.0, 0.04), "XYZ")
    r_leg.rotation_mode = "XYZ"
    r_leg.rotation_euler = Euler((knee_right, 0.0, 0.0), "XYZ")
    r_foot.rotation_mode = "XYZ"
    r_foot.rotation_euler = Euler((ankle_right, 0.0, 0.0), "XYZ")

    # Arms stay in front, ready to receive the ball.
    l_arm.rotation_mode = "XYZ"
    l_arm.rotation_euler = Euler((arm_y, 0.0, -arm_z), "XYZ")
    l_forearm.rotation_mode = "XYZ"
    l_forearm.rotation_euler = Euler((-0.75, 0.0, -0.12), "XYZ")
    r_arm.rotation_mode = "XYZ"
    r_arm.rotation_euler = Euler((arm_y, 0.0, arm_z), "XYZ")
    r_forearm.rotation_mode = "XYZ"
    r_forearm.rotation_euler = Euler((-0.75, 0.0, 0.12), "XYZ")

    for pb in (hips, spine, spine1, spine2, l_upleg, l_leg, l_foot,
               r_upleg, r_leg, r_foot, l_arm, l_forearm, r_arm, r_forearm):
        pb.keyframe_insert("rotation_euler", frame=frame)


def build_shuffle_left():
    # Prefer the currently selected armature. This is useful when the file
    # contains both "Armature" and "Armature.002".
    armature = bpy.context.view_layer.objects.active
    if not armature or armature.type != "ARMATURE":
        armature = bpy.data.objects.get(ARMATURE_NAME)
    if armature is None or armature.type != "ARMATURE":
        raise RuntimeError(f"Armature object not found: {ARMATURE_NAME}")

    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)

    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = FRAME_START
    scene.frame_end = FRAME_END

    # Blender 5.x uses layered/slotted Actions, so the old
    # `action.fcurves.clear()` API is not available. Create a fresh action
    # and let keyframe_insert() create its curves through the active slot.
    action = bpy.data.actions.new(ACTION_NAME)
    armature.animation_data_create()
    armature.animation_data.action = action

    # Four in-place poses: ready, weight shift, opposite weight shift, recovery.
    set_pose(
        armature, 1,
        root_x=0.0,
        hip_z=0.0,
        knee_left=-0.30,
        knee_right=-0.30,
        ankle_left=0.10,
        ankle_right=-0.10,
        torso_y=0.04,
        arm_y=-0.10,
        arm_z=0.18,
    )
    set_pose(
        armature, 12,
        root_x=0.0,
        hip_z=LEFT_SIGN * -0.06,
        knee_left=-0.42,
        knee_right=-0.36,
        ankle_left=0.18,
        ankle_right=-0.12,
        torso_y=0.08,
        arm_y=-0.12,
        arm_z=0.20,
    )
    set_pose(
        armature, 28,
        root_x=0.0,
        hip_z=LEFT_SIGN * -0.10,
        knee_left=-0.23,
        knee_right=-0.48,
        ankle_left=0.04,
        ankle_right=-0.22,
        torso_y=0.12,
        arm_y=-0.08,
        arm_z=0.24,
    )
    set_pose(
        armature, 42,
        root_x=0.0,
        hip_z=LEFT_SIGN * 0.04,
        knee_left=-0.36,
        knee_right=-0.30,
        ankle_left=0.10,
        ankle_right=-0.10,
        torso_y=0.04,
        arm_y=-0.10,
        arm_z=0.18,
    )
    set_pose(
        armature, 55,
        root_x=0.0,
        hip_z=0.0,
        knee_left=-0.30,
        knee_right=-0.30,
        ankle_left=0.10,
        ankle_right=-0.10,
        torso_y=0.04,
        arm_y=-0.10,
        arm_z=0.18,
    )

    scene.frame_set(FRAME_START)
    print(f"Created action '{ACTION_NAME}' on '{armature.name}'")


if __name__ == "__main__":
    build_shuffle_left()
