"""Open this file in Blender's Text Editor and choose Run Script.
Uses Downloads/Forward.json and creates a new 90-frame loop at 60 fps.
"""

from pathlib import Path
import runpy

import bpy


FORWARD_JSON = Path.home() / "Downloads" / "Forward.json"


def smooth_forward(json_path=FORWARD_JSON, rig=None):
    folders = [Path(__file__).resolve().parent, Path.cwd() / "Tools" / "Littoral",
               Path.home() / "Documents" / "unity" / "My project" / "Tools" / "Littoral"]
    text = getattr(bpy.context, "edit_text", None) or getattr(bpy.context.space_data, "text", None)
    if text and text.filepath:
        folders.insert(0, Path(bpy.path.abspath(text.filepath)).resolve().parent)
    folder = next((path for path in folders if (path / "SmoothBack60.py").is_file()), None)
    if folder is None:
        raise FileNotFoundError("Mở SmoothForward60.py từ thư mục Tools/Littoral của dự án.")
    smoother = runpy.run_path(str(folder / "SmoothBack60.py"))
    if rig is None:
        rig = smoother["selected_armature"](smoother["importer_script"]())
    # Start where the right foot advances in this cycle, then let the left step follow.
    smoother["smooth_locomotion"](json_path, "Forward", rig, start_phase=2 / 3)
    arms = runpy.run_path(str(folder / "AdjustBackArms.py"))
    return arms["adjust_back_arms"](rig, defensive_stance=True, clip_name="Forward")


if __name__ == "__main__":
    smooth_forward()
