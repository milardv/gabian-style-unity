#!/usr/bin/env python3
"""Create a standalone staging bundle. Never deploys or changes the existing site."""
import pathlib,shutil,argparse,hashlib,json,subprocess
root=pathlib.Path(__file__).resolve().parents[1];p=argparse.ArgumentParser();p.add_argument('--output',default='Builds/Release');a=p.parse_args();out=(root/a.output).resolve()
if not (root/'Builds/Web/index.html').is_file():raise SystemExit('Build Unity Web manquant.')
if out==root or root in out.parents and str(out).startswith(str(root/'Assets')):raise SystemExit('Destination de build invalide.')
subprocess.run(['node',str(root/'Tools/stamp-web.mjs')],check=True)
out.mkdir(parents=True,exist_ok=True);shutil.copytree(root/'Builds/Web',out/'Builds/Web',dirs_exist_ok=True);shutil.copytree(root/'ExternalData/Marseille',out/'ExternalData/Marseille',dirs_exist_ok=True);shutil.copytree(root/'Docs',out/'Docs',dirs_exist_ok=True);shutil.copytree(root/'Tools',out/'Tools',dirs_exist_ok=True);shutil.copy2(root/'package.json',out/'package.json')
rows=[]
for f in sorted(out.rglob('*')):
 if f.is_file():rows.append({'path':str(f.relative_to(out)),'bytes':f.stat().st_size,'sha256':hashlib.sha256(f.read_bytes()).hexdigest()})
(out/'release-manifest.json').write_text(json.dumps(rows,indent=2));print(out,'—',sum(r['bytes'] for r in rows)//1048576,'MiB. Start: node Tools/serve.mjs')
