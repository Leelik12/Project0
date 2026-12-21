def reader():
 begin('EN07_CredentialReader')
 block((0,0,.035),.39,.45,.065,black,.085,'Z'); block((0,0,.075),.32,.37,.036,steel,.052,'Z')
 # forked pedestal: rear cable chase and slanted structural side brackets
 for x in (-.099,.099):
  p=[(-.11,.07),(.13,.07),(.13,.89),(.045,1.08),(-.115,.99),(-.047,.62)]
  custom((x,0,0),p,.051,'X',paint)
 block((0,.086,.51),.124,.77,.075,black,.025)
 bevelwire([(0,-.013,.11),(0,-.013,.62),(0,-.08,.88)],.019,rubber)
 block((0,-.017,1.07),.372,.346,.209,paint,.067,be=.013)
 screen(0,-.125,1.116,.290,.093,4);bezel(0,-.138,.996,.181,.076)
 for i in range(3): block((-.025+i*.025,-.161,.996),.007,.035-.008*i,.004,cyan,.002)
 for x in (-.14,.14): cap(x,-.126,.942)
def turnstile():
 begin('EN07_TriarmTurnstile')
 block((0,0,.034),1.01,.36,.065,steel,.062,'Z')
 side=[(-.48,.055),(.48,.055),(.48,.87),(.58,.98),(.55,1.06),(.40,1.10),(-.45,1.10),(-.56,1.04),(-.55,.91),(-.48,.85)]
 custom((0,0,0),side,.315,'Y',paint)
 block((.04,-.164,.47),.70,.615,.023,black,.041);block((.04,-.179,.47),.68,.590,.021,paint,.041)
 grab(.19,-.196,.66,.17);vents(.15,-.194,.37,8);tag(-.17,-.193,.60,.252,.074,2)
 part('Rotor',(0,-.225,.832))
 rod((0,-.158,.832),(0,-.229,.832),.135,steel,28);rod((0,-.225,.832),(0,-.252,.832),.122,black,28)
 for i in range(3):
  a=(i*2/3+.5)*pi;cx=cos(a);sz=sin(a)
  b0=(.062*cx,-.242,.832+.062*sz);b1=(.163*cx,-.341,.832+.163*sz);b2=(.322*cx,-.745,.832+.322*sz)
  rod(b0,b1,.034,black,20);rod(b1,b2,.024,steel,20);rod(b2,(b2[0]+.006*cx,b2[1]-.015,b2[2]+.006*sz),.024,rubber,20)
 part('Chassis')
 block((-.25,0,1.114),.34,.173,.024,black,.042,'Z');block((-.27,0,1.132),.057,.115,.008,cyan,.013,'Z')
def lockers():
 begin('EN07_PassLockers')
 block((0,0,.063),1.20,.44,.122,black,.043,'Z'); block((0,0,.99),1.16,1.82,.375,black,.035)
 for c in range(3):
  X=(c-1)*.38
  for r in range(3):
   Z=.412+r*.586
   block((X,-.197,Z),.363,.566,.037,paint if (c+r)%3 else och,.024)
   for xx in [-.142,.142]:
    cap(X+xx,-.219,Z-.23)
   bezel(X,-.222,Z+.122,.20,.080);block((X-.037,-.245,Z+.122),.085,.019,.012,cyan,.004)
   grab(X,-.224,Z-.04,.119)
   for j in range(3): block((X,-.219,Z-.135-j*.017),.17,.006,.003,black,.003,be=.0007)
def stand():
 begin('EN07_InspectionDesk')
 block((0,0,.855),1.51,.809,.073,steel,.108,'Z',.012)
 for x in(-.57,.57):
  for y in(-.28,.28):
   rod((x,y,.028),(x,y,.807),.026,steel,16);rod((x,y,.005),(x,y,.048),.044,rubber,16)
 block((0,0,.211),1.18,.59,.049,paint,.036,'Z')
 for y in (-.30,.30): rod((-.56,y,.727),(.56,y,.727),.018,black)
 tray((.365,.04,.893),.50,.40,.076,och)
 # adjustable lamp: base collar, hinged arm, reflector, underslung opal, switch cable
 rod((-.56,.24,.89),(-.56,.24,.943),.071,black,20)
 wire([(-.56,.24,.93),(-.62,.24,1.18),(-.47,.24,1.33)],.019,steel)
 for x,z in [(-.62,1.18),(-.47,1.33)]: rod((x,.21,z),(x,.27,z),.033,black,18)
 block((-.34,.24,1.322),.37,.095,.047,paint,.026,'Z');block((-.34,.24,1.296),.326,.061,.009,yellow,.018,'Z')
 bevelwire([(-.56,.27,.917),(-.613,.34,.90),(-.64,.42,.86),(-.64,.417,.64),(-.60,.284,.23)],.007,rubber)
 # worn clipboard with ticket and binding clip
 block((-.20,-.11,.899),.375,.245,.014,black,.016,'Z')
 block((-.32,-.11,.913),.035,.112,.012,steel,.008,'Z')
 begin('EN07_SampleCase')
 block((0,0,.102),.428,.282,.137,black,.049,'Z',.008);block((0,0,.172),.445,.300,.060,paint,.052,'Z',.009);block((0,0,.018),.387,.243,.033,rubber,.038,'Z')
 for x in (-.13,.13):
  block((x,-.15,.135),.046,.075,.014,steel,.009);cap(x,-.16,.145)
 bevelwire([(-.066,-.153,.076),(-.067,-.205,.076),(.067,-.205,.076),(.066,-.153,.076)],.01,rubber)
