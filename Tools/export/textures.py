# Gives exported enemies the textures the project already has: the exporter names a shared texture after whoever used it first. Run it from the project folder after run.mjs and before LumenImport.Foes.
import json,glob,os,hashlib
h=lambda f: hashlib.md5(open(f,'rb').read()).hexdigest()
A={}; 
for f in sorted(glob.glob('Assets/World/Textures/*.png')): A.setdefault(h(f),os.path.basename(f))
names=[os.path.basename(f) for f in glob.glob('Assets/World/Textures/*.png')]
for f in sorted(glob.glob('Import/foe-*.json')):
    j=json.load(open(f)); ch=False
    for m in j['materials']:
        for t in m['textures']:
            if any(n.startswith(t['id']+'.') for n in names): continue
            s=glob.glob(f"Import/tex/{t['id']}.*.png"); 
            same=A.get(h(s[0])) if s else None
            print(os.path.basename(f),t['id'],'->',same)
            if same: t['id']=same.split('.')[0]; ch=True
    if ch: json.dump(j,open(f,'w'),separators=(',',':'))
