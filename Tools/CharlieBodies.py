"""Blender 4.3. Read the original BETA 1.1 folder, write separate Charlie meshes.
blender -b -P Tools/CharlieBodies.py -- /path/to/AEGIS-BETA11 /path/to/AEGIS-CHARLIE
"""
import bpy,sys,struct,zlib,numpy as np
from pathlib import Path
from io_scene_fbx import parse_fbx
src,dst=[Path(s).resolve()/'Assets/Resources/Aegis' for s in sys.argv[-2:]]
assert src!=dst
# shoulder, torso taper, hip, upper arm, leg, calf
profiles={
 'alex':(.135,.105,.015,.21,.115,.11),'erik':(.175,.145,.035,.23,.145,.12),
 'jonas':(.085,.065,0,.115,.07,.07),'tom':(.15,.115,.025,.165,.135,.14),
 'viki':(.076,.03,.067,.135,.145,.105),'mara':(.052,.015,.045,.086,.093,.092),
 'sophia':(.035,.012,.055,.064,.073,.065),'lena':(.095,.035,.085,.15,.17,.13)}
def deform(v,b,profile):
 shoulder,chest,hip,arm,thigh,calf=profile
 x,y,z=v.T
 d=np.zeros_like(v)
 def bump(r):return np.maximum(0,1-r*r)**2
 # Continuous map across material borders, so overlapping uniform layers move together.
 w=bump(x/.32)*bump(y/.36)
 t=(z-b['spine05'][2])/(b['upperarm01.L'][2]-b['spine05'][2])
 torso=chest*bump((t-.86)/.48)-.045*bump((t-.35)/.31)+hip*bump(t/.33)
 d[:,0]+=x*w*torso
 d[:,1]+=y*w*torso*.58
 for side in ['.L','.R']:
  def volume(a,c,centre,width,radius,gain):
   axis=b[c+side]-b[a+side]
   q=v-b[a+side]
   u=(q@axis)/(axis@axis)
   radial=q-u[:,None]*axis
   weight=bump((u-centre)/width)*bump(np.linalg.norm(radial,axis=1)/radius)
   return radial*(gain*weight[:,None])
  d+=volume('upperarm01','lowerarm01',.07,.46,.165,shoulder)
  d+=volume('upperarm01','lowerarm01',.54,.46,.137,arm)
  d+=volume('lowerarm01','wrist',.32,.42,.12,arm*.66)
  d+=volume('upperleg01','lowerleg01',.35,.61,.19,thigh)
  d+=volume('lowerleg01','foot',.36,.42,.151,calf)
 return v+d
def rewrite(data,arrays):
 # Keep all animation curves, bones, bind matrices, material IDs and UVs intact.
 assert struct.unpack_from('<I',data,23)[0]==7400
 out=bytearray(data[:27])
 def node(i):
  end,n,size,k=struct.unpack_from('<IIIB',data,i)
  start=len(out); pos=i+13+k
  out.extend(data[i:pos])
  key=data[i+13:pos]
  if key in arrays:
   ar=arrays.pop(key).astype('<f8').ravel()
   assert n==1 and data[pos:pos+1]==b'd' and len(ar)==struct.unpack_from('<I',data,pos+1)[0]
   zipped=zlib.compress(ar.tobytes(),5)
   out.extend(b'd'+struct.pack('<III',len(ar),1,len(zipped))+zipped)
   struct.pack_into('<I',out,start+8,13+len(zipped))
  else:out.extend(data[pos:pos+size])
  pos+=size
  while pos+13<end:pos=node(pos)
  assert end-pos in (0,13)
  out.extend(data[pos:end]);struct.pack_into('<I',out,start,len(out))
  return end
 i=27
 while struct.unpack_from('<I',data,i)[0]:i=node(i)
 assert not arrays
 # Footer includes the original alignment padding.
 out.extend(data[i:i+29]);i+=29
 out.extend(bytes((-len(out))%16));out.extend(data[i+(-i)%16:])
 return out
def fetch(el,key):
 if el.id==key:return np.asarray(el.props[0]).reshape(-1,3)
 for child in el.elems:
  a=fetch(child,key)
  if a is not None:return a
for name,profile in profiles.items():
 f=src/(name+'.fbx')
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(f),use_anim=False)
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
 b={bone.name:np.array(bone.head_local) for bone in rig.data.bones}
 tree=parse_fbx.parse(str(f))[0]
 v=fetch(tree,b'Vertices'); normals=fetch(tree,b'Normals')
 mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 assert np.allclose(v,[tuple(i.co) for i in mesh.data.vertices],atol=1e-5)
 def warp(x):return deform(x,b,profile)
 y=warp(v)
 jac=np.stack([(warp(v+e)-warp(v-e))/.00002 for e in np.eye(3)*.00001],axis=2)
 assert np.min(np.linalg.det(jac))>.52
 n=np.einsum('nji,nj->ni',np.linalg.inv(jac),normals)
 n/=np.maximum(1e-12,np.linalg.norm(n,axis=1)[:,None])
 out=dst/f.name
 tmp=out.with_suffix('.tmp')
 tmp.write_bytes(rewrite(f.read_bytes(),{b'Vertices':y,b'Normals':n}))
 assert np.allclose(fetch(parse_fbx.parse(str(tmp))[0],b'Vertices'),y)
 tmp.replace(out)
 dist=np.linalg.norm(y-v,axis=1)
 print('CHARLIE',name,len(y),int(sum(dist>.0005)),round(max(dist)*1000,1),round(np.min(np.linalg.det(jac)),3),flush=True)
