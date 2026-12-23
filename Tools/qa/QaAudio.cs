// Test build only. AUDIO_OUT = folder: checks the rules of the one sound player and records what comes out (mix.f32, 48 kHz stereo). AUDIO_RIDE = 1: a whole bot ride instead.
using System; using System.IO; using System.Collections; using System.Reflection; using System.Linq; using Unity.Collections; using UnityEngine;
public class QaAudio : MonoBehaviour {
  const BindingFlags F = BindingFlags.NonPublic|BindingFlags.Instance; Sound s; StreamWriter o; BinaryWriter wav; bool rec; string dir;
  [RuntimeInitializeOnLoadMethod] static void Go(){ if (Environment.GetEnvironmentVariable("AUDIO_OUT")!=null) DontDestroyOnLoad(new GameObject("Probe").AddComponent<QaAudio>()); }
  T Get<T>(string n)=>(T)typeof(Sound).GetField(n,F).GetValue(s);
  void Do(string n, params object[] a)=>typeof(Sound).GetMethod(n,F|BindingFlags.Public).Invoke(s,a);
  int Busy()=>Get<AudioSource[]>("pool").Count(x=>x.isPlaying);
  void Say(string t){ o.WriteLine($"{Time.unscaledTime:0.00} {t}"); o.Flush(); }
  void Check(string n,bool ok){ Say((ok?"PASS ":"FAIL ")+n); }
  void LateUpdate(){ if(!rec) return; int n=AudioRenderer.GetSampleCountForCaptureFrame(); using var b=new NativeArray<float>(n*2,Allocator.Temp); if(AudioRenderer.Render(b)) foreach(var x in b) wav.Write(x); }
  IEnumerator Start(){
    while(!FindAnyObjectByType<LevelFlow>()) yield return null; yield return null;                     // the app starts in the menu now
    dir=Environment.GetEnvironmentVariable("AUDIO_OUT"); o=new StreamWriter(dir+"/audio.txt"); wav=new BinaryWriter(File.Create(dir+"/mix.f32")); s=FindAnyObjectByType<Sound>();
    Say($"rate {AudioSettings.outputSampleRate} mode {AudioSettings.speakerMode} dsp {AudioSettings.GetConfiguration().dspBufferSize} real {AudioSettings.GetConfiguration().numRealVoices}");
    Application.targetFrameRate=60; Time.captureFramerate=60; AudioRenderer.Start(); rec=true;
    var bank=Get<SoundBank>("bank"); var pool=Get<AudioSource[]>("pool"); var deck=Get<AudioSource[]>("deck"); var rider=FindAnyObjectByType<CheeseRider>();
    if(Environment.GetEnvironmentVariable("AUDIO_RIDE")!=null){ Do("Music",0); var seen=""; rider.Happened+=(e,a)=>Say($"ride {e} {a:0.0}"); float end=Time.time+62; while(Time.time<end) yield return null; Close(); yield break; }
    rider.gameObject.SetActive(false);
    yield return null; yield return null;
    foreach(var g in Sound.Groups){ Sound.SetVolume(g,.5f); bank.mixer.GetFloat(g,out float v); Check($"{g} at half is {v:0.0} dB",Mathf.Abs(v+6.02f)<.1f); Sound.SetVolume(g,1); }
    Sound.Play(Cue.Checkpoint); Sound.Play(Cue.Checkpoint); Check("rest time: twice in a frame plays once",Busy()==1);
    yield return new WaitForSeconds(1.6f); Check("voice given back",Busy()==0);
    var next=Get<float[]>("nextAt"); void Free(){ for(int i=0;i<next.Length;i++) next[i]=0; }
    for(int k=0;k<5;k++){ Free(); Sound.Play(Cue.Land); } Check($"at most two of a kind ({Busy()})",Busy()==2);
    foreach(Cue c in Enum.GetValues(typeof(Cue))) for(int k=0;k<3;k++){ Free(); Sound.Play(c); } Check($"pool limit ({Busy()} of {pool.Length})",Busy()==pool.Length);
    Free(); Do("Shot",Cue.Complete,1f,1f); var pl=Get<Cue[]>("playing"); Check("finish got in although full",pl.Contains(Cue.Complete)); yield return new WaitForSeconds(2);
    foreach(var x in pool) x.Stop(); Free(); Sound.Play(Cue.Checkpoint); Sound.Play(Cue.Critical); Check("a smaller tune waits for a bigger one",Busy()==1); foreach(var x in pool) x.Stop();
    Free(); Sound.Play(Cue.Critical); float loud=pool.First(x=>x.isPlaying).volume; Sound.Play(Cue.Checkpoint); Check("a bigger tune softens a smaller one",Busy()==2&&pool.First(x=>x.isPlaying&&pl[Array.IndexOf(pool,x)]==Cue.Critical).volume<loud*.35f); Sound.Play(Cue.Land); Check("a landing is heard along with a tune",Busy()==3); foreach(var x in pool) x.Stop();
    var picks=new System.Collections.Generic.List<string>(); for(int k=0;k<8;k++){ Free(); Sound.Play(Cue.Jump); picks.Add(pool[0].clip.name+pool[0].pitch.ToString(" 0.000")); yield return new WaitForSeconds(.35f);} Check("never the same clip twice: "+string.Join(", ",picks),Enumerable.Range(1,7).All(i=>picks[i][5]!=picks[i-1][5]));
    Say("music 0"); Do("Music",0); yield return new WaitForSeconds(3); int on=Get<int>("on"); Check($"track plays at {deck[on].volume:0.00}",deck[on].isPlaying&&Mathf.Abs(deck[on].volume-bank.musicVolume)<.01f); float t0=deck[on].time; Do("Music",0); Check("same track goes on",Get<int>("on")==on&&deck[on].time>=t0);
    Say("music 1"); Do("Music",1); yield return new WaitForSeconds(1); Check($"crossfade: {deck[on].volume:0.00} and {deck[1-on].volume:0.00}",deck[0].isPlaying&&deck[1].isPlaying&&deck[0].volume>.05f&&deck[1].volume>.05f); yield return new WaitForSeconds(2); Check("old track stopped",!deck[on].isPlaying&&deck[1-on].isPlaying);
    Say("back to 0, then 1 at once"); Do("Music",0); yield return new WaitForSeconds(.5f); float was=deck[1-on].time; Do("Music",1); yield return new WaitForSeconds(2); Check("track that was fading comes back, not restarted",deck[1-on].isPlaying&&deck[1-on].time>was&&!deck[on].isPlaying);
    Say("soft"); s.Soft(true); yield return new WaitForSeconds(2); Check($"lower under a voice {deck[1-on].volume:0.00}",deck[1-on].volume<bank.musicVolume*.3f); s.Soft(false); yield return new WaitForSeconds(2); Check("back",deck[1-on].volume>bank.musicVolume*.95f);
    Say("mute on"); Sound.Muted=true; yield return null; bank.mixer.GetFloat("Master",out float mm); Check($"mute {mm} dB",mm<=-79); yield return new WaitForSeconds(2); Sound.Muted=false; Say("mute off"); yield return new WaitForSeconds(1);
    Say("pause"); float at=deck[1-on].time; Do("OnApplicationPause",true); s.Taken(true); yield return new WaitForSeconds(1); Free(); Sound.Play(Cue.Go); Say($"isPlaying while paused {deck[1-on].isPlaying}"); Do("OnApplicationPause",false); Check("still silent: another app has the speaker",AudioListener.pause); yield return new WaitForSeconds(1); s.Taken(false); Say("resume"); yield return null; Check($"music resumes where it was ({deck[1-on].time-at:0.00} s on)",!AudioListener.pause&&deck[1-on].isPlaying&&deck[1-on].time-at<.3f); Check("sound asked for while paused did not pop up",Busy()==0); yield return new WaitForSeconds(2);
    long a=GC.GetAllocatedBytesForCurrentThread(); for(int k=0;k<600;k++) Do("Update"); Say($"{(GC.GetAllocatedBytesForCurrentThread()-a)/600f:0} bytes per update incl. reflection");
    var up=(Action)Delegate.CreateDelegate(typeof(Action),s,typeof(Sound).GetMethod("Update",F)); a=GC.GetAllocatedBytesForCurrentThread(); for(int k=0;k<600;k++) up(); Check($"update allocates {GC.GetAllocatedBytesForCurrentThread()-a} bytes in 600 frames",GC.GetAllocatedBytesForCurrentThread()-a==0);
    foreach(var c in Resources.FindObjectsOfTypeAll<AudioClip>().OrderByDescending(UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong)) Say($"mem {c.name} {UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(c)/1024} KB {c.loadType} {c.channels}ch {c.length:0.00}s");
    foreach(var g in Sound.Groups) PlayerPrefs.DeleteKey("volume."+g); PlayerPrefs.DeleteKey("mute"); PlayerPrefs.Save(); Close(); }
  void Close(){ rec=false; AudioRenderer.Stop(); wav.Close(); o.Close(); Application.Quit(); } }