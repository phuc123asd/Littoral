"""Run Blender in background on the supplied PBR .blend, without saving it."""
import bpy, pathlib, collections, math
from mathutils import Matrix, Vector
dest=pathlib.Path.cwd()/'Assets/Arena/Generated'
groups=collections.defaultdict(list)
for o in bpy.context.scene.objects:
    if o.type!='MESH' or not o.active_material: continue
    mat=o.active_material.name
    group=next((v for k,v in [('Roof / Standing','Roof/Dome'),('Roof / Brushed','Roof/Radial'),('Roof / Satin','Roof/Rings'),('Walls / Charcoal acoustic','Architecture/Scrim'),('Walls / Charcoal structural','Architecture/Piers'),('Walls / Graphite','Architecture/Portals'),('Walls / Board','Architecture/Footings'),('Doors /','Architecture/Doors')] if mat.startswith(k)),None)
    if group:groups[group].append(o)
for group,objects in groups.items():
    vs=[];fs=[]
    for o in objects:
        n=len(vs)
        for v in o.data.vertices:
            x,y,z=o.matrix_world@v.co
            vs.append((120*x,120*(y-.051758),158*z))
        fs.extend(tuple(n+i for i in p.vertices) for p in o.data.polygons)
    if group=='Roof/Dome':
        print('PROFILE',sorted(set((round(math.hypot(x,y),1),round(z,2)) for x,y,z in vs))[::10][:70])
    mesh=bpy.data.meshes.new(group.split('/')[1]);mesh.from_pydata(vs,[],fs);mesh.update()
    new=bpy.data.objects.new(mesh.name,mesh);bpy.context.collection.objects.link(new)
    bpy.ops.object.select_all(action='DESELECT');new.select_set(True);bpy.context.view_layer.objects.active=new
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=.0001)
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.cube_project(cube_size=3.0,scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.export_scene.fbx(filepath=str(dest/(group+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,apply_scale_options='FBX_SCALE_UNITS')
    print(group,len(objects),len(fs))
