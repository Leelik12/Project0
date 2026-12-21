"""Portrait QA correction: use proven original diffuse below fitted fibers; restore seamless neck."""
from pathlib import Path
import bpy,math,struct,zlib
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=Path(__file__).resolve().parent
P=D/'Foundry77.blend'
old=bpy.context.window.scene
with bpy.data.libraries.load(str(P),link=False) as (a,b):b.scenes=[n for n in a.scenes if n.startswith('Foundry77')]
sc=b.scenes[0];bpy.context.window.scene=sc
coll=next(c for c in sc.collection.children if c.name.startswith('CAST_EXPORT'))
body=next(o for o in coll.objects if o.name.startswith('F77_00'))
eyes=next(o for o in coll.objects if o.name.startswith('F77_05'))
hair=next(o for o in coll.objects if o.name.startswith('F77_28'))
lash=next((o for o in coll.objects if o.name.startswith('F77_27')),None)
if lash:bpy.data.objects.remove(lash,do_unlink=True)
brow=next(o for o in coll.objects if o.name.startswith('F77_04'))
orig=body.data.materials[0]
src=orig.node_tree.nodes.get('Principled BSDF')
dst=body.data.materials[-1].node_tree.nodes.get('Principled BSDF')
dst.inputs['Base Color'].links[0].from_node.image=src.inputs['Base Color'].links[0].from_node.image
for k in ('Roughness','Specular IOR Level'):
 dst.inputs[k].default_value=src.inputs[k].default_value
# Preserve the original neck roughness and albedo, with the same seam-free source UV.
dst.inputs['Normal'].links[0].from_node.inputs['Strength'].default_value=.12
def srgb_tint(source,out,rgbmul,rgbadd,rgb_lerp):
 im=bpy.data.images.load(str(D/'Source'/source),check_existing=False)
 w,h=im.size;a=np.empty(w*h*4,np.float32);im.pixels.foreach_get(a);a=a.reshape((h,w,4))
 rgb=a[:,:,:3];l=rgb@np.array([.2126,.7152,.0722]);rgb[:]=rgb*(1-rgb_lerp)+l[:,:,None]*rgb_lerp;color=np.clip(rgb*np.array(rgbmul)+np.array(rgbadd),0.,1.)
 a[:,:,:3]=color
 a=np.uint8(np.clip(a*255+.5,0,255));path=D/'Source'/out
 def ck(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d)&0xffffffff)
 rows=b''.join(b'\0'+v.tobytes() for v in a[::-1])
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+ck(b'IDAT',zlib.compress(rows,6))+ck(b'IEND',b''))
 image=bpy.data.images.load(str(path),check_existing=False);image.pack();return image
eb=eyes.data.materials[0].node_tree.nodes.get('Principled BSDF')
tex=eb.inputs['Base Color'].links[0].from_node
tex.image=srgb_tint('brown_eye.png','F77_natural_hazel_eye.png',[.92,.93,.91],[.004,.003,.003],.65)
vb=brow.data.materials[0].node_tree.nodes.get('Principled BSDF')
vb.inputs['Base Color'].links[0].from_node.image=srgb_tint('eyebrow009.png','F77_soft_dark_brown_brows.png',[.68,.64,.58],[.030,.025,.02],.10)
vb.inputs['Roughness'].default_value=.82
brow.data.materials[0]['human_cutoff']=.18
# Hair trim cards wrapped over the reconstructed scalp without bald top or plastic scalp highlights.
body.data.calc_loop_triangles()
tree=BVHTree.FromPolygons([v.co.copy() for v in body.data.vertices],[tuple(t.vertices) for t in body.data.loop_triangles],all_triangles=True)
center=Vector((0,-.045,1.67))
for V in hair.data.vertices:
 p=V.co.copy();rq=(p-center).normalized()
 z=(p.z-1.715)/.085;top=max(0,min(1,z))
 # Project outer scalp crossings outward instead of allowing an enlarged forehead to clip cards.
 hit,n,_,_=tree.find_nearest(p)
 if hit is not None and rq.dot(n)>.21 and p.z>1.70:
  d=(p-hit).dot(n)
  if d<.0026: p+=n*(.0032-d)*min(1.,.51+top)
 p+=rq*(.0028+.0045*top)+Vector((0,0,.0020*top))
 V.co=p
hp=hair.data.materials[0].node_tree.nodes.get('Principled BSDF')
hp.inputs['Roughness'].default_value=.86;hp.inputs['Specular IOR Level'].default_value=.24
tex=hp.inputs['Base Color'].links[0].from_node
tex.image=srgb_tint('short04_diffuse.png','F77_brushed_hair_diffuse.png',[.83,.77,.71],[.014,.009,.006],.35)
hair.data.materials[0]['human_cutoff']=.28
print('F77 PORTRAIT QA sewn',len(coll.objects),flush=True)
bpy.data.libraries.write(str(P),{sc},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
bpy.context.window.scene=old

