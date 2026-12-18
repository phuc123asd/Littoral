"""Create a defensive right shuffle at 60 fps from Downloads/Right.json."""

from pathlib import Path
import runpy

import bpy


RIGHT_JSON = Path.home() / "Downloads" / "Right.json"


def smooth_right(json_path=RIGHT_JSON, rig=None):
    text = getattr(bpy.context, "edit_text", None) or getattr(bpy.context.space_data, "text", None)
    folders = [Path(__file__).resolve().parent, Path.cwd() / "Tools" / "Littoral",
               Path.home() / "Documents" / "unity" / "My project" / "Tools" / "Littoral"]
    if text and text.filepath:
        folders.insert(0, Path(bpy.path.abspath(text.filepath)).resolve().parent)
    script = next((folder / "SmoothLeft60.py" for folder in folders
                   if (folder / "SmoothLeft60.py").is_file()), None)
    if script is None:
        raise FileNotFoundError("Mở SmoothRight60.py từ thư mục Tools/Littoral của dự án.")
    return runpy.run_path(str(script))["smooth_lateral"](json_path, "Right", rig)


if __name__ == "__main__":
    smooth_right()
