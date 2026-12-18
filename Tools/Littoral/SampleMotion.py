"""Sample the artist's current Blender actions into character-local joint directions."""
import bpy,json,os
from mathutils import Vector
clips=[]
scene=bpy.context.scene
for n,name in enumerate(['Ready','Left','Right','Forward','Back','Pass','Set','Dive']):
 arm=bpy.data.objects['Armature'+('.00'+str(n) if 0<n<7 else '')]
 arm.animation_data.use_nla=False
 if name=='Dive':
  arm.animation_data.action=bpy.data.actions['diving']
 action=arm.animation_data.action
 frames=[]
 def at(j):return arm.pose.bones[j+'_JNT'].head.copy()
 def unit(v):
  v=v.normalized()
  return [-round(v.x,5),round(v.y,5),round(v.z,5)]
 start,end=map(int,action.frame_range)
 for i in range(start,end+1,2):
  scene.frame_set(i)
  f={'lean':unit(at('neck')-at('hips')),'gaze':unit(at('head')-at('neck')),'height':round(at('hips').y/101.228,5)}
  for s in ['l','r']:
   for k,a,b in [('Arm','arm','forearm'),('Elbow','forearm','hand'),('Thigh','upleg','leg'),('Knee','leg','foot'),('Foot','foot','toebase')]:
    f[s+k]=unit(at(s+'_'+b)-at(s+'_'+a))
  frames.append(f)
 print(name,action.name,len(frames),frames[len(frames)//2])
 clips.append(dict(name=name,frames=frames))
with open(os.path.abspath('Assets/Littoral/Editor/Motion.json'),'w') as fp:json.dump(dict(clips=clips),fp,separators=(',',':'))
