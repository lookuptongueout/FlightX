"""Pack embedded assets losslessly; retain original assets for editing.
FLX8 stores per-part exact vertex records with ushort indices. FLX7 fallback
is used when smaller. Every optimized stream is independently roundtripped.
"""
import gzip, struct, hashlib, json
from pathlib import Path
root=Path(__file__).resolve().parent.parent
source=root/'Source'; assets=source/'Assets'; output=source/'PackedAssets'
output.mkdir(exist_ok=True); (output/'Fleet').mkdir(exist_ok=True)
def gz(b): return gzip.compress(b,9,mtime=0)
def convert(raw,unpack=False):
    if raw[:4]!=(b'FLX8' if unpack else b'FLX7'): raise ValueError('FLX signature')
    i=4+36+48+16
    def ri():
        nonlocal i
        x=struct.unpack_from('<i',raw,i)[0]; i+=4; return x
    def skip(n):
        nonlocal i
        i+=n
    def name():skip(ri())
    skip(16*ri())
    for _ in range(ri()):name();skip(ri())
    pc=ri()
    result=bytearray(b'FLX7' if unpack else b'FLX8');result+=raw[4:i]
    for _ in range(pc):
        start=i;name();skip(48);ch=ri();skip(25*28 if ch else 0);n=ri()
        assert 0<n<=65535 and n%3==0
        result+=raw[start:i]
        if unpack:
            count=ri(); assert 0<count<=n
            dictionary=raw[i:i+count*32];skip(count*32)
            for (index,) in struct.iter_unpack('<H',raw[i:i+n*2]):
                assert index<count
                result+=dictionary[index*32:(index+1)*32]
            skip(n*2)
        else:
            dictionary={};vertices=bytearray();indices=bytearray()
            for j in range(n):
                record=raw[i+j*32:i+(j+1)*32]
                index=dictionary.get(record)
                if index is None:
                    index=len(dictionary);dictionary[record]=index;vertices+=record
                indices+=struct.pack('<H',index)
            result+=struct.pack('<i',len(dictionary))+vertices+indices;skip(n*32)
    assert i==len(raw)
    return bytes(result)
manifest=[]
for p in sorted((assets/'Fleet').glob('*.flx')):
    raw=gzip.decompress(p.read_bytes());packed=gz(convert(raw))
    if len(packed)<p.stat().st_size:
        assert convert(gzip.decompress(packed),True)==raw
    else:packed=p.read_bytes()
    (output/'Fleet'/p.name).write_bytes(packed)
    manifest.append(dict(resource='DriftFlight.Fleet.'+p.name,kind='fleet',original=str(p.relative_to(source)),raw_sha256=hashlib.sha256(raw).hexdigest(),original_bytes=p.stat().st_size,packed_bytes=len(packed)))
for p in [assets/'Plume.bin',assets/'Pilot.bin',assets/'Aircraft.bin',assets/'Rig.bin',assets/'CockpitRig.bin',source/'HingedGear.bin',*sorted((assets/'Audio').glob('*.wav'))]:
    b=p.read_bytes();packed=gz(b);assert gzip.decompress(packed)==b
    name='Audio.'+p.name if p.parent.name=='Audio' else p.name
    (output/(name+'.gz')).write_bytes(packed)
    manifest.append(dict(resource='DriftFlight.'+name+'.gz',kind='gzip',original=str(p.relative_to(source)),raw_sha256=hashlib.sha256(b).hexdigest(),original_bytes=len(b),packed_bytes=len(packed)))
for p in sorted((assets/'Decks').glob('*.bin')):
    if p.stem.split('-')[0] not in {'b1','b2','an12','il76','il78','tu160'}:continue
    b=p.read_bytes()
    manifest.append(dict(resource='DriftFlight.Deck.'+p.name+'.gz',kind='deck',original=str(p.relative_to(source)),raw_sha256=hashlib.sha256(b).hexdigest(),original_bytes=len(b),packed_bytes=len(b)))
for p in (assets/'Logo.png',assets/'Albedo.jpg',assets/'Mask.png'):
    b=p.read_bytes()
    manifest.append(dict(resource='DriftFlight.'+p.name,kind='raw',original=str(p.relative_to(source)),raw_sha256=hashlib.sha256(b).hexdigest(),original_bytes=len(b),packed_bytes=len(b)))
(root/'PackedResources.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('Assets:',sum(x['original_bytes'] for x in manifest),'->',sum(x['packed_bytes'] for x in manifest),'bytes')
print('Lossless roundtrip validation:',len(manifest),'resources')
