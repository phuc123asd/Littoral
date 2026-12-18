"""Standalone Blender 5.x exporter for the active Approach Action.
Works when opened as a file OR pasted into a Blender Text block.
No __file__, runpy, external Python script or source JSON is required.
Exports the full active Action duration at 60 fps; preserves Blender keys/fps.
"""
import bpy
import json
import math
import numpy as np
from pathlib import Path
from datetime import datetime

from bpy.props import StringProperty
from bpy_extras.io_utils import ExportHelper
REFERENCE = {'clip': 'Approach', 'source': 'Assets/Littoral/Animations/Approach.anim', 'duration': 0.5299999713897705, 'bones': [{'name': 'mixamorig:Hips', 'position': {'x': -0.0036914634983986616, 'y': 1.0010367631912231, 'z': -0.05537099391222}}, {'name': 'mixamorig:LeftUpLeg', 'position': {'x': -0.09966804832220078, 'y': 0.9419745802879333, 'z': 0.003691487479954958}}, {'name': 'mixamorig:LeftLeg', 'position': {'x': -0.1144336387515068, 'y': 0.5211541652679443, 'z': -0.01845700293779373}}, {'name': 'mixamorig:LeftFoot', 'position': {'x': -0.13658201694488525, 'y': 0.08556817471981049, 'z': -0.06275388598442078}}, {'name': 'mixamorig:LeftToeBase', 'position': {'x': -0.1661129593849182, 'y': 0.0338885635137558, 'z': 0.07751906663179398}}, {'name': 'mixamorig:LeftToe_End', 'position': {'x': -0.18594320118427277, 'y': 0.0338885635137558, 'z': 0.1717129945755005}}, {'name': 'mixamorig:RightUpLeg', 'position': {'x': 0.09228507429361343, 'y': 0.9419745206832886, 'z': 0.003691487479954958}}, {'name': 'mixamorig:RightLeg', 'position': {'x': 0.10705060511827469, 'y': 0.5211540460586548, 'z': -0.01845700293779373}}, {'name': 'mixamorig:RightFoot', 'position': {'x': 0.13658177852630615, 'y': 0.08556805551052094, 'z': -0.06275392323732376}}, {'name': 'mixamorig:RightToeBase', 'position': {'x': 0.1661127805709839, 'y': 0.03388844430446625, 'z': 0.07751908898353577}}, {'name': 'mixamorig:RightToe_End', 'position': {'x': 0.18594299256801605, 'y': 0.03388850390911102, 'z': 0.17171290516853333}}, {'name': 'mixamorig:Spine', 'position': {'x': -0.003691457910463214, 'y': 1.060099482536316, 'z': -0.04798818379640579}}, {'name': 'mixamorig:Spine1', 'position': {'x': -0.003691439749673009, 'y': 1.2003726959228516, 'z': -0.04060543328523636}}, {'name': 'mixamorig:Spine2', 'position': {'x': -0.0036914434749633074, 'y': 1.325880765914917, 'z': -0.04060531407594681}}, {'name': 'mixamorig:LeftShoulder', 'position': {'x': -0.077519491314888, 'y': 1.5252166986465454, 'z': -0.04060531407594681}}, {'name': 'mixamorig:LeftArm', 'position': {'x': -0.1956445425748825, 'y': 1.525216817855835, 'z': -0.04798818379640579}}, {'name': 'mixamorig:LeftForeArm', 'position': {'x': -0.4909569025039673, 'y': 1.517834186553955, 'z': -0.07751942425966263}}, {'name': 'mixamorig:LeftHand', 'position': {'x': -0.7135148644447327, 'y': 1.535346508026123, 'z': -0.08188248425722122}}, {'name': 'mixamorig:LeftHandIndex1', 'position': {'x': -0.8406463265419006, 'y': 1.5893774032592773, 'z': -0.08082307130098343}}, {'name': 'mixamorig:LeftHandIndex2', 'position': {'x': -0.8734884858131409, 'y': 1.591496229171753, 'z': -0.07976365834474564}}, {'name': 'mixamorig:LeftHandIndex3', 'position': {'x': -0.9020929932594299, 'y': 1.5946745872497559, 'z': -0.07552600651979446}}, {'name': 'mixamorig:LeftHandIndex4', 'position': {'x': -0.9299436807632446, 'y': 1.5977692604064941, 'z': -0.07139993458986282}}, {'name': 'mixamorig:LeftHandMiddle1', 'position': {'x': -0.8459433913230896, 'y': 1.565010666847229, 'z': -0.08823908120393753}}, {'name': 'mixamorig:LeftHandMiddle2', 'position': {'x': -0.8819636106491089, 'y': 1.5671296119689941, 'z': -0.08717966824769974}}, {'name': 'mixamorig:LeftHandMiddle3', 'position': {'x': -0.9148057699203491, 'y': 1.5681891441345215, 'z': -0.08400131016969681}}, {'name': 'mixamorig:LeftHandMiddle4', 'position': {'x': -0.9476804733276367, 'y': 1.5692493915557861, 'z': -0.08081985265016556}}, {'name': 'mixamorig:LeftHandPinky1', 'position': {'x': -0.8364085555076599, 'y': 1.521573781967163, 'z': -0.08717966824769974}}, {'name': 'mixamorig:LeftHandPinky2', 'position': {'x': -0.869250476360321, 'y': 1.52263343334198, 'z': -0.08823908120393753}}, {'name': 'mixamorig:LeftHandPinky3', 'position': {'x': -0.8946767449378967, 'y': 1.5226333141326904, 'z': -0.0861201360821724}}, {'name': 'mixamorig:LeftHandPinky4', 'position': {'x': -0.9204117059707642, 'y': 1.5226330757141113, 'z': -0.08397556096315384}}, {'name': 'mixamorig:LeftHandRing1', 'position': {'x': -0.8470029830932617, 'y': 1.542762279510498, 'z': -0.08929849416017532}}, {'name': 'mixamorig:LeftHandRing2', 'position': {'x': -0.878785252571106, 'y': 1.545940637588501, 'z': -0.09035790711641312}}, {'name': 'mixamorig:LeftHandRing3', 'position': {'x': -0.9084495902061462, 'y': 1.5491188764572144, 'z': -0.08823896199464798}}, {'name': 'mixamorig:LeftHandRing4', 'position': {'x': -0.9350391626358032, 'y': 1.5519676208496094, 'z': -0.08633983880281448}}, {'name': 'mixamorig:LeftHandThumb1', 'position': {'x': -0.7537732720375061, 'y': 1.5618321895599365, 'z': -0.06069398671388626}}, {'name': 'mixamorig:LeftHandThumb2', 'position': {'x': -0.7813184857368469, 'y': 1.5861988067626953, 'z': -0.03950560837984085}}, {'name': 'mixamorig:LeftHandThumb3', 'position': {'x': -0.8046259880065918, 'y': 1.6105659008026123, 'z': -0.026792295277118683}}, {'name': 'mixamorig:LeftHandThumb4', 'position': {'x': -0.822221040725708, 'y': 1.6289606094360352, 'z': -0.017194993793964386}}, {'name': 'mixamorig:Neck', 'position': {'x': -0.0036914225202053785, 'y': 1.5621306896209717, 'z': -0.02583969384431839}}, {'name': 'mixamorig:Head', 'position': {'x': -0.0036914281081408262, 'y': 1.6802558898925781, 'z': 0.0036915470845997334}}, {'name': 'mixamorig:HeadTop_End', 'position': {'x': -0.0036913841031491756, 'y': 1.9618752002716064, 'z': 0.07409655302762985}}, {'name': 'mixamorig:RightShoulder', 'position': {'x': 0.077519491314888, 'y': 1.5252166986465454, 'z': -0.04060531407594681}}, {'name': 'mixamorig:RightArm', 'position': {'x': 0.1882617026567459, 'y': 1.5252166986465454, 'z': -0.04798818379640579}}, {'name': 'mixamorig:RightForeArm', 'position': {'x': 0.48357415199279785, 'y': 1.5178338289260864, 'z': -0.07751930505037308}}, {'name': 'mixamorig:RightHand', 'position': {'x': 0.7156438231468201, 'y': 1.5363030433654785, 'z': -0.08137942105531693}}, {'name': 'mixamorig:RightHandIndex1', 'position': {'x': 0.831146776676178, 'y': 1.5880039930343628, 'z': -0.08137977868318558}}, {'name': 'mixamorig:RightHandIndex2', 'position': {'x': 0.8674478530883789, 'y': 1.5913043022155762, 'z': -0.08027971535921097}}, {'name': 'mixamorig:RightHandIndex3', 'position': {'x': 0.8960487842559814, 'y': 1.5946044921875, 'z': -0.07587958127260208}}, {'name': 'mixamorig:RightHandIndex4', 'position': {'x': 0.9238684177398682, 'y': 1.5978145599365234, 'z': -0.07159972935914993}}, {'name': 'mixamorig:RightHandMiddle1', 'position': {'x': 0.8410472869873047, 'y': 1.5638036727905273, 'z': -0.08907998353242874}}, {'name': 'mixamorig:RightHandMiddle2', 'position': {'x': 0.8773481249809265, 'y': 1.5660035610198975, 'z': -0.08687985688447952}}, {'name': 'mixamorig:RightHandMiddle3', 'position': {'x': 0.909248948097229, 'y': 1.567103385925293, 'z': -0.08247972279787064}}, {'name': 'mixamorig:RightHandMiddle4', 'position': {'x': 0.9411131143569946, 'y': 1.5682024955749512, 'z': -0.07808483392000198}}, {'name': 'mixamorig:RightHandPinky1', 'position': {'x': 0.8322468996047974, 'y': 1.5209026336669922, 'z': -0.08687985688447952}}, {'name': 'mixamorig:RightHandPinky2', 'position': {'x': 0.8663477301597595, 'y': 1.522002935409546, 'z': -0.08687985688447952}}, {'name': 'mixamorig:RightHandPinky3', 'position': {'x': 0.8894481658935547, 'y': 1.522002935409546, 'z': -0.08577991276979446}}, {'name': 'mixamorig:RightHandPinky4', 'position': {'x': 0.9127229452133179, 'y': 1.5220026969909668, 'z': -0.0846715047955513}}, {'name': 'mixamorig:RightHandRing1', 'position': {'x': 0.8399472236633301, 'y': 1.542903184890747, 'z': -0.08907986432313919}}, {'name': 'mixamorig:RightHandRing2', 'position': {'x': 0.8740478754043579, 'y': 1.5451030731201172, 'z': -0.08907986432313919}}, {'name': 'mixamorig:RightHandRing3', 'position': {'x': 0.9026487469673157, 'y': 1.547303318977356, 'z': -0.08797992020845413}}, {'name': 'mixamorig:RightHandRing4', 'position': {'x': 0.9287662506103516, 'y': 1.5493121147155762, 'z': -0.0869753435254097}}, {'name': 'mixamorig:RightHandThumb1', 'position': {'x': 0.753044843673706, 'y': 1.559403657913208, 'z': -0.06487930566072464}}, {'name': 'mixamorig:RightHandThumb2', 'position': {'x': 0.77834552526474, 'y': 1.583604097366333, 'z': -0.03847885876893997}}, {'name': 'mixamorig:RightHandThumb3', 'position': {'x': 0.8014460802078247, 'y': 1.6089048385620117, 'z': -0.02747846394777298}}, {'name': 'mixamorig:RightHandThumb4', 'position': {'x': 0.8188579082489014, 'y': 1.6279747486114502, 'z': -0.01918710023164749}}]}


