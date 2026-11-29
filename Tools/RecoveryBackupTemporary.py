from pathlib import Path
import shutil,zipfile,datetime,hashlib,subprocess,json
root=Path.cwd();base=root/'Recovery'/datetime.datetime.now().strftime('%Y%m%d_%H%M%S');base.mkdir(parents=True);(root/'Recovery'/'LATEST.txt').write_text(str(base),encoding='utf-8')
status=subprocess.check_output(['git','status','--short']);(base/'git-status-before.txt').write_bytes(status);(base/'changes-before.patch').write_bytes(subprocess.check_output(['git','diff','--binary']))
scene=root/'Assets/Scenes/1655m.unity';shutil.copy2(scene,base/'1655m.original.unity');manifest={}
with zipfile.ZipFile(base/'ProjectSources.zip','w',zipfile.ZIP_STORED) as archive:
 for folder in ['Assets','Packages','ProjectSettings','Tools']:
  for p in (root/folder).rglob('*'):
   if p.is_file():
    archive.write(p,p.relative_to(root));manifest[str(p.relative_to(root))]=hashlib.sha256(p.read_bytes()).hexdigest()
print('BACKUP completed:',base,flush=True)
(base/'source-hashes.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
logs=Path('C:/Users/rhwjd/AppData/Local/Temp/Unity/Editor/Crashes');dest=base/'CrashLogs';dest.mkdir()
for folder in sorted(logs.glob('Crash_*'),reverse=True)[:4]:
 p=folder/'Editor.log'
 if p.exists():shutil.copy2(p,dest/(folder.name+'.Editor.log'))
working=base/'WorkingProject'
for folder in ['Assets','Packages','ProjectSettings']:
 shutil.copytree(root/folder,working/folder);print('Working copy:',folder,flush=True)
# Reuse only immutable package source caches, not scene state or the original asset database.
if (root/'Library/PackageCache').exists():shutil.copytree(root/'Library/PackageCache',working/'Library/PackageCache')
setup=root/'Library/LastSceneManagerSetup.txt'
if setup.exists():
 shutil.copy2(setup,base/'LastSceneManagerSetup.original.txt')
 dest=setup.with_name('LastSceneManagerSetup.txt.bak.'+base.name)
 setup.rename(dest);print('Preserved original last-scene setup as:',dest.name,flush=True)
print('READY',working,flush=True)
