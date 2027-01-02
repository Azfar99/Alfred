using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Text;
using System.Threading;

namespace Alfred {
    static class ResponseChecks {
        static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
        internal static string Routing(){
            foreach(string sample in new[]{"Hi","Hello Alfred","Okay, Alfred!","Are you there, Alfred?","Hi, are you there, Alfred?","হ্যালো আলফ্রেড","শুনতে পাচ্ছ?"})
                Require(Orb.IsGreeting(sample),"Missed greeting "+sample);
            foreach(string sample in new[]{"Hi Alfred open calculator","Hello Albert","Why is Alfred here","Alfredo","hi, send it",""})
                Require(!Orb.IsGreeting(sample),"Unsafe greeting "+sample);
            Require(Orb.StripWakePrefix("Hi, are you there, Alfred? Open calculator")=="Open calculator","Lost command");
            Require(Commands.Parse("ওপন কাল্কিলেডর।").Kind=="calculator"&&Commands.Parse("এখন সময় কত?").Kind=="time","Bengali commands");
            Require(Orb.StripWakePrefix("Alfredo")=="Alfredo","Name boundary");
            for(int i=0;i<1000;i++){
                Require(Commands.Parse("এখন কয়টা বাজে").Kind=="time","Bangla time");
                Require(Commands.Parse("Open calculator.").Kind=="calculator","Calculator");
                Require(Commands.Parse("do not open calculator").Kind=="unknown","Negative command");
            }
            return "PASS greeting boundaries, handoff, 3000 routing checks";
        }
        internal static void Run(string test){
            string dir=Path.Combine(Program.Root,"build");Directory.CreateDirectory(dir);
            string file=Path.Combine(dir,test.Substring(2)+".txt");
            File.WriteAllText(file,"");
            Action<string> log=delegate(string v){File.AppendAllText(file,v+Environment.NewLine,Encoding.UTF8);};
            try{
                if(test=="--memory-check")Memory(log);
                else if(test=="--wake-check")Wake(log);
                else if(test=="--output-check")Output(log);
                else if(test=="--mic-level-check")Input(log);
                else throw new ArgumentException();
            }catch(Exception e){log("FAIL "+e);Environment.ExitCode=1;}
        }
        static SpeechInput Device(){return new SpeechInput(Path.Combine(Program.Root,"engine","sherpa"),Path.Combine(Program.Root,"models"));}
        static void Memory(Action<string> log){
            Require(!LocalHost.Expired(19,true,false)&&LocalHost.Expired(20,true,false)&&
                    LocalHost.Expired(5,false,false)&&LocalHost.Expired(0,true,true),"Idle rules");
            var p=new Preferences();
            var turns=new System.Collections.Generic.List<Turn>();
            using(var b=new Brain())using(var ct=new CancellationTokenSource(TimeSpan.FromMinutes(4))){
                Require(!b.Host.Loaded,"Unexpected preload");
                long[] times=new long[39];int pid=0;
                for(int i=0;i<40;i++){
                    string q=i%4==0?"বাংলায় একটি ছোট বাক্য লেখো। বিষয় নদী।":"Reply only with the result of "+i+" plus two as a number.";
                    string result=b.Answer(p,turns.ToArray(),"",q,delegate{},delegate{},ct.Token);
                    Require(result.Length>0,"Empty response");
                    if(i==0)pid=b.Host.Child;
                    else times[i-1]=b.FirstMs;
                    Require(pid==b.Host.Child,"Unexpected additional process");
                    turns.Add(new Turn("user",q));turns.Add(new Turn("assistant",result));
                    if(turns.Count>16)turns.RemoveRange(0,2);
                    if(i==0||(i+1)%5==0)log("turn="+(i+1)+" first_ms="+b.FirstMs+" current_MiB="+b.Host.CurrentMB+" peak_MiB="+b.Host.PeakMB+" private_commit_MiB="+b.Host.CommittedMB);
                }
                Array.Sort(times);log("warm_first_p50_ms="+times[19]+" p95_ms="+times[37]);
                using(var proc=Process.GetProcessById(pid)){
                    b.Host.Unload();
                    Require(proc.WaitForExit(4000)&&!b.Host.Loaded,"Worker remained after release");
                }
                log("PASS single worker, 40 local turns, bounded history and release");
                string resumed=b.Answer(p,turns.ToArray(),"Project KITE meets at noon. The secret test label is APRICOT.","Return the single uppercase test label from the saved context.",delegate{},delegate{},ct.Token);
                Require(resumed.ToUpperInvariant().Contains("APRICOT")&&b.Host.Loaded,"Could not recover saved context after restart");
                log("PASS model reload first_ms="+b.FirstMs);
                using(var stop=new CancellationTokenSource()){
                    stop.Cancel();
                    bool cancelled=false;
                    try{b.Answer(p,turns.ToArray(),"","Stop now",delegate{},delegate{},stop.Token);}
                    catch(OperationCanceledException){cancelled=true;}
                    Require(cancelled,"Pre-cancelled reply started");
                }
            }
        }
        static void Input(Action<string> log){
            // Explicit hardware check only. Read counters, never persist or transcribe microphone samples.
            using(var mic=Device()){
                mic.Enabled=false;mic.Start();
                Thread.Sleep(1600);
                Require(mic.CurrentSample>=SpeechInput.Rate&&mic.Error=="","No input frames. "+mic.Error);
                log("PASS microphone frames. samples="+mic.CurrentSample+" peak="+mic.PeakInput);
            }
        }
        static void Output(Action<string> log){
            var p=new Preferences();
            log("available outputs="+Speaker.Devices().Length);
            foreach(string line in new[]{"Yes, I'm here.","জি, বলুন।"}){
                if(Orb.HasBengali(line)&&!BanglaSpeech.Available){log("SKIP Bengali voice not installed");continue;}
                var watch=Stopwatch.StartNew();byte[] wav=VoiceOutput.Render(line,p);
                long cold=watch.ElapsedMilliseconds;
                watch.Restart();
                for(int i=0;i<1000;i++)Require(Object.ReferenceEquals(wav,VoiceOutput.Render(line,p)),"Cache miss");
                long warm=watch.ElapsedMilliseconds;
                bool started=false;
                Speaker.Play(wav,CancellationToken.None,delegate{started=true;});
                Require(started,"Output failed");
                log("PASS "+(Orb.HasBengali(line)?"bn":"en")+" render_ms="+cold+" cached_1000_ms="+warm+" wave_bytes="+wav.Length);
                using(var ct=new CancellationTokenSource()){
                    bool stopped=false;
                    try{Speaker.Play(wav,ct.Token,delegate{ct.Cancel();});}catch(OperationCanceledException){stopped=true;}
                    Require(stopped&&VoiceOutput.OutputLevel==0,"Audio did not stop");
                }
            }
        }
        static void Wake(Action<string> log){
            string[] lines={"Hello Alfred","Okay Alfred","Hi Alfred","Hey Alfred","Are you there, Alfred?","Hi, are you there, Alfred?",
                "Hey, Alfred!","Okay, Alfred.","Hello Alfred, what time is it?","Hello Alfred open calculator","Hi Alfred can you hear me",
                "Hi","My friend Alfred is on his way","Hello Albert","This is a test about the computer"};
            int tested=0,incorrect=0;
            using(var synth=new SpeechSynthesizer()){
                foreach(var voice in synth.GetInstalledVoices().Where(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName=="en").Take(2)){
                    synth.SelectVoice(voice.VoiceInfo.Name);
                    for(int i=0;i<lines.Length;i++){
                        string path=Path.Combine(Program.Temp,Guid.NewGuid().ToString("N")+".wav");
                        try{
                            synth.SetOutputToWaveFile(path);
                            try{synth.Speak(lines[i]);}finally{synth.SetOutputToNull();}
                            using(var input=Device()){
                                bool command;
                                SpeechSegment segment;
                                var hits=input.ProbeFile(path,out command,out segment);
                                bool ok=hits.Length==(i<11?1:0)&&command==(i>=8&&i<11);
                                if(ok&&(i==8||i==9)){
                                    Require(segment!=null,"Missing command audio");
                                    segment.Save(path);
                                    using(var recognizer=new SpeechTranscriber()){
                                        try{
                                            string text=recognizer.Transcribe(path,path,CancellationToken.None,"en",false);
                                            string kind=Commands.Parse(Orb.StripWakePrefix(text)).Kind;
                                            log("wake -> "+text+" -> "+kind+" ms="+recognizer.ElapsedMs);
                                            ok=kind==(i==8?"time":"calculator");
                                        }finally{File.Delete(path+".txt");}
                                    }
                                }
                                if(!ok){incorrect++;log("Mismatch "+i+" "+input.LastDecision);}
                                tested++;
                            }
                        }finally{File.Delete(path);}
                    }
                }
            }
            log("Wake and command handoff fixtures="+tested+" errors="+incorrect);
            Require(tested>0&&incorrect==0,"Wake regression");
        }
    }
}
