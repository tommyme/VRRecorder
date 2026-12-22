from PIL import Image,ImageDraw
from math import sin,cos,radians
S=4
atlas=Image.new('RGBA',(96*6,96*9))
names=[]
white='#F3FAFF'; cyan='#5BF6DF'; gold='#FFD28A'; red='#FF696F'
def start(name,color=white):
 global a,d,c,x
 a=Image.new('RGBA',(288*S,96*S)); d=ImageDraw.Draw(a); c=color; x=96; names.append(name)
def save():
 i=len(names)-1
 atlas.paste(a.crop((96*S,0,192*S,96*S)).resize((96,96),Image.Resampling.LANCZOS),(96*(i%6),96*(i//6)))
def rect(l,t,r,b,radius=0,fill=False,w=6):
 d.rounded_rectangle(((l+x)*S,t*S,(r+x)*S,b*S),radius*S,c if fill else None,c,w*S)
def line(*p,w=6):
 pts=[((i+x)*S,j*S) for i,j in p]
 d.line(pts,c,w*S,joint='curve')
 for i,j in pts:d.ellipse((i-w*S/2,j-w*S/2,i+w*S/2,j+w*S/2),fill=c)
def dot(i,j,r,fill=True,w=6):
 d.ellipse(((i+x-r)*S,(j-r)*S,(i+x+r)*S,(j+r)*S),c if fill else None,c,w*S)
def arrow(x1,y1,x2,y2,k=17):
 dx=x2-x1;dy=y2-y1;m=(dx**2+dy**2)**.5;dx*=k/m;dy*=k/m
 line((x1,y1),(x2,y2));line((x2-dx+dy,y2-dy-dx),(x2,y2),(x2-dx-dy,y2-dy+dx))
for name in ['POV','Front','Back','Left','Right','Top','Director']:
 for on in [0,1]:
  start(name+str(on),cyan if on else white);rect(18,18,78,78,12,w=7)
  if on:line((32,48),(44,60),(65,36))
  save()
for h in ['720','1080','1440','4K']:
 for f in ['30','60']:
  start('Q'+h+f)
  rect(11,19,85,68,7);line((30,78),(66,78),w=6)
  save()
start('Edit');line((18,78),(22,59),(64,17),(79,32),(37,74),(18,78));line((56,25),(71,40));save()
start('Play',cyan);d.polygon([((i+96)*S,j*S) for i,j in [(27,14),(27,82),(81,48)]],fill=c);save()
start('Pause');rect(24,18,41,78,4,True);rect(55,18,72,78,4,True);save()
for n in range(1,4):
 start('Slot'+str(n),gold);line((12,32),(48,14),(84,32),(48,50),(12,32));line((12,49),(48,67),(84,49));line((12,66),(48,84),(84,66));save()
for i in range(2):
 start('Cams'+str(i),cyan if i else white);rect(9,22,59,74,9);line((57,40),(85,26),(85,70),(57,56));dot(26,39,5);save()
 start('Tab'+str(i),cyan if i else white);rect(7,19,89,77,9);line((40,66),(56,66),w=4)
 if not i:line((17,10),(79,86))
 save()
 start('Size'+str(i)); 
 for x1,y1,x2,y2 in [(39,39,18,18),(57,57,78,78),(39,57,18,78),(57,39,78,18)]:
  if i:x1,x2,y1,y2=x2,x1,y2,y1
  arrow(x1,y1,x2,y2,10)
 save()
start('Rec',red);dot(48,48,36,False);dot(48,48,22);save()
start('Stop',red);dot(48,48,36,False);rect(32,32,64,64,4,True);save()
for i in range(2):
 start('Zoom'+str(i));dot(40,40,28,False);line((60,60),(82,82),w=8);line((28,40),(52,40),w=5)
 if i:line((40,28),(40,52),w=5)
 save()
for name,args in [('Up',(48,80,48,16)),('Down',(48,16,48,80)),('Left',(80,48,16,48)),('Right',(16,48,80,48))]:
 start(name);arrow(*args);save()
for i in range(2):
 start('Push'+str(i));line((13,55),(13,14),(83,14),(83,55));arrow(48,29,48,82) if i else arrow(48,82,48,29);save()
start('Reset',gold);line(*[(48+31*cos(radians(j)),48+31*sin(radians(j))) for j in range(210,521,5)]);line((19,15),(19,37),(41,37));save()
start('Close',red);line((23,23),(73,73));line((23,73),(73,23));save()
start('Save');line((17,16),(64,16),(79,31),(79,80),(17,80),(17,16));rect(30,16,58,39);rect(31,53,65,80);save()
start('Use',cyan);dot(48,48,35,False);line((28,48),(42,62),(68,35));save()
start('Prev');line((60,20),(32,48),(60,76));save()
start('Next');line((36,20),(64,48),(36,76));save()
start('Reload');line(*[(48+31*cos(radians(j)),48+31*sin(radians(j))) for j in range(-26,263,5)]);line((29,6),(49,17),(34,33));save()
start('Return');line((18,31),(63,31),(76,37),(80,51),(76,65),(63,71),(30,71));line((33,14),(16,31),(33,48));save()
assert len(names)<=54
atlas.save('controls.png')
open('Glyph.cs','w').write('namespace VRRecorder { internal enum Glyph { '+','.join(names)+' } }\n')
print(len(names))
