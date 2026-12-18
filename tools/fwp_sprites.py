"""Free Warlock Pacts - generatore sprite pixel art (MVP).
Uso: python fwp_sprites.py <cartella_output>
Crea strisce orizzontali <nome>_<anim>_<W>x<H>.png (frame WxH, pivot in basso al centro)
e GIF di anteprima x8 in _anteprime/.
"""
import sys, os, math, json
from PIL import Image
OUT=sys.argv[1]
PAL={'o':'1a1220','s':'e0a878','S':'b07048','h':'6b3a24','H':'9a5a34','e':'1a1220',
'a':'9aa7b8','A':'5e6878','w':'dfe6ee','r':'a02a3a','R':'601828','b':'3a5aa8','B':'24346a','c':'6a8ad8',
'g':'e8c050','G':'a07828','l':'7a4a2a','L':'4a2a1a','k':'3a2a2a','p':'5ad1b0','P':'2a8a78',
'n':'6f9a3a','N':'3e5a20','y':'f0e040','W':'f0ece0','u':'6a6070','d':'8a5a34','D':'5a3a20','f':'b07a48',
'm':'3a3040','M':'564a5e','F':'f08030','Y':'ffd060','v':'4a3a6a','V':'2e2444','x':'7a6a9a',
'q':'8fa08a','Q':'5a6a58','t':'4f7a5a','T':'2f4a38','z':'7a7a80','Z':'4a4a52','i':'b8b8c0','j':'d04040',
'1':'c89060','2':'8a5a38','3':'8a5a3a','4':'5a3a24','5':'f0c8a0','6':'c89878','7':'c8c0b0','8':'8a8070'}
C={k:tuple(int(v[i:i+2],16) for i in (0,2,4))+(255,) for k,v in PAL.items()}
SHADOW=(20,10,30,110)
def grid(rows,w=24):
    for i,r in enumerate(rows): assert len(r)==w,(i,len(r),r)
    return rows
def paint(img,rows,dx=0,dy=0,rmap=None):
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c=='.': continue
            if rmap and c in rmap: c=rmap[c]
            X,Y=x+dx,y+dy
            if 0<=X<img.width and 0<=Y<img.height: img.putpixel((X,Y),C[c])
def px(img,x,y,c):
    if 0<=x<img.width and 0<=y<img.height: img.putpixel((x,y),C[c] if isinstance(c,str) else c)
def line(img,x0,y0,x1,y1,c,outline=True):
    pts=[];n=max(abs(x1-x0),abs(y1-y0),1)
    for i in range(n+1):
        pts.append((round(x0+(x1-x0)*i/n),round(y0+(y1-y0)*i/n)))
    if outline:
        for (x,y) in pts:
            for ox,oy in ((1,0),(-1,0),(0,1),(0,-1)):
                if (x+ox,y+oy) not in pts and 0<=x+ox<img.width and 0<=y+oy<img.height and img.getpixel((x+ox,y+oy))[3]<200: px(img,x+ox,y+oy,'o')
    for (x,y) in pts: px(img,x,y,c)
    return pts
