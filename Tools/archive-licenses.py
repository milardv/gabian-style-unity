import pathlib,shutil,json
root=pathlib.Path(__file__).resolve().parents[1];out=root/'Docs/package-licenses';out.mkdir(exist_ok=True)
rows=[]
for folder in (root/'Library/PackageCache').iterdir():
 for name in ['LICENSE.md','LICENSE.txt','LICENSE','Third Party Notices.md']:
  p=folder/name
  if p.exists():shutil.copy2(p,out/(folder.name.split('@')[0]+'-'+name.replace(' ','-')))
 p=folder/'package.json'
 if p.exists():
  d=json.loads(p.read_text());rows.append({'name':d.get('name'),'version':d.get('version'),'license':d.get('license'),'url':d.get('documentationUrl')})
(out/'index.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2));print(len(rows),'packages audited')