def export_approach(filepath, rig=None):
    rig=rig or bpy.context.object
    if rig and rig.type=='MESH':rig=rig.find_armature()
    if not rig or rig.type!='ARMATURE':
        rigs=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
        if len(rigs)!=1:raise ValueError('Select the Athlete Armature or its mesh before Run Script.')
        rig=rigs[0]
    if not rig.animation_data or not rig.animation_data.action:
        raise ValueError('The Armature has no active Action. Select the Approach Action first.')
    action=rig.animation_data.action
    provenance=action.get('unity_source','')
    if provenance and provenance!=REFERENCE['source']:
        raise ValueError('Active Action belongs to '+provenance+'; select Approach.')
    if not provenance and 'approach' not in action.name.lower():
        raise ValueError('Select the Approach Action, not '+action.name)
    if any(not t.mute for t in rig.animation_data.nla_tracks):
        raise ValueError('Mute NLA tracks so only the current Action is exported.')
    names=[b['name'] for b in REFERENCE['bones']]
    missing=[n for n in names if n not in rig.data.bones]
    if missing:raise ValueError('Wrong rig; missing bones: '+', '.join(missing))
    source=np.array([[b['position'][axis] for axis in 'xyz'] for b in REFERENCE['bones']],dtype=float)
    target=np.array([rig.data.bones[n].head_local[:] for n in names],dtype=float)
    x,y=source-source.mean(0),target-target.mean(0)
    denominator=float((x*x).sum())
    if denominator<1e-12:raise ValueError('Degenerate reference skeleton.')
    u,s,vt=np.linalg.svd(x.T@y)
    axes=vt.T@u.T;scale=float(s.sum()/denominator)
    error=float(np.linalg.norm(scale*x@axes.T+target.mean(0)-target,axis=1).max())
    if error>max(float(np.linalg.norm(np.ptp(target,axis=0)))*.005,1e-5):
        raise ValueError('Rig rest pose does not match original Athlete.fbx. Import with Automatic Bone Orientation OFF.')
    pairs={'lean':('Spine','Neck')}
    for prefix,side in [('l','Left'),('r','Right')]:
        for field,a,b in [('Arm','Arm','ForeArm'),('Elbow','ForeArm','Hand'),
                          ('Thigh','UpLeg','Leg'),('Knee','Leg','Foot'),('Foot','Foot','ToeBase')]:
            pairs[prefix+field]=(side+a,side+b)
    scene=bpy.context.scene
    start,end=map(float,action.frame_range)
    if not math.isfinite(start+end) or end<=start:raise ValueError('The active Action has no animated interval.')
    fps=60
    duration=(end-start)/(scene.render.fps/scene.render.fps_base)
    if not math.isfinite(duration) or duration<=0:raise ValueError('Invalid Action duration.')
    frames=[]
    saved_frame,saved_subframe=scene.frame_current,scene.frame_subframe
    try:
        for i in range(math.ceil(duration*fps-1e-6)+1):
            time=min(i/fps,duration)
            frame=start+(end-start)*(time/duration)
            scene.frame_set(math.floor(frame),subframe=frame%1)
            evaluated=rig.evaluated_get(bpy.context.evaluated_depsgraph_get())
            sample={'time':time}
            for field,(a,b) in pairs.items():
                delta=evaluated.pose.bones['mixamorig:'+b].head-evaluated.pose.bones['mixamorig:'+a].head
                vector=axes.T@np.array(delta,dtype=float)
                length=float(np.linalg.norm(vector))
                if not np.isfinite(vector).all() or length<1e-9:raise ValueError('Invalid pose direction: '+field)
                sample[field]=(vector/length).tolist()
            frames.append(sample)
    finally:
        scene.frame_set(saved_frame,subframe=saved_subframe)
    output={'format':'littoral-athlete-directions','version':1,'clip':'Approach',
            'sourceAsset':REFERENCE['source'],'blenderAction':action.name,
            'frameRate':fps,'duration':duration,'loop':bool(action.get('unity_loop',False)),
            'fields':list(pairs),'frames':frames,
            'limitations':'Directions only; wrist/finger twist and root/pelvis translation are not preserved. Full active Action duration is preserved.'}
    path=Path(bpy.path.abspath(filepath)).expanduser().resolve()
    if path.suffix.lower()!='.json':path=path.with_suffix('.json')
    protected=[action.get('unity_source_json',''),
               '/Users/cps/Documents/unity/My project/AnimationLabExports/Approach.json',
               '/Users/cps/Downloads/Approach.json']
    if any(v and path==Path(v).expanduser().resolve() for v in protected):
        raise ValueError('Choose a new filename; preserve the original Approach.json.')
    if not path.parent.is_dir():raise ValueError('Choose an existing output folder.')
    payload=json.dumps(output,ensure_ascii=False,indent=2,allow_nan=False)
    path.write_text(payload,encoding='utf-8')
    print('APPROACH EXPORT OK:',path)
    return str(path)


