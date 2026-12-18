"""Blender background FBX export. Centre each module at the mounting plane."""
import bpy,numpy as np,pathlib
bpy.ops.wm.read_factory_settings(use_empty=True)
for name,folder in [('VIP','Seating'),('Lamp','Lighting'),('Gate','Architecture'),('Truss','Roof'),('Cart','VolleyballEquipment'),('Board','LED')]:
 src=pathlib.Path('ArtSource/Arena')/(name+'.npz')
 if not src.exists():continue
 data=np.load(src)
 def basis(a):return np.stack((a[:,0],-a[:,2],a[:,1]),axis=1)
 p=basis(data['p']);n=basis(data['n']);tri=data['tri']
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(p.tolist(),[],tri.tolist());mesh.update()
 mesh.normals_split_custom_set_from_vertices(n.tolist())
 for poly in mesh.polygons:poly.use_smooth=True
 tex=mesh.uv_layers.new();uv=data['uv'].copy();uv[:,1]=1-uv[:,1];tex.data.foreach_set('uv',uv[tri.ravel()].ravel())
 bpy.ops.object.select_all(action='DESELECT');o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 filepath=pathlib.Path.cwd()/'Assets/Arena/Generated'/folder/('Studio'+name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(filepath),use_selection=True,bake_anim=False,add_leaf_bones=False,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_space_transform=True)
