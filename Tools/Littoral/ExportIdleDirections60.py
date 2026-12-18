"""Compatibility entry point. Uses the general animation exporter."""
import runpy
from pathlib import Path
_tool = runpy.run_path(str(Path(__file__).with_name('ExportAnimationToUnity.py')), run_name='littoral_general_export')
export_directions = _tool['export_directions']
if __name__ == '__main__':
    runpy.run_path(str(Path(__file__).with_name('ExportAnimationToUnity.py')), run_name='__main__')
