using UnityEngine;
namespace Littoral {
public class MatchAudio:MonoBehaviour {
    [Header("Sóng biển"), InspectorName("Nguồn âm thanh")] public AudioClip wavesClip;
    [Range(0,1), InspectorName("Âm lượng")] public float waves=0.071f;
    [InspectorName("Thời gian (giây)")] public Timing wavesTiming=new Timing() { loop=true };

    [Header("Khán giả cổ vũ"), InspectorName("Nguồn âm thanh")] public AudioClip cheeringClip;
    [Range(0,1), InspectorName("Âm lượng")] public float cheering=0.19f;
    [InspectorName("Thời gian (giây)")] public Timing cheeringTiming=new Timing();

    [Header("Bước chân người chơi"), InspectorName("Nguồn âm thanh")] public AudioClip playerStepsClip;
    [Range(0,1), InspectorName("Âm lượng")] public float playerSteps=0.2f;
    [InspectorName("Thời gian (giây)")] public Timing playerStepsTiming=new Timing();

    [Header("Bước chân AI"), InspectorName("Nguồn âm thanh")] public AudioClip aiStepsClip;
    [Range(0,1), InspectorName("Âm lượng")] public float aiSteps=0.066f;
    [InspectorName("Thời gian (giây)")] public Timing aiStepsTiming=new Timing();

    [Header("Đỡ bóng"), InspectorName("Nguồn âm thanh")] public AudioClip receiveClip;
    [Range(0,1), InspectorName("Âm lượng")] public float receive=0.52f;
    [InspectorName("Thời gian (giây)")] public Timing receiveTiming=new Timing();

    [Header("Đập và phát bóng"), InspectorName("Nguồn âm thanh")] public AudioClip strikeClip;
    [Range(0,1), InspectorName("Âm lượng")] public float strike=0.52f;
    [InspectorName("Thời gian (giây)")] public Timing strikeTiming=new Timing();

    [Header("Bóng chạm lưới"), InspectorName("Nguồn âm thanh")] public AudioClip netClip;
    [Range(0,1), InspectorName("Âm lượng")] public float net=0.52f;
    [InspectorName("Thời gian (giây)")] public Timing netTiming=new Timing();

    [Header("Tiếng còi"), InspectorName("Nguồn âm thanh")] public AudioClip whistleClip;
    [Range(0,1), InspectorName("Âm lượng")] public float whistle=0.23f;
    [InspectorName("Thời gian (giây)")] public Timing whistleTiming=new Timing();

    [Header("Thiết lập phát âm thanh")] public AudioSource source;
    [System.Serializable]
    public sealed class Timing {
        [Min(0), InspectorName("Bắt đầu")] public float start;
        [Min(0), InspectorName("Kết thúc (0 = hết file)")] public float end;
        [Min(0), InspectorName("Độ trễ")] public float delay;
        [InspectorName("Phát lặp lại")] public bool loop;

        [System.NonSerialized] public AudioSource voice;
        AudioClip original, segment;
        int first, last;
        bool configured;
        int revision;
        float previousDelay;
        bool previousLoop;