E='.'*24
HEAD=[E,E,E,
".........oooooo.........",
"........osssssso........",
"........osssssso........",
"........osesseso........",
"........osssssSo........",
"........oSssssSo........",
".........oSSSSo.........",
"..........oSSo.........."]
TORSO=[
".......oooooooooo.......",
"......ouuuuuuuuuuo......",
".....osuuuuuuuuuuso.....",
".....osuuuuuuuuuuso.....",
".....osuuuuuuuuuuso.....",
".....osuuuuuuuuuuso.....",
".....osuuuuuuuuuuso.....",
".....oSouuuuuuuuoSo.....",
"......o.ouuuuuuo.o......",
"........ouuuuuuo........"]
OUTFIT={
'guerriero':[
".......oooooooooo.......",
"......owwaaaaaawwo......",
".....oAwaaaaaaaawAo.....",
".....oAaawaaaaaaaAo.....",
".....oAaaawaaaaaaAo.....",
".....osAaaaaaaaaAso.....",
".....osAAaaaaaaAAso.....",
".....oSoLLLggLLLoSo.....",
"......o.oRRRRRRo.o......",
"........oRrrrrRo........"],
'maga':[
".......oooooooooo.......",
"......obbbbbbbbbbo......",
".....obbbcbbbbbbbBo.....",
".....obbbcbbgbbbbBo.....",
".....obbcbbbgbbbbBo.....",
".....obbbbbbgbbbBBo.....",
".....oBbbbbbgbbbBBo.....",
".....oSoggggggggoSo.....",
"........obbgbbBo........",
"........obbgbbBo........"],
'ladra':[
".......ooooooooooo......",
"......ovvvvvvvvvvVo.....",
".....ovxvlllllllvVo.....",
".....osvlllLllllvso.....",
".....osvllLlllllvso.....",
".....osvlllllllLvso.....",
".....osVllLlllllVso.....",
".....oSoLLLggLLLoSo.....",
"......o.okkkkkko.o......",
"........okkkkkko........"],
'chierico':[
".......oooooooooo.......",
"......oaaaaaaaaaao......",
".....oAaWWWWWWWWaAo.....",
".....oAaWWWggWWWaAo.....",
".....osaWggggggWaso.....",
".....osaWWWggWWWaso.....",
".....osAWWWggWWW7so.....",
".....oSo7WWggWW7oSo.....",
"......o.oWWWWWWo.o......",
"........o777777o........"],
'bandito':[
".......oooooooooo.......",
"......ollllllllllo......",
".....oslLllllllllso.....",
".....osllllllLlllso.....",
".....osDlllllllllso.....",
".....osllllLlllllso.....",
".....osLlllllllLlso.....",
".....oSokkkGGkkkoSo.....",
"......o.oDDDDDDo.o......",
"........oDddddDo........"],
'ghoul':[
".......oooooooooo.......",
"......oQkQQkQQQkQo......",
".....oqQkkqkkQkkQqo.....",
".....oqkkkkkkkkkkqo.....",
".....oqkQkkkqkkkkqo.....",
".....oqkkkkkkkQkkqo.....",
".....oqkkqkkkkkkkqo.....",
".....oQokkkkkkkkoQo.....",
"......o.okkkkkko.o......",
"........okQkkQko........"],
}
SKIRT=[
".......obbbgbbbBo.......",
".......obbbgbbbBo.......",
".......obbcgbbbBo.......",
"......obbbcgbbbbBo......",
"......obbbbgbbbbBo......",
"......obbbbgbbbBBo......",
"......oBBBBGBBBBBo......"]
HEADWEAR={
'guerriero':[E,E,E,
".........oooooo.........",
"........oawwaaAo........",
"........oaaaaaAo........",
"........oAesseAo........",
"........oAssssAo........"],
'maga':[
"............oo..........",
"...........obBo.........",
"..........obbBo.........",
".........obbbbBo........",
"......obbbbbbbbbbBo.....",
"......oooooooooooooo....."[:24]],
'ladra':[E,E,
".........oooooo.........",
"........ovvvvvvo........",
".......ovvvvvvvVo.......",
".......ovsssssvVo.......",
".......ovesseseVo.......",
".......ovsssssSVo.......",
".......oVSssssSVo.......",
"........oVSSSSVo........"],
'chierico':[E,E,E,
".........oooooo.........",
"........ohhhhhho........",
"........ohHsssho........"],
'bandito':[E,E,E,
".........oooooo.........",
"........orrrrrRo........",
"........oRssssRo........",
"........osesseso........",
"........orrrrrRo........",
"........oRrrrrRo........"],
'ghoul':[E,E,E,E,
"........oqqqqqqo........",
"........oqQqqQqo........",
"........oqjqqjqo........",
"........oqQqqqQo........",
"........oQWoWoQo........",
".........oQQQQo........."],
}
LEGC={'guerriero':('l','k'),'ladra':('V','k'),'chierico':('a','k'),'bandito':('D','k'),'ghoul':('Q','Q'),'maga':('u','k')}
FW,FH=32,32;OX=4  # frame 32x32, character drawn with x offset 4
def legs(img,lo,ro,ll,rl,pants,boots,sit=False):
    for (bx,off,lift) in ((9,lo,ll),(13,ro,rl)):
        x0=bx+off+OX; bottom=28-lift
        if sit:
            # bent legs: short shin, knees forward
            for y in range(24,28):
                px(img,x0-1,y,'o');px(img,x0+2,y,'o');px(img,x0,y,pants);px(img,x0+1,y,pants)
            for x in range(x0-1,x0+3): px(img,x,28,'o')
            px(img,x0,27,boots);px(img,x0+1,27,boots)
            continue
        for y in range(21,bottom+1):
            col=boots if y>=bottom-1 else pants
            px(img,x0-1,y,'o');px(img,x0+2,y,'o');px(img,x0,y,col);px(img,x0+1,y,col)
        for x in range(x0-2,x0+3): px(img,x,bottom+1,'o')
        px(img,x0-1,bottom,boots);px(img,x0-2,bottom,'o')
