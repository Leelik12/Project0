from kit import *
def led(k,x,y,z,c=cyan):
    k.disc(x,y,z,.011,.008,abs_,12);k.disc(x,y-.006,z,.006,.003,c,12)
def rail(k,x,y,h):
    k.box(x,y,h/2,.045,.045,h,alloy)
    for i in range(7):k.bolt(x,y-.024,(i+.5)*h/7,.005)
def feet(k,w,d):
    for x in (-w/2,w/2):
        for y in (-d/2,d/2):
            k.cyl((x,y,.013),(x,y,.047),.041,rub);k.cyl((x,y,.045),(x,y,.088),.024,alloy,8)
def rack(k,twin=False):
    w=1.2 if twin else .66;h=1.91 if twin else 2.01;d=.72;y=-d/2
    feet(k,w-.12,d-.14)
    for z in (.105,h-.065):k.box(0,0,z,w,d,.104,blue,.037,.009)
    for sign in (-1,1):
        x=sign*(w/2-.022);k.box(x,.018,h/2,.044,d-.09,h-.14,blue)
        for j in range(4):k.box(x+sign*.024,.09,.38+j*.37,.016,.42,.022,steel)
    k.box(0,.29,h/2,w-.075,.081,h-.13,coat)
    bays=[-.285,.285] if twin else [0];bw=.49 if twin else .5
    for j,x in enumerate(bays):
        k.box(x,-.18,.92,bw+.022,.22,1.66,abs_)
        for sg in (-1,1):rail(k,x+sg*(bw/2+.011),y+.008,h-.08)
        for i in range(7 if twin else 8):
            z=.49+.124*i; k.box(x,y+.028,z,bw-.018,.088,.109,steel if i in (0,4) else coat)
            k.front(x-.028,y-.018,z+.004,bw*.49,.009,.052,abs_)
            for t in range(8):
                k.front(x-.145+t*.026,y-.025,z+.005,.007,.008,.033,alloy)
            k.grip(x+.147,y-.027,z,.075,.026,alloy,.007)
            led(k,x-.212,y-.023,z,amber if i==4 else cyan)
        for xx in (x-.119,x+.119):k.fan(xx,y-.014,.285,.087)
        k.box(x,y+.015,h-.30,bw,.082,.19,blue)
        k.plate(1 if twin else 0,x,y-.029,h-.295,bw*.76,.096)
        k.front(x-.175,y-.033,h-.133,.085,.014,.013,cyan)
        if twin:
            for a in range(3):k.pipe([(x-.12+a*.06,-.34,.57),(x-.12+a*.06,-.415,.53),(x-.17+a*.028,-.427,.42),(x-.16+a*.02,-.331,.374)],.0055,cyan if a==0 else rub)
    if twin:
        k.group('PatchField',(0,-.3,h-.14))
        for i in range(12):
            xx=-.46+i*.085;k.front(xx,-.345,h-.143,.045,.028,.029,rub);k.front(xx,-.36,h-.14,.027,.005,.008,alloy)
def blade(k):
    k.box(0,0,.068,.51,.51,.113,alloy,.018);k.box(0,.015,.131,.48,.434,.019,blue)
    for a in range(2):
        for b in range(5):k.box(-.16+a*.32,-.13+b*.067,.147,.10,.043,.012,coat)
    for i in range(9):k.box(-.075+i*.018,.034,.165,.009,.165,.044,alloy,.003,.001)
    k.front(0,-.26,.068,.548,.036,.13,coat);k.plate(2,0,-.279,.068,.21,.068)
    for x in [-.193,.193]:
        k.group(('Left' if x<0 else 'Right')+'EjectLatch',(x,-.263,.08))
        k.grip(x,-.276,.076,.085,.054,rust,.008);k.bolt(x-.031,-.28,.071)
