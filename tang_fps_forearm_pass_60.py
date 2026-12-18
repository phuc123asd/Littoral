"""Blender 5.3: lấy mẫu lại Forearm_Pass ở 60 fps.

Mở file này trong Scripting > Text Editor > Open rồi bấm Run Script.
Chạy trên phiên bản Forearm_Pass 27 frame đang có, kể cả bản đã sửa thế nắm.
"""

import re
from math import isfinite

import bpy


ACTION_NAME = 'Forearm_Pass'
SOURCE_END = 27
TARGET_FPS = 60
# Tốc độ trước khi scene được đổi sang 60 fps: 17 / 1.019796 ≈ 16,67.
SOURCE_FPS = 17 / 1.0197960138320923
TARGET_END = 1 + round((SOURCE_END - 1) * TARGET_FPS / SOURCE_FPS)
GRIP_FRAME = 1 + round((15 - 1) * (TARGET_END - 1) / (SOURCE_END - 1))


def find_action():
    rig = bpy.context.view_layer.objects.active
    if rig and rig.type == 'ARMATURE' and rig.animation_data:
        selected = rig.animation_data.action
        if selected:
            name = re.sub(r'\.\d+$', '', selected.name)
            if re.sub(r'[\s_-]+', '', name).casefold() == 'forearmpass':
                return selected
    action = bpy.data.actions.get(ACTION_NAME)
    if action is None:
        raise RuntimeError('Không thấy Forearm_Pass. Chọn Armature đang dùng action đệm bóng.')
    return action


def retime(action):
    original_range = tuple(action.curve_frame_range)
    if original_range == (1, TARGET_END):
        return
    if original_range != (1, SOURCE_END):
        raise RuntimeError(f'{action.name} có khoảng frame {original_range}, khác bản 1–27.')

    curves = [curve for layer in action.layers for strip in layer.strips
              for slot in action.slots if (bag := strip.channelbag(slot))
              for curve in bag.fcurves]
    if not curves:
        raise RuntimeError(f'{action.name} không có kênh keyframe.')
    if any(curve.modifiers or curve.sampled_points for curve in curves):
        raise RuntimeError('Action có F-Curve Modifier hoặc Sampled Points cần kiểm tra trước.')

    # Đọc tất cả kênh, gồm các ngón tay đã chỉnh, trước khi ghi đè keyframe.
    source_times = [1 + i * (SOURCE_END - 1) / (TARGET_END - 1) for i in range(TARGET_END)]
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


def main():
    scene = bpy.context.scene
    action = find_action()
    retime(action)
    scene.render.fps = TARGET_FPS
    scene.render.fps_base = 1
    scene.frame_end = max(scene.frame_end, TARGET_END)
    scene.frame_set(GRIP_FRAME)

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

        bpy.context.window_manager.popup_menu(draw, title='Đã tăng keyframe Forearm Pass', icon='INFO')


main()
