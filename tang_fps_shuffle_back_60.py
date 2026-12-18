"""Mở trong Blender → Scripting → Text Editor → Open → Run Script.

Ghi một keyframe mỗi frame vào chính action Shuffle_Back.
Chuyển clip 1–10 thành 1–66, ở 60 fps như hai clip shuffle ngang.
"""

from math import isfinite

import bpy


ACTION_NAME = "Shuffle_Back"
SOURCE_RANGE = (1.0, 10.0)
END_FRAME = 66
TARGET_FPS = 60


def main():
    scene = bpy.context.scene
    action = bpy.data.actions.get(ACTION_NAME)
    if action is None:
        raise RuntimeError(f"Không tìm thấy action {ACTION_NAME} trong file đang mở.")

    source_start, source_end = action.curve_frame_range
    if (source_start, source_end) == (1.0, END_FRAME):
        print(f"{ACTION_NAME} đã có khoảng frame 1–{END_FRAME}.")
    elif (source_start, source_end) != SOURCE_RANGE:
        raise RuntimeError(
            f"{ACTION_NAME} đang ở frame {source_start:g}–{source_end:g}. "
            "Script này dùng cho bản gốc ở frame 1–10."
        )
    else:
        curves = [curve for layer in action.layers for strip in layer.strips
                  for slot in action.slots if (bag := strip.channelbag(slot))
                  for curve in bag.fcurves]
        if not curves:
            raise RuntimeError(f"Action {ACTION_NAME} chưa có kênh keyframe.")
        if any(curve.modifiers or curve.sampled_points for curve in curves):
            raise RuntimeError("Action có F-Curve Modifier hoặc Sampled Points. Cần kiểm tra các kênh này trước.")

        # Lấy mẫu hết chuyển động cũ trước khi chỉnh các kênh đang dùng.
        times = [source_start + (frame - 1) * (source_end - source_start) / (END_FRAME - 1)
                 for frame in range(1, END_FRAME + 1)]
        samples = [[curve.evaluate(time) for time in times] for curve in curves]
        if not all(isfinite(value) for values in samples for value in values):
            raise RuntimeError("Action có giá trị keyframe không hợp lệ.")

        for curve, values in zip(curves, samples):
            keys = curve.keyframe_points
            keys.clear()
            keys.add(END_FRAME)
            for frame, (key, value) in enumerate(zip(keys, values), start=1):
                key.co = frame, value
                key.interpolation = 'LINEAR'
            curve.update()

        if action.use_frame_range:
            action.frame_end = END_FRAME

    scene.render.fps = TARGET_FPS
    scene.render.fps_base = 1.0
    scene.frame_start = min(scene.frame_start, 1)
    scene.frame_end = max(scene.frame_end, END_FRAME)
    scene.frame_set(1)
    print(f"Đã cập nhật {ACTION_NAME}: frame 1–{END_FRAME} ở {TARGET_FPS} fps.")


if __name__ == "__main__":
    main()