def ladder(k):
    for s in (-1,1):
        k.box(s*.17,0,.038,.023,1.86,.076,steel)
        for yy in (-.68,.64):
            k.box(s*.175,yy,.12,.026,.057,.18,steel);k.bolt(s*.175,yy-.032,.17)
    for j in range(10):k.box(0,-.81+.18*j,.018,.34,.031,.024,alloy)
    for j in range(6):
        x=-.115+.043*j;k.pipe([(x,-.94,.075),(x+.012,-.57,.087),(x-.019,.023,.074),(x+.016,.46,.085),(x,.94,.084)],.011 if j<4 else .017,rub if j not in (2,4) else [rust,blue][j==4])
    for yy in (-.56,.02,.57):
        k.pipe([(-.153,yy,.031),(-.143,yy,.109),(.146,yy,.109),(.151,yy,.032)],.0045,alloy)
    k.plate(3,0,-.946,.069,.20,.044)
def isolation(k):
    k.box(0,.018,.73,.60,.37,1.40,blue,.043,.012)
    k.front(0,-.188,.74,.54,.055,1.27,steel);k.box(0,-.222,1.14,.42,.034,.22,coat)
    k.plate(4,0,-.242,1.15,.38,.115);k.front(-.119,-.237,.922,.105,.034,.099,dark);k.plate(12,-.119,-.256,.922,.088,.039)
    for i in range(3):led(k,.032+i*.048,-.231,.919,amber if i==2 else cyan)
    for x in [-.20,.20]:
        for z in [.17,.72,1.31]:k.bolt(x,-.222,z)
    for i in range(5):k.front(.008,-.224,.21+i*.032,.293,.018,.011,abs_)
    k.group('DisconnectHandle',(0,-.227,.66))
    for x in (-.10,.10):k.disc(x,-.258,.66,.041,.087,alloy)
    k.pipe([(-.1,-.28,.66),(-.10,-.388,.55),(.1,-.388,.55),(.10,-.28,.66)],.019,rust)
    k.cyl((-.073,-.388,.55),(.073,-.388,.55),.026,rub)
def cell(k,mini=False):
    k.box(0,0,.143,.397,.286,.282,rub,.035,.01)
    k.box(0,.002,.148,.379,.267,.224,rust,.027)
    k.box(0,0,.277,.399,.287,.035,blue,.029)
    for x in [-.142,.142]:
        k.front(x,-.136,.14,.026,.02,.208,alloy)
        k.cyl((x,.054,.293),(x,.054,.313),.027,abs_);k.cyl((x,.054,.311),(x,.054,.328),.017,alloy,8)
    k.plate(7,0,-.135,.145,.2,.08)
    k.group('FoldCarryGrip',(0,0,.298));k.pipe([(-.091,.002,.294),(-.091,.002,.361),(.091,.002,.361),(.091,.002,.294)],.012,alloy);k.cyl((-.061,.002,.361),(.061,.002,.361),.018,rub)
def cart(k):
    k.box(0,0,.22,.69,.52,.085,blue,.04)
    for x in [-.265,.265]:
        for y in [-.18,.18]:
            k.box(x,y,.155,.069,.08,.105,alloy)
            k.cyl((x-.037,y,.087),(x+.037,y,.087),.087,rub,24)
            k.cyl((x-.04,y,.087),(x+.04,y,.087),.045,alloy)
    for x in (-.303,.303):k.pipe([(x,-.21,.255),(x,-.21,.64),(x,.175,.64),(x,.19,.25)],.016,alloy)
    k.pipe([(-.3,.19,.255),(-.3,.19,.86),(.30,.19,.86),(.30,.19,.255)],.022,steel);k.cyl((-.155,.19,.86),(.155,.19,.86),.029,rub)
    for x in (-.16,.16):
        k.box(x,0,.383,.27,.39,.245,rust,.018)
        for j in range(3):k.front(x,-.20,.31+j*.07,.237,.013,.012,rub)
        for xx in (-.085,.085):k.cyl((x+xx,.08,.505),(x+xx,.08,.527),.021,alloy,10)
    k.plate(5,0,-.263,.218,.268,.062)
