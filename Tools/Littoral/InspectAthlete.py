import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
for obj in bpy.data.objects:
 print(obj.name, obj.type, obj.dimensions[:],obj.location[:],obj.scale[:])
 if obj.type=='ARMATURE':
  print([(b.name,tuple(round(x,3) for x in obj.matrix_world@b.head_local)) for b in obj.data.bones if not any(x in b.name for x in ('Thumb','Index','Pinky','Ring','Middle'))])
print([(i.name,tuple(i.size),i.filepath,bool(i.packed_file)) for i in bpy.data.images])
