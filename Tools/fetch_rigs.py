from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import urllib.request,json,os
def get(url):
 req=urllib.request.Request(url,headers={'User-Agent':'FlightX-asset-tool'})
 return urllib.request.urlopen(req,timeout=18).read()
def fetch(d):
 m=json.loads((d/'source.json').read_text());repo=m['repo'];ref=m.get('tree',m['branch']);p=m['path']
 try:
  tree=json.loads(get(f'https://api.github.com/repos/{repo}/git/trees/{ref}?recursive=1'))['tree']
  xml=[x['path'] for x in tree if x['path'].endswith('.xml') and ('model' in x['path'].lower() or 'animation' in x['path'].lower())]
  # prefer exact AC name, top-level model XML, with additional rigs in direct child directories
  stem=Path(p).stem.lower(); dirname=str(Path(p).parent)
  xml.sort(key=lambda x:(0 if Path(x).stem.lower()==stem else 1,0 if str(Path(x).parent)==dirname else 1, x.count('/'),x))
  selected=[x for x in xml if str(Path(x).parent)==dirname or any(s in Path(x).stem.lower() for s in ['gear','wing','rudder','aileron','flap','slat','elevator','prop','animation','model','canopy','bomb'])][:35]
  (d/'rig_tree.json').write_text(json.dumps(xml,indent=2))
  def dl(x):
   try:
    v=get(f'https://raw.githubusercontent.com/{repo}/{m["branch"]}/{urllib.parse.quote(x)}')
    if b'<animation>' in v or b'<animation ' in v:
     f=d/'RigXML'/x;f.parent.mkdir(parents=True,exist_ok=True);f.write_bytes(v)
   except Exception:pass
  with ThreadPoolExecutor(max_workers=5) as pool:list(pool.map(dl,selected))
  print(d.name,len(xml),len(list((d/'RigXML').rglob('*.xml'))),flush=True)
 except Exception as e:print(d.name,str(e),flush=True)
with ThreadPoolExecutor(max_workers=6) as pool:list(pool.map(fetch,[d for d in Path('Models').iterdir() if (d/'source.json').exists()]))