def dock(k):
    feet(k,.52,.41);k.box(0,0,.118,.68,.56,.11,steel)
    k.box(0,.131,.715,.61,.22,1.17,blue,.038);k.box(0,.095,1.27,.64,.34,.13,rust)
    k.front(0,-.077,1.27,.467,.014,.083,coat);k.plate(6,0,-.088,1.27,.414,.075)
    for z in [.27,.52,.77]:
        k.box(0,-.038,z,.59,.395,.039,alloy);k.front(.01,.010,z+.121,.505,.026,.17,abs_)
        for xx in [-.188,-.054,.080,.214]:
            k.front(xx,-.008,z+.097,.038,.021,.054,rust);led(k,xx,-.009,z+.158)
    k.plate(12,0,-.011,1.065,.294,.083)
    k.group('Umbilical',(0,.1,.92));k.pipe([(.282,-.016,1.076),(.37,-.021,.98),(.386,-.04,.55),(.35,-.087,.41),(.287,-.127,.534),(.276,-.08,.7)],.014,rub)
def bench(k):
    w=1.58;d=.70
    for x in (-.67,.67):
        for y in [-.252,.252]:
            k.box(x,y,.427,.068,.068,.832,blue);k.cyl((x,y,.005),(x,y,.034),.055,rub)
    k.box(0,.03,.20,1.43,.57,.047,steel);k.box(0,.0,.861,w,d,.088,steel,.033)
    k.box(.31,.065,.924,.69,.414,.031,rub)
    k.box(-.405,.03,.689,.47,.54,.29,blue)
    for z in [.635,.754]:k.front(-.405,-.252,z,.444,.022,.097,coat);k.grip(-.405,-.265,z,.16,.024,alloy,.009)
    for x in (-.67,.67):k.box(x,.286,1.139,.038,.041,.50,alloy)
    k.box(0,.29,1.27,1.42,.061,.302,blue);k.plate(8,-.4,.257,1.298,.408,.098)
    for i in range(4):
        xx=-.046+i*.146;k.pipe([(xx,.252,1.32),(xx,.222,1.32),(xx,.222,1.18)],.004,alloy)
        k.cyl((xx,.218,1.28),(xx,.218,1.211),.012,rust if i%2 else rub);k.cyl((xx,.218,1.215),(xx,.218,1.156),.005,alloy)
    k.box(-.43,-.03,.984,.296,.22,.156,blue);k.plate(12,-.43,-.142,.999,.216,.062)
    for xx in [-.523,-.471,-.414]:k.disc(xx,-.154,.941,.012,.013,coat)
    for j in range(2):
        k.pipe([(-.51+j*.06,-.10,.917),(-.51+j*.06,-.24,.913),(-.27,-.28+j*.024,.917),(-.165,-.14+j*.047,.92)],.004,rub if j==0 else rust)
    k.group('ViseJaw',(.38,.115,.925))
    k.box(.38,.082,.95,.184,.146,.039,steel);k.box(.381,.115,1.0,.102,.056,.091,blue);k.box(.382,.010,.986,.097,.046,.069,blue)
    k.cyl((.38,-.068,.982),(.38,.109,.982),.012,alloy);k.cyl((.309,-.058,.982),(.457,-.058,.982),.006,alloy)
