"""Prepare Studio's GLBs with meshoptimizer 0.2.30a0, numpy and Pillow."""
import struct, json, sys, io
from pathlib import Path
import numpy as np
import meshoptimizer as mo
from PIL import Image
root=Path('ArtSource/Arena')
def reduce(name):
 f=(root/(name+'.glb')).open('rb');f.seek(12);n=struct.unpack('<I',f.read(4))[0];f.read(4);j=json.loads(f.read(n));f.read(8);base=f.tell()
 def chunk(i):
  view=j['bufferViews'][i];f.seek(base+view.get('byteOffset',0));return f.read(view['byteLength'])
 def acc(i,dtype='f'):
  a=j['accessors'][i];return np.frombuffer(chunk(a['bufferView']),dtype).reshape(a['count'],-1)
 m=j['meshes'][0]['primitives'][0];at=m['attributes']
 pos=acc(at['POSITION']);uv=acc(at['TEXCOORD_0']);norm=acc(at['NORMAL']);idx=acc(m['indices'],'I').ravel()
 print(name,len(idx)//3, pos.min(axis=0),pos.max(axis=0),flush=True)
 target=dict(VIP=3400,Gate=5000,Truss=2400,Lamp=2000,Cart=10800,Board=12500)[name]
 out=np.empty_like(idx)
 count=mo.simplify(out,idx,pos,target_index_count=target*3,target_error=.1,options=mo.SIMPLIFY_PRUNE)
 key,tri=np.unique(out[:count],return_inverse=True)
 print('reduced',count//3,len(key),flush=True)
 np.savez(root/(name+'.npz'),p=pos[key],n=norm[key],uv=uv[key],tri=tri.reshape(-1,3))
 for i,im in enumerate(j['images']):
  img=Image.open(io.BytesIO(chunk(im['bufferView']))).convert('RGB')
  img.thumbnail((1024,1024),Image.Resampling.LANCZOS)
  suffix=['Albedo','Mask','Normal'][i]
  if i==1:
   r,g,b=img.split();img=Image.merge('RGBA',(b,Image.new('L',img.size,255),Image.new('L',img.size,0),g.point(lambda x:255-x)))
  img.save('Assets/Arena/Textures/'+name+suffix+'.png')
for name in sys.argv[1:]:reduce(name)
