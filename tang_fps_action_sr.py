"""Blender 5.3: tăng action `sr` từ 10 frame lên 66 frame / 60 fps.

Chạy trong Scripting > Text Editor > Open > Run Script.
Script sửa trực tiếp action `sr`, không tạo action mới.
Hãy dùng File > Save As nếu muốn giữ một bản gốc để quay lại.
"""

import bpy

scene = bpy.context.scene
action = bpy.data.actions.get('sr')
if action is None:
    raise RuntimeError('Không tìm thấy action sr trong file đang mở.')

OLD_START, OLD_END = 1.0, 10.0
NEW_START, NEW_END = 1, 66

# Có thể chạy lại script mà không kéo giãn thêm lần nữa.
if action.frame_range[1] >= NEW_END:
    raise RuntimeError('Action sr đã dài 66 frame. Không cần chạy lại.')
if action.frame_range[0] != OLD_START or action.frame_range[1] != OLD_END:
    raise RuntimeError(f'Action sr có range {tuple(action.frame_range)}, không phải 1–10. Hãy kiểm tra trước khi sửa.')

curves = []
for slot in action.slots:
    for layer in action.layers:
        for strip in layer.strips:
            bag = strip.channelbag(slot)
            if bag is not None:
                curves.extend(bag.fcurves)
if not curves:
    raise RuntimeError('Action sr chưa có kênh keyframe.')

# Đọc toàn bộ giá trị trước khi xóa key cũ.
samples = []
for curve in curves:
    values = [curve.evaluate(OLD_START + (frame - NEW_START) *
                             (OLD_END - OLD_START) / (NEW_END - NEW_START))
              for frame in range(NEW_START, NEW_END + 1)]
    samples.append(values)

for curve, values in zip(curves, samples):
    while curve.keyframe_points:
        curve.keyframe_points.remove(curve.keyframe_points[-1], fast=True)
    for modifier in list(curve.modifiers):
        curve.modifiers.remove(modifier)  # Tác dụng modifier đã nằm trong samples.
    curve.keyframe_points.add(len(values))
    for key, frame, value in zip(curve.keyframe_points,
                                 range(NEW_START, NEW_END + 1), values):
        key.co = (frame, value)
        key.interpolation = 'LINEAR'
    curve.update()

# Nếu sr đã được đặt trong NLA, kéo dài strip để dùng hết 66 frame.
for obj in bpy.data.objects:
    if obj.animation_data:
        for track in obj.animation_data.nla_tracks:
            for strip in track.strips:
                if strip.action == action:
                    strip.action_frame_end = NEW_END
                    strip.frame_end = strip.frame_start + (NEW_END - NEW_START)

scene.render.fps = 60
scene.render.fps_base = 1.0
scene.frame_start = NEW_START
scene.frame_end = NEW_END
scene.frame_set(NEW_START)

print(f'ĐÃ XONG: action {action.name}, {len(curves)} kênh, '
      f'frame {tuple(action.frame_range)}, {scene.render.fps} fps')
print('Action sr được sửa trực tiếp. Nhấn Space để xem và File > Save As để lưu.')
