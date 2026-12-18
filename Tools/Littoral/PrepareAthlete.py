"""Blender 5.3 headless. Run in project root with the rig FBX after --."""
import bpy,sys,math,os
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1],use_anim=False)
folder=os.path.abspath("Assets/Littoral/Characters")
for i in bpy.data.images:
 if i.packed_file:
  with open(folder+('/Body.jpg' if i.name.startswith('Color') else '/Fabric.png'),'wb') as out: out.write(i.packed_file.data)
from mathutils import Matrix
for o in bpy.data.objects:
 if not o.parent: o.matrix_world=Matrix.Rotation(-math.pi/2,4,'Z')@o.matrix_world
 if o.type=='MESH':
  o.name='Athlete'
  o.data.materials.clear()
  print('triangle count',sum(len(p.vertices)-2 for p in o.data.polygons))
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=folder+'/Athlete.fbx',object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y')
