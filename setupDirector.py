import os,json,shutil,re,sys,pathlib
from pathlib import Path
root=Path(r'D:\games\BeatSaber-MultiCam')
game=Path(r'D:\games\BSManager\BSInstances\1.40.8')
src=root/'OBS-Main'
vr=root/'VR'
vr.mkdir(exist_ok=True)
preset=game/'UserData/ReeCamera/Presets/DualFront.json'
if not (vr/'base.json').exists():shutil.copyfile(preset,vr/'base.json')
cfg=src/'config/obs-studio'
for key in ['Director']:
 slot=vr/key
 for sub in ('bin','data','obs-plugins'):
  for file in (src/sub).rglob('*'):
   if not file.is_file():continue
   target=slot/file.relative_to(src)
   if not target.exists():
    target.parent.mkdir(parents=True,exist_ok=True)
    os.link(file,target)
 c=slot/'config/obs-studio'
 profile=c/'basic/profiles/Dual'
 profile.mkdir(parents=True,exist_ok=True)
 scenes=c/'basic/scenes'
 scenes.mkdir(parents=True,exist_ok=True)
 def read(f):return (cfg/f).read_text(encoding="utf-8-sig")
 def write(f,s):f.write_text(s,encoding="utf-8")
 g=read('global.ini').replace('BS-Main','BS-'+key).replace('SysTrayEnabled=true','SysTrayEnabled=false')
 write(c/'global.ini',g)
 obj=json.loads(read('basic/scenes/Dual.json').replace('BS-Main','BS-'+key))
 obj['modules']={'scripts-tool':[{'path':(vr/'Record.lua').as_posix(),'settings':{'angle':key}}]}
 write(scenes/'Dual.json',json.dumps(obj,ensure_ascii=False,indent=2))
 ini=read('basic/profiles/Dual/basic.ini').split('[Hotkeys]')[0].replace('Main-%',key+'-%').replace('Beat Saber\\\\Main','Beat Saber\\\\'+key)
 assert 'Beat Saber\\\\'+key in ini
 write(slot/'base.ini',ini)
 write(profile/'basic.ini',ini)
 write(profile/'recordEncoder.json',read('basic/profiles/Dual/recordEncoder.json'))
 (Path.home()/'Videos'/'Beat Saber'/key).mkdir(exist_ok=True)
 print(key)

