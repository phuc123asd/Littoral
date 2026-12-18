"""Print the interchangeable LED artwork and score glyph atlas."""
from PIL import Image,ImageFont,ImageDraw
import numpy as np
from pathlib import Path
out=Path('Assets/Arena/Textures')
def font(size):return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Black.ttf',size)
def typ(x,y,s,size,c='#ffffff'):
 d.text((x,y),s,font=font(size),fill=c,anchor='mm')
def slash(x,y,h,w,c):
 d.polygon([(x,y),(x+w,y),(x+w-h*.55,y+h),(x-h*.55,y+h)],c)
def finish(name):
 a=np.asarray(im).astype('float32');a[::4]*=.81;a[:,::4]*=.88
 Image.fromarray(a.astype('uint8')).save(out/(name+'.png'))
cyan='#33f1ff'; gold='#ffad38'; ink='#061634'
for i,(title,col) in enumerate([('LITTORAL',cyan),('VOLLEYBALL   /   CUP',gold),('MATCH   DAY',cyan),('AZURE    ×    SOL',gold)]):
 im=Image.new('RGB',(1536,192),ink);d=ImageDraw.Draw(im)
 for j in range(8):
  for x in [-45,1460]:slash(x+43*j,0,192,33,col if j==5 else '#1558a7' if j%2 else '#103679')
 typ(768,88,title,105 if len(title)<14 else 86)
 finish('Ribbon'+str(i))
for t in (0,1):
 im=Image.new('RGB',(1536,768),'#04122e');d=ImageDraw.Draw(im)
 for i in range(2):
  x=i*768;c=[cyan,gold][i^t]
  d.rectangle((x+15,155,x+751,663),['#073474','#912e19'][i^t])
  for j in range(9):slash(x+60+j*88,155,508,20,['#08397e','#9b351e'][i^t])
  d.rectangle((x+15,155,x+751,174),c)
  typ(x+384,251,['AZURE','SOL'][i^t],100,c)
 d.rectangle((0,0,1535,138),ink);typ(768,64,'LITTORAL    /    VOLLEYBALL CUP',59)
 d.rectangle((0,663,1535,768),ink);typ(768,706,'I N T E R N A T I O N A L      •      C O U R T   0 1',38,cyan)
 finish('Matrix'+str(t))
im=Image.new('RGB',(2000,300),'#061634');d=ImageDraw.Draw(im)
for i in range(10):typ(100+200*i,133,str(i),250)
finish('Digits')
for i in range(8):
 im=Image.new('RGB',(512,128),'#0a2338');d=ImageDraw.Draw(im);typ(256,58,'GATE    '+str(i+1).zfill(2),68,cyan);finish('Gate'+str(i))
