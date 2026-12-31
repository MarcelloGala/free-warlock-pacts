# Fa svanire i disegni del sogno: dal centro in fuori i pixel si sciolgono in nebbia viola e in briciole che si allontanano.
import numpy as np
from PIL import Image
def gaussian_filter(a,sig,mode=None):
    sig=(sig,)*a.ndim if np.isscalar(sig) else sig      # sfocatura circolare via FFT
    f=np.fft.fftn(a)
    for i,s in enumerate(sig):
        q=np.fft.fftfreq(a.shape[i]); g=np.exp(-2*(np.pi*q*s)**2); f=f*g.reshape([-1 if j==i else 1 for j in range(a.ndim)])
    return np.fft.ifftn(f).real
B=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16+1/32
def rumore(n,h,w,sig,seme):
    r=np.random.default_rng(seme).random((n,h,w)); r=gaussian_filter(r,(1.3,sig,sig),mode=('wrap','reflect','reflect'))
    return (r-r.mean())/r.std()
def svanisci(frames,centro,raggi,forza=1.,seme=3,tinta=((58,34,104),(116,74,190),(178,140,240)),dentro=.45):
    n=len(frames); a=[np.array(f.convert('RGBA')).astype(float) for f in frames]; h,w=a[0].shape[:2]
    y,x=np.mgrid[:h,:w]; e=np.hypot((x-centro[0])/raggi[0],(y-centro[1])/raggi[1])
    N=rumore(n,h,w,7,seme)*.17+rumore(n,h,w,2.2,seme+1)*.07
    fisso=gaussian_filter(np.random.default_rng(seme+5).standard_normal((h,w)),13); fisso/=fisso.std()
    b=np.tile(B,(h//4+1,w//4+1))[:h,:w]; T=np.array(tinta); out=[]
    rng=np.random.default_rng(seme+9); m0=a[0][...,3]>128
    for k in range(n):
        f=a[k]; m=f[...,3]>128
        s=1-e*forza+N[k]+fisso*.13*np.clip((e-.2)/.3,0,1); s=np.where(e<dentro*.5,1,s)
        vivo=m&(s>b*.34)                       # il bordo si sgrana
        o=np.zeros_like(f); o[vivo]=f[vivo]; o[vivo,3]=255
        t=np.clip((.55-s)/.5,0,1)[...,None]*.8   # verso il bordo si scolora in viola
        lum=f[...,:3].mean(-1,keepdims=True)/255
        viola=T[0]+(T[1]-T[0])*np.clip(lum*3,0,1)
        o[...,:3]=np.where(vivo[...,None],f[...,:3]*(1-t)+viola*t,o[...,:3])
        # fantasma: dove non c'è più restano pochi punti
        g=m&~vivo&(b<.36+s*.45); o[g,:3]=T[0]*.9; o[g,3]=255
        out.append(o)
    # briciole: partono dal bordo svanito e vanno in fuori, un giro ogni ciclo
    s0=1-e*forza+fisso*.13; ys,xs=np.where(m0&(s0<.42)&(s0>-.25)); 
    for i in rng.choice(len(ys),min(len(ys),int(len(ys)*.05)),replace=False):
        px,py=xs[i],ys[i]; d=np.array([px-centro[0],py-centro[1]],float); d/=np.hypot(*d)+1e-6; f0=rng.random(); v=rng.uniform(8,26); c=T[rng.integers(1,3)]; gr=rng.random()<.25
        for k in range(n):
            u=(k/n+f0)%1; q=int(px+d[0]*v*u+np.sin(u*6+f0*9)*2); z=int(py+d[1]*v*u-6*u)
            if u<.85 and 0<=q<w-1 and 0<=z<h-1:
                for dx in range(2 if gr and u<.4 else 1):
                    out[k][z,q+dx]=(*((c*(1-u*.6))),255)
    return [Image.fromarray(o.clip(0,255).astype('uint8')) for o in out]