        public void Stop(){
            if(voice){voice.Stop();voice.clip=null;}
            configured=false;
        }
        public void Dispose(){
            Stop();
            if(segment)Object.Destroy(segment);
            segment=null;
            original=null;
            revision++;
        }
        public void ClearIfChanged(AudioClip assigned){
            if(original && original!=assigned)Dispose();
        }
        public void Trigger(MatchAudio owner,AudioClip clip,float volume,bool ambient){
            if(!clip || !owner.source)return;
            int from=Mathf.Clamp(Mathf.RoundToInt(start*clip.frequency),0,clip.samples);
            int to=end<=0 ? clip.samples : Mathf.Min(clip.samples,Mathf.RoundToInt(end*clip.frequency));
            bool changed=clip!=original || from!=first || to!=last;
            if(changed){
                Dispose();
                original=clip;first=from;last=to;
                if(to<=from){
                    Debug.LogWarning($"Âm thanh {clip.name}: cần chọn điểm bắt đầu trước điểm kết thúc và trong file.",owner);
                    return;
                }
            }
            if(to<=from)return;
            // Reuse the selected PCM range so Unity can loop it at sample boundaries.
            if(from!=0 || to!=clip.samples){
                if(!segment){
                    if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                    if(clip.loadState!=AudioDataLoadState.Loaded)return;
                    if(clip.loadType!=AudioClipLoadType.DecompressOnLoad){
                        if(changed)Debug.LogWarning($"Chọn Decompress On Load để cắt đoạn {clip.name}.",owner);
                        return;
                    }
                    var data=new float[(to-from)*clip.channels];
                    if(!clip.GetData(data,from))return;
                    segment=AudioClip.Create(clip.name+" (segment)",to-from,clip.channels,clip.frequency,false);
                    segment.SetData(data,0);
                }
                clip=segment;
            }
            if(ambient || loop){
                if(!voice){
                    voice=owner.gameObject.AddComponent<AudioSource>();
                    voice.playOnAwake=false;
                    voice.outputAudioMixerGroup=owner.source.outputAudioMixerGroup;
                }
                voice.volume=volume*owner.source.volume;
                voice.mute=owner.source.mute;
                if(configured && previousDelay==delay && previousLoop==loop)return;
                voice.Stop();
                voice.clip=clip;voice.loop=loop;
                previousDelay=delay;previousLoop=loop;configured=true;
                voice.PlayDelayed(delay);
            }else{
                if(configured)Stop();
                if(delay>0)owner.StartCoroutine(Delayed(owner,clip,revision,volume));
                else owner.source.PlayOneShot(clip,volume);
            }
        }
        System.Collections.IEnumerator Delayed(MatchAudio owner,AudioClip clip,int request,float volume){
            yield return new WaitForSecondsRealtime(delay);
            if(request==revision && owner.source && clip)owner.source.PlayOneShot(clip,volume);
        }
    }

    public void SyncWaves(){
        if(!isActiveAndEnabled)return;
        wavesTiming.ClearIfChanged(wavesClip);
        if(wavesClip)wavesTiming.Trigger(this,wavesClip,waves,true);
    }
    public void PlayEffect(Timing timing,AudioClip clip,float volume){
        if(isActiveAndEnabled)timing.Trigger(this,clip,volume,false);
    }
    public void Play(int i){
        if(i<0 || i>3)return;
        var clip=i switch { 0=>receiveClip, 1=>strikeClip, 2=>netClip, _=>whistleClip };
        var timing=i switch { 0=>receiveTiming, 1=>strikeTiming, 2=>netTiming, _=>whistleTiming };
        PlayEffect(timing,clip,i switch { 0=>receive, 1=>strike, 2=>net, _=>whistle });
    }
    void Update(){
        SyncLoop(cheeringTiming,cheeringClip,cheering);
        SyncLoop(playerStepsTiming,playerStepsClip,playerSteps);
        SyncLoop(aiStepsTiming,aiStepsClip,aiSteps);
        
        SyncLoop(receiveTiming,receiveClip,receive);
        SyncLoop(strikeTiming,strikeClip,strike);
        SyncLoop(netTiming,netClip,net);
        SyncLoop(whistleTiming,whistleClip,whistle);
    }
    void SyncLoop(Timing timing,AudioClip assigned,float volume){
        timing.ClearIfChanged(assigned);
        if(!timing.voice || !timing.voice.clip)return;
        if(!timing.loop || !source){timing.Stop();return;}
        timing.voice.volume=volume*source.volume;
        timing.voice.mute=source.mute;
    }
    void OnDisable(){
        StopAllCoroutines();
        if(source)source.Stop();
        wavesTiming.Dispose();cheeringTiming.Dispose();playerStepsTiming.Dispose();aiStepsTiming.Dispose();
        receiveTiming.Dispose();strikeTiming.Dispose();netTiming.Dispose();whistleTiming.Dispose();
    }
}
}