def shadow(img,cx=16,w=5,y=29):
    for yy,ww in ((y,w),(y+1,w-1)):
        for x in range(cx-ww,cx+ww):
            if img.getpixel((x,yy))[3]==0: img.putpixel((x,yy),SHADOW)
def weapon(img,kind,pose,bob,dx):
    hx,hy=17+OX+dx,18+bob  # right hand
    lx,ly=6+OX+dx,18+bob   # left hand
    if kind=='guerriero':
        P={'rest':((hx+1,hy-1),(hx+1,hy-13)),'up':((hx,hy-5),(hx+4,hy-16)),'fwd':((hx-2,hy-3),(hx-14,hy-9)),'low':((hx,hy),(hx-6,hy+6))}[pose]
        (a,b),(c,d)=P; line(img,a,b,c,d,'w'); px(img,a,b,'G')
        gx,gy=a,b
        for ox in (-1,1): px(img,gx+ox,gy,'G') if pose=='rest' else None
    elif kind in ('ladra','bandito'):
        P={'rest':((hx,hy),(hx,hy-4)),'up':((hx,hy-4),(hx+2,hy-9)),'fwd':((hx-3,hy-2),(hx-10,hy-5)),'low':((hx,hy),(hx-3,hy+3))}[pose]
        (a,b),(c,d)=P; line(img,a,b,c,d,'i'); px(img,a,b,'L')
        if kind=='ladra': line(img,lx,ly,lx-1,ly-4,'i'); px(img,lx,ly,'L')
    elif kind=='chierico':
        P={'rest':((hx,hy),(hx,hy-7)),'up':((hx,hy-5),(hx+3,hy-12)),'fwd':((hx-2,hy-3),(hx-9,hy-7)),'low':((hx,hy),(hx-4,hy+4))}[pose]
        (a,b),(c,d)=P; line(img,a,b,c,d,'d')
        for ox,oy in ((0,0),(1,0),(0,1),(1,1),(-1,0),(0,-1)): px(img,c+ox,d+oy,'A')
        px(img,c,d,'a')
        # shield on left arm
        for y in range(ly-6,ly+1):
            for x in range(lx-3,lx+2):
                px(img,x,y,'o' if x in (lx-3,lx+1) or y in (ly-6,ly) else ('g' if x==lx-1 or y==ly-3 else 'W'))
    elif kind=='maga':
        top=4+bob if pose!='up' else 1+bob
        sx=OX+4+dx
        for y in range(top,28):
            yy=y
            px(img,sx,yy,'d' if y>top+1 else 'p'); px(img,sx-1,yy,'o')
            px(img,sx+1,yy,'o' if not (15+bob<=y<=17+bob) else 'S')
        px(img,sx,top-1,'o'); px(img,sx,top,'Y')
    elif kind=='ghoul':
        for x0,y0 in ((hx,hy),(lx,ly)):
            for i in range(3): px(img,x0-1+i,y0+1,'W'); px(img,x0-1+i,y0+2,'o')