class EXPORT_OT_approach_json_choose(bpy.types.Operator, ExportHelper):
    bl_idname='export_scene.approach_json_choose'
    bl_label='Xuat Approach JSON (60 fps)'
    filename_ext='.json'
    filter_glob: StringProperty(default='*.json',options={'HIDDEN'})
    rig_name: StringProperty(options={'HIDDEN'})
    action_name: StringProperty(options={'HIDDEN'})

    def invoke(self,context,event):
        rig=context.object
        if rig and rig.type=='MESH':rig=rig.find_armature()
        if not rig or rig.type!='ARMATURE':
            rigs=[o for o in context.scene.objects if o.type=='ARMATURE']
            rig=rigs[0] if len(rigs)==1 else None
        if not rig or not rig.animation_data or not rig.animation_data.action:
            self.report({'ERROR'},'Select the Armature with the Approach Action first.')
            return {'CANCELLED'}
        self.rig_name=rig.name;self.action_name=rig.animation_data.action.name
        self.filepath=str(Path.home()/'Downloads'/('Approach_Edited_'+datetime.now().strftime('%Y%m%d_%H%M%S')+'.json'))
        return ExportHelper.invoke(self,context,event)

    def execute(self,context):
        try:
            rig=bpy.data.objects.get(self.rig_name)
            if not rig or not rig.animation_data or not rig.animation_data.action or rig.animation_data.action.name!=self.action_name:
                raise ValueError('Active Action changed. Run export again.')
            path=export_approach(self.filepath,rig)
            self.report({'INFO'},'Exported 60 fps JSON: '+path)
            return {'FINISHED'}
        except Exception as error:
            self.report({'ERROR'},str(error))
            return {'CANCELLED'}


def main():
    old=getattr(bpy.types,'EXPORT_OT_approach_json_choose',None)
    if old:bpy.utils.unregister_class(old)
    bpy.utils.register_class(EXPORT_OT_approach_json_choose)
    bpy.ops.export_scene.approach_json_choose('INVOKE_DEFAULT')


if __name__=='__main__':main()
