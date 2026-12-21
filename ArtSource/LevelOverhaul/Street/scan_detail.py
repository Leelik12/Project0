"""Sample existing licensed photographs (see Assets/_Project/Art/CyberStreet/PhotoSources.md)
for material response. No download. GDI+ decodes the project's already-imported PNGs."""
import os,subprocess,base64,numpy as np
from pathlib import Path
from functools import lru_cache
@lru_cache(maxsize=3)
def read_images(root,stem):
 ps="""$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.Drawing; foreach($chan in 'Base','Normal','Mask'){
 $fp=Join-Path $env:ARC09_SCAN_DIR ($env:ARC09_SCAN_STEM+'_'+$chan+'.png')
 $img=[Drawing.Bitmap]::new($fp); $thumb=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $g=[Drawing.Graphics]::FromImage($thumb);$g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
 $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic;$g.DrawImage($img,0,0,512,512)
 $g.Dispose();$img.Dispose();$b=$thumb.LockBits([Drawing.Rectangle]::new(0,0,512,512),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb);
 $bytes=[byte[]]::new(512*512*4);[Runtime.InteropServices.Marshal]::Copy($b.Scan0,$bytes,0,$bytes.Length)
 $thumb.UnlockBits($b);$thumb.Dispose();[Console]::WriteLine([Convert]::ToBase64String($bytes));}"""
 env=os.environ.copy();env.update(ARC09_SCAN_DIR=str(root/'Assets/_Project/Art/CyberStreet'),ARC09_SCAN_STEM=stem)
 out=subprocess.check_output(['powershell.exe','-NoProfile','-NonInteractive','-Command',ps],env=env,creationflags=0x08000000).decode('ascii').splitlines()
 return [np.frombuffer(base64.b64decode(x),np.uint8).reshape((512,512,4))[:,:,[2,1,0,3]].astype(np.float32) for x in out]
def enrich(root,rgb,normal,metal,sl):
 for k,stem,mix in [(0,'CS_SteelPetrol',.29),(1,'CS_SteelPetrol',.54),(2,'CS_SteelOcher',.45),(3,'CS_PatchDeck',.32),(4,'CS_Pavement',.69),(7,'CS_SteelOcher',.26),(10,'CS_SteelOcher',.28)]:
  a,n,m=read_images(root,stem)
  a=np.roll(a,(19*k,41*k),(0,1)); n=np.roll(n,(19*k,41*k),(0,1));m=np.roll(m,(19*k,41*k),(0,1))
  st=sl(k); base=rgb[st].astype('f'); src=a[:,:,:3]; local=src-src.mean((0,1))[None,None,:]; rgb[st]=np.clip(base+local*mix*1.35,0,255)
  normal[st]=np.clip(normal[st]*(1-mix)+n[:,:,:3]*mix,0,255)
  metal[st][:,:,3]=np.clip(metal[st][:,:,3]*(1-mix)+m[:,:,3]*mix,0,255)