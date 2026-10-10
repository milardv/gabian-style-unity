import json,pathlib,struct,math
root=pathlib.Path(__file__).resolve().parents[1];folder=root/'ExternalData/Marseille';manifest=json.loads((folder/'manifest.json').read_text());bad=[];maximum=0
for tile in manifest['tiles']:
 for tag in ['near','far']:
  p=folder/f"{tile['id']}-{tag}.bin";b=p.read_bytes();size,w,n,e,s=struct.unpack('<i4f',b[:20]);vals=struct.unpack('<'+'f'*(size*size*2),b[20:]);maximum=max(maximum,max(vals));
  if len(b)!=20+size*size*8 or not all(math.isfinite(v) for v in vals):bad.append(str(p))
  if not (folder/f"{tile['id']}-{tag}.jpg").is_file():bad.append(tile['id'])
 if tile.get('buildings') and not (folder/(tile['id']+'.mesh')).is_file():bad.append(tile['id'])
print(json.dumps({'sectors':len(manifest['tiles']),'buildingSectors':sum(t.get('buildings',False) for t in manifest['tiles']),'buildings':manifest['buildingCount'],'places':len(manifest['landmarks']),'maxHeight':maximum,'missingOrInvalid':bad},indent=2))
if bad:raise SystemExit(1)
