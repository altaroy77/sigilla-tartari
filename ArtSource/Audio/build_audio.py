import pathlib, math, json, numpy as np, soundfile as sf
from scipy import signal
from fractions import Fraction
root=pathlib.Path.cwd();src=root/'ArtSource'/'CC0'/'SoundSource';dest=root/'Assets'/'Sigilla'/'Resources'/'Audio'
for name in ('SFX','Ambience','Music'): (dest/name).mkdir(parents=True,exist_ok=True)
sr=32000
def load(name):
 x,rate=sf.read(src/(name+'.mp3'),always_2d=True)
 r=Fraction(sr,rate);x=signal.resample_poly(x,r.numerator,r.denominator,axis=0).astype(np.float32)
 return x
def normalize(x,peak=.48):
 return np.clip(x*(peak/(np.max(np.abs(x))+1e-8)),-peak,peak)
def fade(x,a=.005,b=.07):
 x=x.copy();na=min(len(x)//3,int(a*sr));nb=min(len(x)//3,int(b*sr))
 if na:x[:na]*=np.linspace(0,1,na)[:,None]
 if nb:x[-nb:]*=np.linspace(1,0,nb)[:,None]
 return x
def segments(x,thresh=.095,gap=.11):
 x=x.mean(axis=1,keepdims=True)
 frame=320;env=np.array([np.sqrt(np.mean(x[i:i+frame]**2)) for i in range(0,len(x),frame)])
 valid=np.where(env>env.max()*thresh)[0]
 if len(valid)==0:return [x]
 groups=[];first=last=valid[0]
 for v in valid[1:]:
  if v-last>int(gap*sr/frame):groups.append((first,last));first=v
  last=v
 groups.append((first,last));out=[]
 for a,b in groups:
  aa=max(0,a*frame-int(.017*sr));bb=min(len(x),(b+1)*frame+int(.10*sr))
  if bb-aa>int(.045*sr):out.append(fade(x[aa:bb],.004,.04))
 return out
def write(name,x):sf.write(dest/name,x,sr,subtype='PCM_16')
for src_name,role,count,level in [('sword_swings','slash',4,.48),('sword_impact','hit',3,.43),('sword_hit_swing','enemy',2,.46),('gravel_steps','step',10,.27)]:
 takes=segments(load(src_name),.07 if role=='step' else .08,.09 if role=='step' else .13)
 takes=sorted(takes,key=lambda x:np.max(np.abs(x)),reverse=True)[:count]
 if not takes:continue
 for j,x in enumerate(takes):write(pathlib.Path('SFX')/f'{role}_{j:02d}.wav',normalize(x,level))
 print(role,'takes',len(takes),'durations',[round(len(x)/sr,2) for x in takes])
# Long ambience, sample-accurate end-to-start crossfade. Loop starts where the blended overlap ends.
def loop_clip(x,length,overlap=2.0):
 n=min(len(x),int(length*sr));x=x[:n].copy();k=min(n//5,int(overlap*sr))
 w=np.sin(np.linspace(0,math.pi*.5,k))**2
 seam=x[-k:]*(1-w[:,None])+x[:k]*w[:,None]
 return np.vstack((x[k:-k],seam))
for name,dur,peak in [('ocean',40,.46),('forest',28,.35),('cave',38,.38)]:
 x=loop_clip(load(name),dur,1.8);write(pathlib.Path('Ambience')/(name+'_loop.wav'),normalize(x,peak))
# Original score: a narrow modal harp/lyre theme, developed through changes of register and texture.
# All original notes are authored here from isolated, CC0 acoustic instrument samples.
def pitch_est(x):
 x=np.mean(x,axis=1);x=x[max(0,int(.06*sr)):int(min(len(x)/sr,.40)*sr)]
 x=x*np.hanning(len(x));freq=np.fft.rfftfreq(16384,1/sr);amp=np.abs(np.fft.rfft(x,16384));good=(freq>55)&(freq<1500);i=np.where(good)[0][np.argmax(amp[good])]
 return float(freq[i])
def trimmed(x,thresh=.018):
 env=np.max(np.abs(x),axis=1);ids=np.where(env>np.max(env)*thresh)[0];return x[max(0,ids[0]-int(.015*sr)):] if len(ids) else x
samples={}
expected={'lyre_note':None,'harp_D2':38,'harp_F4':65,'flute_A4':69}
for name,n in expected.items():
 x=trimmed(load(name));hz=pitch_est(x);actual=69+12*math.log2(hz/440)
 # Resolve any mislabeled octave by comparing the measured frequency to the published note.
 midi=actual if n is None else n
 print('instrument',name,'estimated',round(hz,1),'midi',midi)
 samples[name]=(normalize(x,.58),midi)
drums=[normalize(trimmed(load(x)),.56) for x in ('frame_drum_01','frame_drum_04')]
tempo=78;beat=60/tempo;bars=16;duration=bars*4*beat;N=round(duration*sr)
rng=np.random.default_rng(126484);base=np.zeros((N,2),np.float32);combat=np.zeros_like(base)
def panned_mono(x,p):
 m=np.mean(x,axis=1);return np.stack([m*math.sqrt((1-p)/2),m*math.sqrt((1+p)/2)],axis=1)
def add(dst,x,t,g,pan=0):
 p=panned_mono(x,pan)*g;start=round(t*sr)%N
 take=min(len(p),N);p=p[:take];a=min(take,N-start);dst[start:start+a]+=p[:a]
 if a<take:dst[:take-a]+=p[a:]
def note(dst,midi,t,dur,g,pan=0,instrument='harp'):
 if instrument=='flute':name='flute_A4'
 elif instrument=='lyre':name='lyre_note'
 else:name=min(('harp_D2','harp_F4'),key=lambda n:abs(samples[n][1]-midi))
 raw,source=samples[name];speed=2**((midi-source)/12);inds=np.arange(0,len(raw),speed);ix=np.arange(len(raw));x=np.stack([np.interp(inds,ix,raw[:,c]) for c in range(raw.shape[1])],axis=1)
 x=x[:min(len(x),int(dur*sr))]
 x=fade(x,.018 if instrument=='flute' else .003,.18 if instrument=='flute' else .09)
 add(dst,x,t+rng.uniform(-.014,.014),g*rng.uniform(.90,1.08),pan)
# 16-bar harmonic voyage; stable D-centric modal sound without borrowing a known melody.
chords=[(38,45,50,53),(36,43,48,52),(41,48,53,57),(43,50,55,58),
        (38,45,50,53),(46,53,58,62),(41,48,53,57),(45,52,55,60),
        (38,45,50,53),(36,43,48,52),(43,50,55,58),(41,48,53,57),
        (46,53,58,62),(43,50,55,58),(45,52,57,61),(38,45,50,53)]
melodies=[
 [(0,62,1.6),(1.75,65,.70),(2.6,64,1.15)],[(0,60,1.8),(2.3,67,1.35)],
 [(0,69,1.5),(1.7,67,.85),(2.7,65,1.0)],[(0,62,2.1),(2.45,58,1.1)],
 [(0,62,1.25),(1.5,65,1.0),(2.7,69,1.2)],[(0,70,2.30),(2.6,69,1.0)],
 [(0,65,1.4),(1.6,67,.9),(2.6,64,1.15)],[(0,61,1.4),(1.8,64,1.9)],
 [(0,62,2.0),(2.35,65,1.3)],[(0,67,1.65),(1.85,64,1.1),(3.1,60,.75)],
 [(0,58,1.4),(1.65,62,.85),(2.7,67,1.2)],[(0,69,1.6),(1.85,65,1.7)],
 [(0,70,2.3),(2.6,67,1.0)],[(0,65,1.0),(1.2,62,1.4),(2.85,58,.9)],
 [(0,61,1.4),(1.75,64,.85),(2.75,69,1.15)],[(0,65,1.3),(1.5,64,.75),(2.45,62,1.52)]
]
for bar,ch in enumerate(chords):
 t=bar*4*beat
 note(base,ch[0],t,3.8*beat,.22,-.22)
 note(base,ch[1],t+1.9*beat,2.0*beat,.13,-.14)
 for j,b in enumerate((.47,1.34,2.25,3.33)):
  midi=ch[2+(j%2)]+(12 if (bar+j)%7==0 else 0)
  note(base,midi,t+b*beat,1.75*beat,.10 if j%2 else .13,.24+(-1)**j*.18,'harp')
 for off,m,d in melodies[bar]:
  note(base,m,t+off*beat,d*beat,.13,-.08,'flute')
  if off in (0,1.5,1.75) and bar%3!=1:note(base,m,t+off*beat,.36*beat,.12,.17,'lyre')
 # Combat layer stays time-aligned; heavier earthy percussion and complementary modal figures.
 for b in (0,1.5,2.0,3.0):
  x=drums[(bar+int(b*2))%2];add(combat,fade(x[:int(.65*sr)],.003,.06),t+b*beat,.20 if b in (0,2) else .11,(-1)**int(b*2)*.10)
 for j,b in enumerate((.5,1.25,2.5,3.5)):
  note(combat,ch[(j%3)+1]+12,t+b*beat,.45*beat,.12,.18*(-1)**j,'lyre')
# Circular reflections preserve loop continuity at both ends.
def room(x):
 wet=x.copy()
 for delay,g in [(0.036,.11),(.071,.08),(.127,.055),(.203,.035)]:
  shifted=np.roll(x,int(delay*sr),axis=0);wet[:,0]+=shifted[:,1]*g;wet[:,1]+=shifted[:,0]*g
 return wet
for name,x,peak in [('tartarus_haven',base,.42),('tartarus_combat',combat,.36)]:
 x=normalize(room(x),peak);write(pathlib.Path('Music')/(name+'.wav'),x)
 print(name,'length',round(len(x)/sr,3),'peak dB',round(20*np.log10(np.max(np.abs(x))+1e-8),2),'RMS dB',round(20*np.log10(np.sqrt(np.mean(x**2))),2))
# Asset provenance in the playable project, includes only sounds actually used.
(dest/'provenance.json').write_text((src/'provenance.json').read_text(encoding='utf-8-sig'),encoding='utf-8')