def glow(img,x,y,r,c1='p',c2='W'):
    for yy in range(y-r,y+r+1):
        for xx in range(x-r,x+r+1):
            d=abs(xx-x)+abs(yy-y)
            if d<=r: px(img,xx,yy,c2 if d<=r//2 else c1)
def figure(kind,bob=0,lo=0,ro=0,ll=0,rl=0,dx=0,pose='rest',sit=False,skin=None,hair=None,fx=None):
    im=Image.new('RGBA',(FW,FH),(0,0,0,0)); shadow(im)
    rm=dict(skin or {})
    if kind=='ghoul': rm.update({'s':'q','S':'Q'})
    sb=bob+(4 if sit else 0)
    pants,boots=LEGC[kind]
    if kind!='maga': legs(im,lo+dx,ro+dx,ll,rl,pants,boots,sit)
    else:
        if sit: legs(im,dx,dx,0,0,'b','k',True)
        else:
            for (bx,off) in ((9,lo),(13,ro)):
                for x in range(bx+off+dx-1+OX,bx+off+dx+3+OX): px(im,x,28,'o' if x in (bx+off+dx-1+OX,bx+off+dx+2+OX) else 'k'); px(im,x,29,'o')
    if kind=='maga' and pose=='rest' or kind!='maga': weapon_after=True
    hb=sb+(1 if kind=='ghoul' else 0)
    paint(im,TORSO,OX+dx,10+sb,rm); paint(im,OUTFIT[kind],OX+dx,10+sb,rm)
    if kind=='maga' and not sit:
        sk=list(SKIRT)
        if lo<0: sk=[r[1:]+'.' for r in sk[:4]]+sk[4:]
        if ro>0: sk=sk[:4]+['.'+r[:-1] for r in sk[4:]]
        paint(im,sk,OX+dx,20+sb,rm)
    paint(im,HEAD,OX+dx-(1 if kind=='ghoul' else 0),hb,rm)
    if kind=='maga':
        hc=hair or {'h':'h','H':'H'}
        for y in range(5,13):
            for x in (7,16):
                px(im,x+OX+dx,y+sb,hc['h'] if y<12 else 'o')
            if y<12: px(im,6+OX+dx,y+sb,'o'); px(im,17+OX+dx,y+sb,'o')
    if kind=='chierico' and hair:
        rm2=dict(rm); rm2.update(hair)
        paint(im,HEADWEAR[kind],OX+dx,hb,rm2)
    else:
        paint(im,HEADWEAR[kind],OX+dx-(1 if kind=='ghoul' else 0),hb,rm)
    weapon(im,kind,pose,sb,dx)
    if fx=='cast1': glow(im,OX+4+dx,1+sb,1)
    if fx=='cast2': glow(im,OX+4+dx,1+sb,3)
    if fx=='cast3':
        glow(im,OX+1+dx,2+sb,2)
        for i in range(4): px(im,OX-2-i*2+dx+3,2+sb+(i%2),'p')
    if fx=='mug':
        hx,hy=17+OX+dx,18+sb-4
        for y in range(hy-3,hy+1):
            for x in range(hx-1,hx+2): px(im,x,y,'o' if x!=hx or y==hy-3 else 'f')
    return im
def tint(im,col=(255,255,255),a=0.35):
    out=im.copy();p=out.load()
    for y in range(out.height):
        for x in range(out.width):
            r,g,b,al=p[x,y]
            if al>200: p[x,y]=(int(r+(col[0]-r)*a),int(g+(col[1]-g)*a),int(b+(col[2]-b)*a),al)
    return out
def strip_shadow(im):
    out=im.copy();p=out.load()
    for y in range(out.height):
        for x in range(out.width):
            if p[x,y]==SHADOW: p[x,y]=(0,0,0,0)
    return out
def lying(stand,breath=0,eyes_x=False):
    fig=strip_shadow(stand).rotate(90,expand=True)  # head to the left
    bb=fig.getbbox(); fig=fig.crop(bb)
    im=Image.new('RGBA',(FW,FH),(0,0,0,0))
    w,h=fig.size; x0=(FW-w)//2; y0=FH-2-h
    shadow(im,16,min(14,w//2+1),FH-3)
    if breath: # lift chest
        top=fig.crop((0,0,w,h//2)); im.alpha_composite(fig,(x0,y0)); im.alpha_composite(top,(x0,y0-1))
    else: im.alpha_composite(fig,(x0,y0))
    return im
def kneel(stand):
    s=strip_shadow(stand); im=Image.new('RGBA',(FW,FH),(0,0,0,0)); shadow(im)
    up=s.crop((0,0,FW,21)); lo=s.crop((0,21,FW,30))
    im.alpha_composite(lo.crop((0,4,FW,9)),(0,25)); im.alpha_composite(up,(1,4))
    return im
def tilt(stand,deg):
    s=strip_shadow(stand); r=s.rotate(deg,resample=Image.NEAREST,center=(16,29))
    im=Image.new('RGBA',(FW,FH),(0,0,0,0)); shadow(im); im.alpha_composite(r); return im
def hero_anims(kind,**kw):
    F=lambda **a: figure(kind,**{**kw,**a})
    A={}
    A['idle']=[F(),F(),F(bob=1),F(bob=1)]
    A['walk']=[F(lo=0,ro=-1,ll=1),F(bob=-1,rl=1),F(lo=-1,ro=0,rl=1) if False else F(lo=1,ro=-1,rl=1)][:0] or [F(ro=-1,ll=1),F(bob=-1,rl=1),F(lo=1,rl=0,ll=0,ro=0),F(bob=-1,ll=1)]
    A['walk']=[F(lo=-1,ro=1),F(bob=-1,rl=1),F(lo=1,ro=-1),F(bob=-1,ll=1)]
    if kind=='maga':
        A['attack']=[F(pose='up',fx='cast1'),F(pose='up',fx='cast2'),F(dx=-1,pose='up',fx='cast3'),F()]
        A['cast']=A['attack']
    else:
        A['attack']=[F(dx=1,pose='up'),F(dx=-3,pose='fwd'),F(dx=-2,pose='low'),F()]
        if kind=='chierico': A['cast']=[F(pose='up',fx=None),F(pose='up',fx='cast2'),F(pose='up',fx='cast2'),F()]
    st=F()
    A['hit']=[tint(F(dx=1)),F(dx=1)]
    A['down']=[lying(st),lying(st,breath=1)]
    A['death']=[tint(F(dx=1),(255,80,80),0.25),kneel(st),tilt(kneel(st),-35),lying(st)]
    if kind not in ('ghoul','bandito'):
        A['sit']=[F(sit=True),F(sit=True,fx='mug'),F(sit=True,bob=1,fx='mug'),F(sit=True,bob=1)]
    return A
# ---------- procedural monsters (shape + shading + auto outline) ----------
class Canvas:
    def __init__(s,w,h): s.w,s.h=w,h; s.c=[[None]*w for _ in range(h)]
    def set(s,x,y,k):
        if 0<=x<s.w and 0<=y<s.h: s.c[y][x]=k
    def ellipse(s,cx,cy,rx,ry,k,hi=None,lo=None):
        for y in range(int(cy-ry),int(cy+ry)+1):
            for x in range(int(cx-rx),int(cx+rx)+1):
                dx,dy=(x-cx)/max(rx,.5),(y-cy)/max(ry,.5)
                if dx*dx+dy*dy<=1.0:
                    kk=k
                    if lo and dx*0.4+dy*0.9>0.45: kk=lo
                    if hi and dx*0.5+dy*0.8<-0.6: kk=hi
                    s.set(x,y,kk)
    def rect(s,x0,y0,x1,y1,k):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.set(x,y,k)
    def image(s,outline=True):
        im=Image.new('RGBA',(s.w,s.h),(0,0,0,0))
        for y in range(s.h):
            for x in range(s.w):
                if s.c[y][x]: im.putpixel((x,y),C[s.c[y][x]])
                elif outline and any(0<=x+ox<s.w and 0<=y+oy<s.h and s.c[y+oy][x+ox] for ox,oy in ((1,0),(-1,0),(0,1),(0,-1))):
                    im.putpixel((x,y),C['o'])
        return im
def wolf(bob=0,lunge=0,mouth=False,legph=0,dead=False):
    W,H=32,32; cv=Canvas(W,H); b=bob; X=lunge
    if not dead:
        # legs (4) with phase
        for i,lx in enumerate((8,11,20,23)):
            off=(1 if (i+legph)%2 else 0)
            cv.rect(lx+X+off,22,lx+X+off+1,28,'Z' if i in (1,3) else 'z')
    yb=18+b+(5 if dead else 0)
    cv.ellipse(15+X,yb,10,5,'z','i','Z')               # body
    cv.ellipse(8+X,yb-2,4,4,'z','i','Z')               # chest
    for i in range(5): cv.set(4+X-i, yb-3-i//2,'z'); cv.set(4+X-i, yb-2-i//2,'Z')  # tail
    hx=25+X; hy=yb-5
    cv.ellipse(hx,hy,4,3,'z','i','Z')                   # head
    cv.rect(hx+2,hy,hx+6,hy+1,'z'); cv.rect(hx+2,hy+2,hx+5,hy+2,'Z' if not mouth else None)  # snout
    if mouth:
        cv.rect(hx+3,hy+3,hx+6,hy+3,'Z'); cv.set(hx+4,hy+2,'W'); cv.set(hx+6,hy+2,'W'); cv.set(hx+3,hy+2,'j')
    cv.set(hx+6,hy,'o')
    cv.set(hx-2,hy-4,'Z');cv.set(hx-1,hy-4,'z');cv.set(hx-2,hy-3,'z');cv.set(hx,hy-5,'Z')  # ears
    im=cv.image()
    px(im,hx+1,hy-1,'o' if dead else 'y')
    if dead: px(im,hx,hy-2,'o'); px(im,hx+2,hy,'o')
    out=Image.new('RGBA',(W,H),(0,0,0,0)); shadow(out,16,10,29); out.alpha_composite(im); return out
def troll(bob=0,lunge=0,arm=0,dead=0):
    W,H=48,48; cv=Canvas(W,H); X=lunge; b=bob
    if dead<2:
        cv.rect(16+X,34,20+X,44,'T'); cv.rect(27+X,34,31+X,44,'T')           # legs
        cv.rect(14+X,43,21+X,45,'T'); cv.rect(26+X,43,33+X,45,'T')           # feet
    dy=b+(6 if dead==1 else 0)
    cv.ellipse(24+X,27+dy,12,10,'t','n','T')        # belly/torso
    cv.ellipse(24+X,17+dy,10,6,'t','n','T')         # shoulders hunch
    cv.rect(17+X,33+dy,31+X,36+dy,'l'); cv.rect(22+X,33+dy,26+X,38+dy,'L')  # loincloth
    # arms long; arm=0 rest, 1 raised, 2 smash (forward/right)
    for side in (-1,1):
        sx=24+X+side*11
        if arm==1 and side==1: pts=[(sx,16+dy),(sx+3,8+dy),(sx+4,2+dy)]
        elif arm==2 and side==1: pts=[(sx,16+dy),(sx+6,22+dy),(sx+11,30+dy)]
        else: pts=[(sx,16+dy),(sx+side*2,26+dy),(sx+side*2,36+dy)]
        for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
            n=max(abs(x1-x0),abs(y1-y0))
            for i in range(n+1):
                x=round(x0+(x1-x0)*i/n); y=round(y0+(y1-y0)*i/n)
                cv.ellipse(x,y,2.2,2.2,'t','n','T')
        fx,fy=pts[-1]; cv.ellipse(fx,fy,3,3,'t','n','T')
    hx,hy=24+X,10+dy
    cv.ellipse(hx,hy,6,5,'t','n','T')
    cv.rect(hx-4,hy-6,hx+3,hy-5,'T')                 # hair tuft
    im=cv.image()
    px(im,hx-3,hy,'y' if not dead else 'o'); px(im,hx+2,hy,'y' if not dead else 'o')
    for t in (hx-3,hx+3): px(im,t,hy+3,'W'); px(im,t,hy+2,'W')     # tusks
    px(im,hx-1,hy+3,'o');px(im,hx,hy+3,'o');px(im,hx+1,hy+3,'o')
    px(im,hx,hy+1,'N')
    out=Image.new('RGBA',(W,H),(0,0,0,0))
    for yy,ww in ((45,14),(46,12)):
        for x in range(24-ww,24+ww): out.putpixel((x,yy),SHADOW)
    out.alpha_composite(im); return out
GOB=[E,E,E,
"........oooooo..........",
".oo....onnnnnno....oo...",
".ono..onnnnnnnno..ono...",
"..onoonnynnnynnoonno....",
"...onnnnnNnnnnnnnno.....",
".....onnWoWoWnnNo.......",
"......oNnnnnnNNo........",
".......ooNNNNoo.........",
"......olllllllllo.......",
".....onlllLllllno.......",
"....onnlllLlllllnno.....",
"....onolllLllllllono....",
"...owonLLLLLLLLLonoo....",
"..owo.olllllllllo.o.....",
".owo...olllllllo........",
".oo....onnoonnno........",
".......onnoonnno........",
"......oNNoooNNNo........",
"......oooo..oooo........",E,E]
def goblin(bob=0,dx=0,legsw=0):
    im=Image.new('RGBA',(FW,FH),(0,0,0,0)); shadow(im,16,6,29)
    g=grid(GOB)
    paint(im,g[18:],4+legsw,26-18+18-18+8,None) if False else paint(im,g[18:],4,8+18)
    paint(im,g[:18],4+dx,8+bob)
    return im
def goblin_anims():
    A={'idle':[goblin(),goblin(),goblin(1),goblin(1)],
       'attack':[goblin(0,1),goblin(0,-3),goblin(1,-2),goblin()]}
    st=goblin(); A['hit']=[tint(goblin(0,1)),goblin(0,1)]
    A['death']=[tint(goblin(0,1),(255,80,80),.25),tilt(goblin(1),-20),tilt(goblin(2),-50),lying(st)]
    return A
def wolf_anims():
    A={'idle':[wolf(),wolf(),wolf(1),wolf(1)],
       'walk':[wolf(legph=0),wolf(-1,legph=1),wolf(legph=0,lunge=0),wolf(-1,legph=1)],
       'attack':[wolf(1,-2),wolf(-1,4,True),wolf(0,3,True),wolf()],
       'hit':[tint(wolf(0,-1)),wolf(0,-1)],
       'death':[tint(wolf(0,-1),(255,80,80),.25),wolf(2),wolf(4),wolf(dead=True)]}
    return A
def troll_anims():
    A={'idle':[troll(),troll(),troll(1),troll(1)],
       'attack':[troll(0,-1,1),troll(-1,-2,1),troll(1,3,2),troll(1,2,2),troll()],
       'hit':[tint(troll(0,-1)),troll(0,-1)]}
    tr=strip_shadow(troll()).rotate(90,expand=True); tr=tr.crop(tr.getbbox()); fin=Image.new('RGBA',(48,48),(0,0,0,0))
    for yy,ww in ((45,16),(46,14)):
        for x in range(24-ww,24+ww): fin.putpixel((x,yy),SHADOW)
    fin.alpha_composite(tr,((48-tr.width)//2,46-tr.height))
    A['death']=[tint(troll(0,-1),(255,80,80),.25),troll(2),troll(4,dead=1),fin]
    return A
# ---------- output ----------
INDEX=[]
FPS={'idle':5,'walk':8,'attack':10,'cast':8,'hit':8,'down':2,'death':8,'sit':4}
LOOP={'idle','walk','down','sit'}
def save(group,name,anim,frames):
    w,h=frames[0].size; d=os.path.join(OUT,'Assets','_Project','Art','Sprites',group,name); os.makedirs(d,exist_ok=True)
    sheet=Image.new('RGBA',(w*len(frames),h),(0,0,0,0))
    for i,f in enumerate(frames): sheet.paste(f,(i*w,0))
    fn=f'{name.lower()}_{anim}_{w}x{h}.png'; sheet.save(os.path.join(d,fn))
    INDEX.append({'file':f'{group}/{name}/{fn}','anim':anim,'frames':len(frames),'w':w,'h':h,'fps':FPS[anim],'loop':anim in LOOP})
    pv=os.path.join(OUT,'_anteprime'); os.makedirs(pv,exist_ok=True)
    big=[]
    for f in frames:
        bg=Image.new('RGBA',(w*6,h*6),(40,34,48,255)); bg.alpha_composite(f.resize((w*6,h*6),Image.NEAREST)); big.append(bg.convert('RGB'))
    big[0].save(os.path.join(pv,f'{name.lower()}_{anim}.gif'),save_all=True,append_images=big[1:],duration=int(1000/FPS[anim]),loop=0)
HEROES=['guerriero','ladra','maga','chierico']
for k in HEROES:
    for a,fr in hero_anims(k).items(): save('Eroi',k.capitalize(),a,fr)
for k in ('bandito','ghoul'):
    A=hero_anims(k); A.pop('sit',None); A.pop('cast',None); A.pop('down',None)
    for a,fr in A.items(): save('Nemici',k.capitalize(),a,fr)
for a,fr in goblin_anims().items(): save('Nemici','Goblin',a,fr)
for a,fr in wolf_anims().items(): save('Nemici','Lupo',a,fr)
for a,fr in troll_anims().items(): save('Nemici','Troll',a,fr)
# modular variants sheet (skin x hair) for reference
SK=[None,{'s':'1','S':'2'},{'s':'3','S':'4'},{'s':'5','S':'6'}]
HR=[{'h':'h','H':'H'},{'h':'g','H':'Y'},{'h':'o','H':'M'},{'h':'R','H':'r'}]
var=Image.new('RGBA',(32*16,32),(0,0,0,0))
for i,k in enumerate(HEROES):
    for j in range(4): var.paste(figure(k,skin=SK[j],hair=HR[j]),((i*4+j)*32,0))
d=os.path.join(OUT,'_anteprime'); var.save(os.path.join(d,'varianti_modulari.png'))
json.dump(INDEX,open(os.path.join(OUT,'Assets','_Project','Art','Sprites','sprites_index.json'),'w'),indent=1)
# overview board
rows=[]
for e in INDEX:
    rows.append(e)
names=sorted(set(e['file'].split('/')[1] for e in INDEX),key=lambda n:(n not in [h.capitalize() for h in HEROES],n))
lines=[]
for n in names:
    for e in INDEX:
        if e['file'].split('/')[1]==n: lines.append(e)
H=sum(e['h']+2 for e in lines); Wd=max(e['w']*e['frames'] for e in lines)+60
board=Image.new('RGBA',(Wd,H),(40,34,48,255)); y=0
for e in lines:
    im=Image.open(os.path.join(OUT,'Assets','_Project','Art','Sprites',e['file'])); board.alpha_composite(im,(60,y)); y+=e['h']+2
board.resize((board.width*3,board.height*3),Image.NEAREST).convert('RGB').save(os.path.join(d,'tutti_x3.png'))
print(len(INDEX),'sheets')
