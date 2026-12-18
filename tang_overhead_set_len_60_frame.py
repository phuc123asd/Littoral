"""Blender 5.3: kéo dài Overhead_Set từ 45 lên 60 frame ở 60 fps.

Mở file này trong Scripting > Text Editor > Open rồi bấm Run Script.
Chạy sau khi Armature.006 đã có action Overhead_Set.
"""

import re
from math import isfinite

import bpy


ACTION_NAME = 'Overhead_Set'
SOURCE_END = 45
TARGET_FPS = 60
TARGET_END = 60


def find_action():
    rig = bpy.context.view_layer.objects.get('Armature.006')
    action = rig.animation_data.action if rig and rig.animation_data else None
    if not action or re.sub(r'\.\d+$', '', action.name) != ACTION_NAME:
        raise RuntimeError('Hãy chọn Overhead_Set làm action đang dùng trên Armature.006.')
    return action


def retime(action):
    original_range = tuple(action.curve_frame_range)
    if original_range == (1, TARGET_END):
        return
    if original_range != (1, SOURCE_END):
        raise RuntimeError(f'{action.name} có khoảng frame {original_range}, khác bản 1–45.')

    curves = [curve for layer in action.layers for strip in layer.strips
              for slot in action.slots if (bag := strip.channelbag(slot))
              for curve in bag.fcurves]
    if not curves:
        raise RuntimeError(f'{action.name} không có kênh keyframe.')
    if any(curve.modifiers or curve.sampled_points for curve in curves):
        raise RuntimeError('Action có F-Curve Modifier hoặc Sampled Points cần kiểm tra trước.')

    def target_frame(frame):
        return 1 + round((frame - 1) * (TARGET_END - 1) / (SOURCE_END - 1))

    # Đọc tất cả kênh trước khi thay keyframe. Khớp chính xác pose ở hai mốc bóng.
    anchors = [(1, 1), (TARGET_END, SOURCE_END)]
    anchors.extend((target_frame(marker.frame), marker.frame) for marker in action.pose_markers
                   if marker.name in ('BallContact', 'BallRelease') and 1 < marker.frame < SOURCE_END)
    anchors = sorted(set(anchors))
    source_times = [1.0] * TARGET_END
    for (target_a, source_a), (target_b, source_b) in zip(anchors, anchors[1:]):
        for frame in range(target_a, target_b + 1):
            motion = (frame - target_a) / (target_b - target_a)
            source_times[frame - 1] = source_a + motion * (source_b - source_a)
    samples = [[curve.evaluate(time) for time in source_times] for curve in curves]
    if not all(isfinite(value) for values in samples for value in values):
        raise RuntimeError('Có giá trị keyframe không hợp lệ trong action.')

    for curve, values in zip(curves, samples):
        keys = curve.keyframe_points
        keys.clear()
        keys.add(TARGET_END)
        for frame, (key, value) in enumerate(zip(keys, values), start=1):
            key.co = frame, value
            key.interpolation = 'LINEAR'
        curve.update()
    if action.use_frame_range:
        action.frame_start, action.frame_end = 1, TARGET_END
    for marker in action.pose_markers:
        if 1 <= marker.frame <= SOURCE_END:
            marker.frame = target_frame(marker.frame)


def main():
    scene = bpy.context.scene
    action = find_action()
    retime(action)
    scene.render.fps = TARGET_FPS
    scene.render.fps_base = 1
    scene.frame_end = max(scene.frame_end, TARGET_END)
    contact = action.pose_markers.get('BallContact')
    scene.frame_set(contact.frame if contact else 32)

    rig = bpy.context.view_layer.objects.active
    anim = rig.animation_data if rig else None
    if bpy.context.screen and anim and anim.action == action:
        for area in bpy.context.screen.areas:
            if area.type == 'DOPESHEET_EDITOR' and area.spaces.active.mode == 'ACTION':
                area.spaces.active.dopesheet.show_only_selected = False
                area.tag_redraw()

    message = f'{action.name} đã có keyframe 1–{TARGET_END} ở {TARGET_FPS} fps.'
    print(message)
    if not bpy.app.background and bpy.context.window:
        def draw(self, _context):
            self.layout.label(text=message)

        bpy.context.window_manager.popup_menu(draw, title='Overhead Set đã có 60 frame', icon='INFO')


main()
