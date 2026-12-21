"""Record verifiable byte-identical input texture provenance without reading Blender scenes or guessing by filename.
The character-specific scripts also document transformations/materials; for packed/generated atlases use their workfiles.
Only assets matching the local official system archive by size, CRC32 and SHA-256 are emitted."""
from pathlib import Path
import collections,zipfile,hashlib,zlib,json
here=Path(__file__).resolve().parent
r=here.parents[2]
zip_path=here/'makehuman_system_assets_cc0.zip'
archive_hash='b542127a8e25547c7c29c19f2d1d2adb9a664c80396ecd694095dbc8028a0107'
h=hashlib.sha256()
with zip_path.open('rb') as src:
    for block in iter(lambda:src.read(1024*1024),b''): h.update(block)
assert h.hexdigest()==archive_hash,'Archive changed; verify core archive source and licensing again.'
areas={'Foundry':r/'ArtSource/HumanCast/Foundry77','Moth':r/'ArtSource/HumanCast/Hunter','Runner':r/'ArtSource/HumanCast/Runner','Operator':r/'ArtSource/Operator'}
dct={}
with zipfile.ZipFile(zip_path) as z:
    by_size_crc=collections.defaultdict(list)
    for info in z.infolist():
        if info.filename.endswith('.png'): by_size_crc[info.file_size,info.CRC].append(info.filename)
    memoh={}
    for role,root in areas.items():
        rows=[]
        for f in sorted(root.rglob('*.png')):
            n=f.stat().st_size
            if not any(k[0]==n for k in by_size_crc):continue
            local=f.read_bytes(); crc=zlib.crc32(local); sha=hashlib.sha256(local).hexdigest()
            for arc in by_size_crc.get((n,crc),[]):
                if arc not in memoh:memoh[arc]=hashlib.sha256(z.read(arc)).hexdigest()
                if sha!=memoh[arc]:continue
                rows.append({'source_image':arc,'local_path':f.relative_to(r).as_posix(),'sha256':sha})
        dct[role]=rows
data={'notice':'These local source images match the CC0 archive exactly. Some are inputs for recolors/atlases rather than directly shipped files. This is a provenance inventory, not a claim that every extracted image is used by a Unity material. See role authoring scripts for use.','source_url':'https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip','publisher':'MakeHuman Community','license':'CC0 1.0 Universal','official_asset_by_asset_licenses':'https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html','archive_sha256':archive_hash,'roles':dct}
(here/'TextureSources.json').write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
print({role:len(rows) for role,rows in dct.items()})