def manifold(k):
    k.box(0,.042,.46,.97,.10,.75,blue,.027)
    for z in [.18,.51]:
        k.cyl((-.51,-.08,z),(.51,-.08,z),.048,steel,28)
        for x in [-.432,-.195,.19,.43]:
            k.cyl((x-.016,-.08,z),(x+.016,-.08,z),.074,alloy,20)
        for x in (-.31,.31):k.pipe([(x,-.08,z),(x,-.082,z+.105),(x,.023,z+.107)],.022,rust)
    k.plate(9,-.18,-.012,.73,.35,.081)
    for x in [-.355,.355]:k.disc(x,-.12,.65,.051,.041,alloy);k.disc(x,-.143,.65,.042,.004,dark);k.cyl((x,-.147,.65),(x+.021,-.147,.674),.0025,cyan)
    k.group('ReturnValveWheel',(0,-.21,.51));k.disc(0,-.15,.51,.064,.11,rust);k.disc(0,-.211,.51,.023,.047,alloy)
    k.rim(0,-.24,.51,.137,.012,rust,48)
    for i in range(5):
        a=2*pi*i/5;k.cyl((0,-.222,.51),(.131*cos(a),-.24,.51+.131*sin(a)),.009,alloy)
def pump(k):
    k.box(0,0,.063,.76,.53,.106,steel,.035);k.box(-.14,.022,.233,.26,.29,.26,blue,.071,.012)
    k.cyl((-.055,.035,.246),(.28,.035,.246),.118,blue,32)
    for j in range(9):
        x=-.032+.034*j;k.cyl((x,.035,.246),(x+.012,.035,.246),.133,alloy,28)
    k.disc(-.15,-.132,.235,.141,.07,rust,32);k.disc(-.15,-.169,.235,.094,.03,blue)
    for i in range(6):
        a=2*pi*i/6;k.bolt(-.15+.112*cos(a),-.171,.235+.112*sin(a),.011)
    k.pipe([(-.17,.064,.31),(-.17,.068,.51),(-.35,.068,.53),(-.40,.068,.53)],.034,steel)
    k.cyl((-.37,.068,.53),(-.388,.068,.53),.052,rust)
    k.box(.12,.035,.397,.161,.147,.08,coat);k.plate(10,.103,-.264,.062,.243,.058)
    k.group('IntakeHose',(-.15,-.18,.235));k.pipe([(-.15,-.18,.235),(-.15,-.262,.232),(-.245,-.296,.154),(-.35,-.26,.117)],.028,rub)
def gate(k):
    w=1.82;h=2.16
    for x in [-.85,.85]:
        k.box(x,.034,h/2,.126,.211,h,blue,.026);k.box(x,-.079,1.12,.094,.035,1.76,steel)
        for z in [.21,.53,.85,1.17,1.49,1.81]:k.bolt(x,-.101,z)
    k.box(0,.016,h-.085,w,.25,.17,rust,.025);k.plate(11,0,-.112,h-.085,.44,.10)
    for s in (-1,1):
        x=s*.407
        k.group(('Port' if s<0 else 'Starboard')+'Leaf',(x,.019,0))
        k.box(x,.016,1.004,.787,.085,1.999,coat,.021)
        for z in [.34,.87,1.61]:
            k.front(x,-.040,z,.700,.040,.38 if z!=1.61 else .60,blue)
        k.front(x,-.069,1.62,.49,.032,.24,alloy);k.front(x,-.089,1.62,.45,.011,.204,dark)
        for a in [-.115,0,.115]:k.front(x+a,-.099,1.62,.011,.016,.207,steel)
        k.front(x,-.064,1.225,.643,.013,.026,rust);k.front(x-s*.32,-.063,.99,.032,.034,.49,alloy)
        k.grip(x-s*.273,-.078,1.074,.095,.032,alloy,.009)
    k.group('StatusLatch',(.82,-.1,1.2));k.box(.836,-.11,1.24,.136,.099,.302,abs_);k.plate(15,.836,-.162,1.277,.112,.053);led(k,.836,-.164,1.18,amber)
modules=[('B01_NarrowRack',lambda k:rack(k)),('B02_TwinRack',lambda k:rack(k,True)),('B03_BladeDrawer',blade),('B04_CableLadder',ladder),('B05_IsolationBoard',isolation),('B06_BatteryCart',cart),('B07_ChargeDock',dock),('B08_CellPack',cell),('B09_ReworkBench',bench),('B10_ValveManifold',manifold),('B11_SumpPump',pump),('B12_ServiceGate',gate)]
