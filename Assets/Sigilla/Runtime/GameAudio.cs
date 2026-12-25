using System.Collections.Generic;using System.Linq;
using UnityEngine;
namespace Sigilla
{
    public sealed class GameAudio:MonoBehaviour
    {
        readonly Dictionary<string,AudioClip[]> cues=new();
        AudioSource ambience,musicCalm,musicCombat;AudioSource[] voices;AudioClip oceanReal,forestReal,caveReal;float targetMusic=.37f;float musicGain=.78f,effectsGain=.86f;
        AudioClip shore,wind;float master,targetAmbience;int cursor;
        const int Rate=24000;
        public void Setup(){
            master=PlayerPrefs.GetFloat("Sigilla.Volume",.65f);musicGain=PlayerPrefs.GetFloat("Sigilla.Music",.78f);effectsGain=PlayerPrefs.GetFloat("Sigilla.Effects",.86f);ambience=gameObject.AddComponent<AudioSource>();ambience.loop=true;ambience.spatialBlend=0;ambience.volume=0;
            voices=new AudioSource[9];for(int i=0;i<voices.Length;i++){var s=gameObject.AddComponent<AudioSource>();s.spatialBlend=0;s.playOnAwake=false;s.priority=80+i*6;voices[i]=s;}
            foreach(string cue in new[]{"slash","hit","dash","hurt","enemy","defeat","lightning","blessing","wave","depart"}){var array=new AudioClip[3];for(int i=0;i<3;i++)array[i]=CreateCue(cue,i);cues.Add(cue,array);}
            shore=CreateNature(true);wind=CreateNature(false);foreach(var key in new[]{"slash","hit","enemy","step"}){var takes=Resources.LoadAll<AudioClip>("Audio/SFX").Where(x=>x.name.StartsWith(key+"_")).ToArray();if(takes.Length>0)cues[key]=takes;}oceanReal=Resources.Load<AudioClip>("Audio/Ambience/ocean_loop");forestReal=Resources.Load<AudioClip>("Audio/Ambience/forest_loop");caveReal=Resources.Load<AudioClip>("Audio/Ambience/cave_loop");musicCalm=gameObject.AddComponent<AudioSource>();musicCombat=gameObject.AddComponent<AudioSource>();foreach(var s in new[]{musicCalm,musicCombat}){s.loop=true;s.spatialBlend=0;s.volume=0;s.playOnAwake=false;s.priority=140;}musicCalm.clip=Resources.Load<AudioClip>("Audio/Music/tartarus_haven");musicCombat.clip=Resources.Load<AudioClip>("Audio/Music/tartarus_combat");double start=AudioSettings.dspTime+.19;if(musicCalm.clip)musicCalm.PlayScheduled(start);if(musicCombat.clip)musicCombat.PlayScheduled(start);
        }
        AudioClip Clip(string name,float[] data){var c=AudioClip.Create(name,data.Length,1,Rate,false);c.SetData(data,0);return c;}
        AudioClip CreateCue(string cue,int variant){
            float len=cue=="blessing"?.78f:cue=="wave"?.58f:cue=="dash"?.33f:cue=="lightning"?.24f:.29f;
            int n=(int)(Rate*len);var data=new float[n];var rng=new System.Random(cue.GetHashCode()+variant*137);float lp=0,phase=0;
            for(int i=0;i<n;i++){
                float t=i/(float)Rate,frac=t/len,noise=(float)(rng.NextDouble()*2-1);lp+=.09f*(noise-lp);float hp=noise-lp;
                float fade=Mathf.Min(1,t/.004f)*Mathf.Min(1,(len-t)/.020f);
                float y=0;
                if(cue=="slash"||cue=="dash"){
                    float env=Mathf.Sin(Mathf.PI*Mathf.Clamp01(frac));float cutoff=cue=="slash"?.32f:.10f;
                    y=(hp*cutoff+lp*.72f)*env*env*Mathf.Exp(-frac*.7f);
                } else if(cue=="hit"||cue=="hurt"||cue=="enemy"||cue=="defeat"){
                    float f=cue=="hurt"?90:cue=="enemy"?63:cue=="defeat"?130:160;f*=1+variant*.08f;phase+=2*Mathf.PI*f*Mathf.Exp(-t*7)/Rate;
                    y=(Mathf.Sin(phase)*.34f+lp*.74f+hp*.09f)*Mathf.Exp(-t*(cue=="enemy"?9:16));
                }else if(cue=="lightning"){
                    phase+=2*Mathf.PI*(420+1000*frac)/Rate;y=(hp*.33f+Mathf.Sin(phase)*.11f)*Mathf.Exp(-frac*4)*Mathf.Abs(Mathf.Sin(frac*28));
                }else{
                    float f=cue=="blessing"?392:73;
                    float a=Mathf.Sin(2*Mathf.PI*f*t)+.34f*Mathf.Sin(2*Mathf.PI*f*1.5f*t)+.13f*Mathf.Sin(2*Mathf.PI*f*2.01f*t);
                    y=a*.22f*Mathf.Exp(-frac*3)+lp*.13f*Mathf.Exp(-frac*5);
                }
                data[i]=Mathf.Clamp(y*fade,-.7f,.7f);
            }
            return Clip(cue+" "+variant,data);
        }
        AudioClip CreateNature(bool sea){
            const int sec=15;var d=new float[Rate*sec];var r=new System.Random(sea?411:1007);float lp=0,lp2=0;
            for(int i=0;i<d.Length;i++){float t=i/(float)Rate;float x=(float)(r.NextDouble()*2-1);lp+=.02f*(x-lp);lp2+=.12f*(x-lp2);
                float breath=.42f+.23f*Mathf.Sin(2*Mathf.PI*t/5)+.12f*Mathf.Sin(2*Mathf.PI*t/3);
                d[i]=(sea?(lp*.84f+lp2*.36f)*breath:lp*.45f*(.65f+Mathf.Sin(2*Mathf.PI*t/7.5f)*.22f))*.8f;
            }
            int cross=Rate/3;for(int i=0;i<cross;i++){float f=i/(float)cross;d[i]=Mathf.Lerp(d[d.Length-cross+i],d[i],f);}
            return Clip(sea?"Sea wash":"Coastal wind",d);
        }
        public void SetAmbience(string scene){if(!ambience)return;var clip=scene=="Cave"||scene=="BossTemple"?(caveReal?caveReal:wind):scene=="Sanctuary"?(forestReal?forestReal:wind):(oceanReal?oceanReal:shore);if(ambience.clip!=clip){ambience.clip=clip;ambience.Play();}targetAmbience=.55f;}
        public void SetPaused(bool p){targetAmbience=p?.23f:.55f;targetMusic=p?.22f:.40f;}
        public void SetVolume(float value){master=Mathf.Clamp01(value);}public void SetMusicVolume(float value){musicGain=Mathf.Clamp01(value);}public void SetEffectsVolume(float value){effectsGain=Mathf.Clamp01(value);}
        public void Play(string cue){
            if(!cues.TryGetValue(cue,out var options)||master<=0||voices==null)return;
            AudioSource s=null;for(int i=0;i<voices.Length;i++){int j=(cursor+i)%voices.Length;if(!voices[j].isPlaying){s=voices[j];cursor=(j+1)%voices.Length;break;}}
            if(!s)return;s.pitch=Random.Range(.93f,1.08f);s.volume=master*effectsGain*(cue=="step"?.47f:cue=="hurt"||cue=="enemy"?.80f:.66f);s.PlayOneShot(options[Random.Range(0,options.Length)]);
        }
        void Update(){float d=Time.unscaledDeltaTime;if(ambience)ambience.volume=Mathf.MoveTowards(ambience.volume,targetAmbience*master,d*.55f);if(musicCalm)musicCalm.volume=Mathf.MoveTowards(musicCalm.volume,targetMusic*master*musicGain,d*.28f);bool fighting=GameFlow.Instance&&GameFlow.Instance.CombatRunning;if(musicCombat)musicCombat.volume=Mathf.MoveTowards(musicCombat.volume,(fighting?.47f:0)*master*musicGain,d*.22f);}
    }
}



