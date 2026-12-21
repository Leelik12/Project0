using UnityEngine;
using UnityEngine.Audio;

internal static class SecuritySounds
{
    private static AudioClip[] clips;
    private static AudioMixerGroup output;

    public static void Route(AudioSource source)
    {
        if (output==null)
        {
            AudioMixer mixer=Resources.Load<MusicSettings>("MusicSettings")?.mixerGroup?.audioMixer;
            if(mixer!=null)
            {
                var groups=mixer.FindMatchingGroups("Environment");
                if(groups.Length>0) output=groups[0];
            }
        }
        source.outputAudioMixerGroup=output;
    }

    public static void Play(AudioSource source,int id,float volume)
    {
        if (source==null) return;
        clips ??= new[]{Make("Phantom / winding",.66f,0), Make("Phantom / pulse",.32f,1), Make("K-04 / phase latch",.58f,2)};
        source.PlayOneShot(clips[id],volume);
    }

    private static AudioClip Make(string name,float length,int kind)
    {
        const int sr=24000;
        const float turn=2f*Mathf.PI;
        int n=Mathf.RoundToInt(length*sr);
        var data=new float[n];
        float phase=0f;
        for(int i=0;i<n;++i)
        {
            float t=(float)i/sr,u=t/length;
            float hz=kind==0?Mathf.Lerp(106f,278f,u*u):kind==1?Mathf.Lerp(224f,35f,Mathf.Sqrt(u)):Mathf.Lerp(156f,68f,u);
            float env=Mathf.Clamp01(t/.016f) * Mathf.Pow(1f-u,kind==0?.58f:2.1f);
            phase+=hz*turn/sr;
            float tone=.55f*Mathf.Sin(phase)+.22f*Mathf.Sin(phase*(kind==2?.751f:2.03f))+.10f*Mathf.Sin(phase*3.1f+Mathf.Sin(t*70f));
            data[i]=tone*env*(kind==0?.76f+.24f*Mathf.Sin(t*turn*10f):1f);
        }
        var clip=AudioClip.Create(name,n,1,sr,false);
        clip.hideFlags=HideFlags.DontSave;
        clip.SetData(data,0);
        return clip;
    }
}
