"""UV paint for F77: aged pores, hairline / fade, cropped beard, healed surgery and weathering."""
def complexion(orig,v,f,u):
 dest=files/'F77_worn_skin_and_fade.png'
 src=im(orig);w,h=src.size
 # Preserve source detail; paint using continuous UV/3D-space masks, sharp follicles and warped age lines.
 pix=np.empty(w*h*4,np.float32);src.pixels.foreach_get(pix);pic=pix.reshape((h,w,4));pic[:,:,:3]*=np.array([.86,.80,.76])
 def sm(a,b,x):
  t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
 def rad(seed):return np.mod(np.sin(seed)*4375.23,1)
 pts=np.array(v);rand=np.random.default_rng(77)
 n0=rand.random((h,w),dtype=np.float32)
 # UV tangent normal map approximation of follicles and creased abrasion.
 for face,uvs in zip(f,u):
  xyz=pts[list(face)];hi=xyz[:,2].max();lo=xyz[:,2].min()
  if hi<1.46:continue
  for i in range(1,len(face)-1):
   idx=[0,i,i+1];p=xyz[idx];uv=np.array(uvs)[idx]*np.array([w,h])-.5
   mi=np.maximum(0,np.floor(uv.min(axis=0)).astype(int));ma=np.minimum(np.array([w-1,h-1]),np.ceil(uv.max(axis=0)).astype(int))
   if (ma<mi).any():continue
   xx=np.arange(mi[0],ma[0]+1)[None,:];yy=np.arange(mi[1],ma[1]+1)[:,None]
   dx=xx-uv[0,0];dy=yy-uv[0,1];a,b=uv[1]-uv[0];c,d=uv[2]-uv[0];det=a*d-b*c
   if abs(det)<.001:continue
   l=(d*dx-c*dy)/det;k=(-b*dx+a*dy)/det
   # Only paint interior; seam dilate to nearest island pixels later if needed.
   mask=(l>=-.002)&(k>=-.002)&(l+k<=1.002)
   if not mask.any():continue
   iy,ix=np.where(mask);xxp=ix+mi[0];yyp=iy+mi[1];l=l[mask];k=k[mask]
   pos=p[0]+l[:,None]*(p[1]-p[0])+k[:,None]*(p[2]-p[0]);X,Y,Z=pos.T;A=np.abs(X)
   front=sm(-.015,-.10,Y);side=sm(.034,.079,A)
   n=n0[yyp,xxp];broad=.5+.5*np.sin(270*X+84*Y)*np.sin(217*Z+90*X)
   # Cut high and tight: defined front hairline, soft clipped temple, dark occipital weight.
   hairline=1.558+.119*front+.013*sm(.025,.069,A)*front+.009*np.sin(63*X+.65)*front+.035*sm(.06,.085,A)*sm(-.045,-.1,Y)
   ear=sm(.071,.083,A)*sm(.040,.004,np.abs(Y+.033))*sm(.066,.029,np.abs(Z-1.602))
   crop=sm(-.004,.012,Z-hairline+.003*(n-.5))*(1-ear)
   fade=sm(0,.034,Z-hairline);fol=np.maximum(.02,n**3)
   coverage=np.clip(crop*(.53+.42*fade+(.13-.18*fade)*(n-.5)),0,1)
   # Ink, keratin and scattered silver hairs mix with skin at the fade.
   base=pic[yyp,xxp,:3].copy();grayout=(n>.966)&(broad>.53)
   haircol=(.012+.019*fol+.008*broad+.10*grayout)[:,None]*np.array([1.13,1.0,.90])
   base=base*(1-coverage[:,None])+haircol*coverage[:,None]
   cheektop=1.558+.047*sm(.019,.074,A)-.006*np.cos((A-.018)*75)
   beard=sm(cheektop+.004,cheektop-.006,Z)*sm(1.48,1.513,Z)*sm(-.013,-.089,Y)
   lips=np.exp(-((Z-1.557)/.010)**2-(X/.039)**4);beard*=1-lips
   must=sm(1.559,1.569,Z)*sm(1.583,1.573,Z)*sm(.039,.025,A)*front*(.79+.21*sm(.002,.011,A))
   sideburn=sm(.065,.076,A)*sm(-.023,-.067,Y)*sm(1.568,1.595,Z)*sm(1.644,1.624,Z)
   st=np.clip(np.maximum(np.maximum(beard,must),sideburn)*(.51+.39*(1-n)**1.4+.12*broad),0,.90)
   pigment=np.array([.038,.029,.024])+(.010*fol+.025*(n>.94))[:,None]
   base=base*(1-.025*st[:,None])
   # Shallow stress creases in forehead, subtle change in pigmentation across nose and orbital plane.
   wrinkles=np.zeros_like(Z)
   for zc,ww in [(1.665,.0009),(1.673,.00065),(1.681,.0008)]:
    path=zc+.0034*np.cos(X*63)+.0007*np.sin(X*222)+.0017*np.sin(X*39+.3)
    wrinkles+=np.exp(-((Z-path)/ww)**2)*np.exp(-(X/.065)**4)*front
   base*=1-.025*wrinkles[:,None]
   # Bifurcating surgical trace along left temple down to the actual cranial interface.
   scar=np.exp(-((Z-(1.619+.58*(X-.058)))/.0008)**2)*sm(.036,.054,X)*sm(.080,.073,X)*front
   base=base*(1-.18*scar[:,None])+np.array([.45,.24,.21])*.18*scar[:,None]
   undereye=np.exp(-((Z-1.617)/.008)**2-((A-.035)/.021)**2)*front
   base*=1-.19*undereye[:,None]
   base*= (.975+.05*n+.026*(broad-.5))[:,None]
   pic[yyp,xxp,:3]=np.clip(base,0,1)
 out=bpy.data.images.new('F77 original portrait paint',width=w,height=h,alpha=True);out.pixels.foreach_set(pic.ravel());out.filepath_raw=str(dest);out.file_format='PNG';out.save();return dest


