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
            Require(Daily.Endpoint("fish & chips",false,false).Contains("fish%20%26%20chips"),"Query encoding");
            Require(Commands.Parse("বাংলাদেশ নিয়ে সর্বশেষ খবর").Kind=="news"&&!Policy.Dialogue("research a topic"),"Web routing");
            string rss="<rss><channel><item><title>Bad</title><link>file:///bad</link></item>"+
                "<item><title>Headline</title><link>https://example.org/</link><description>&lt;b&gt;Snippet&lt;/b&gt;</description></item></channel></rss>";
            string first;
            using(var xml=new MemoryStream(Encoding.UTF8.GetBytes(rss))){
                var result=Daily.Results(xml,false,false,CancellationToken.None,out first);
                Require(!result.Contains("Bad")&&first.Contains("Snippet")&&!first.Contains("<"),"RSS filtering");
            }
            using(var xml=new MemoryStream(Encoding.UTF8.GetBytes(rss))){
                bool rejected=false;try{Daily.Results(xml,true,false,CancellationToken.None,out first);}catch(IOException){rejected=true;}
                Require(rejected,"Undated news");
            }
            return "PASS greeting boundaries, handoff, 3000 routing checks";
        }
        internal static void Run(string test){
            string dir=Path.Combine(Program.Root,"build");Directory.CreateDirectory(dir);
            string file=Path.Combine(dir,test.Substring(2)+".txt");
            File.WriteAllText(file,"");
            Action<string> log=delegate(string v){File.AppendAllText(file,v+Environment.NewLine,Encoding.UTF8);};
            try{
                if(test=="--conversation-check")Conversation(log);
                else if(test=="--public-check")Public(log);
                else if(test=="--everyday-check")Everyday(log);
                else if(test=="--memory-check")Memory(log);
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
        static void Public(Action<string> log){
            var site=Commands.Parse("open example.com");
            Require(site.Kind=="website"&&Policy.Review(site.Kind)&&new Uri(site.Value).Host=="example.com","Website dispatch");
            var request=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(site.Value);
            request.Method="HEAD";request.AllowAutoRedirect=false;request.Timeout=9000;
            using(var page=(System.Net.HttpWebResponse)request.GetResponse()){
                Require(page.StatusCode==System.Net.HttpStatusCode.OK,"Website unreachable");
                log("PASS example.com via parsed website URL HTTP 200");
            }
            foreach(var pair in new[]{"Research Solar System","latest news about technology","সর্বশেষ খবর বাংলাদেশ"}){
                var intent=Commands.Parse(pair);bool news=intent.Kind=="news";
                Require((news||intent.Kind=="research")&&Policy.Review(intent.Kind),"Web query escaped review");
                var sw=Stopwatch.StartNew();string spoken;
                var list=Daily.Fetch(intent.Value,news,Orb.HasBengali(pair),CancellationToken.None,out spoken);
                Require(list.Contains("https://")&&spoken.Length>15&&!spoken.Contains("https://"),"Web result format");
                log("PASS "+intent.Kind+" ms="+sw.ElapsedMilliseconds+" chars="+list.Length+" first="+spoken.Substring(0,Math.Min(80,spoken.Length)));
            }
        }
        static void Everyday(Action<string> log){
            string folder=Path.Combine(Program.Temp,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try{
                string movie=Directory.CreateDirectory(Path.Combine(folder,"Movies")).FullName;
                Require(Daily.Movies(new[]{folder}).Single()==movie&&Commands.Parse("মুভি ফোল্ডার খোলো").Kind=="movies","Movies");
                Directory.Delete(movie);
                Require(Daily.Movies(new[]{folder}).Count==0,"Missing folder");
                var drive=Commands.Parse("How much free space is on "+Program.Root[0]+" drive?");
                Require(drive.Kind=="drive"&&Daily.Drive(drive.Value,false).Contains("GiB free"),"Physical drive");
                log("PASS movie directory discovery, missing folder and real disk capacity");
                foreach(string[] pair in new[]{
                    new[]{"open wikipedia.org","website"},new[]{"search for Bengali recipes","website"},
                    new[]{"open Excel","app"},new[]{"open Notepad","notepad"},new[]{"VS Code খোলো","app"},
                    new[]{"write here meeting at five","draft-write"},new[]{"রিমাকে লিখো আমি একটু পরে আসব","chat-write"},
                    new[]{"message to Sam saying I will be late","chat-write"},new[]{"send it","draft-send"}}){
                    Intent i=Commands.Parse(pair[0]);
                    Require(i.Kind==pair[1]&&Policy.Review(i.Kind),"Route "+pair[0]+" became "+i.Kind);
                    if(i.Kind=="website")Require(i.Value.StartsWith("https://")&&!String.IsNullOrEmpty(new Uri(i.Value).Host),"URL");
                    if(i.Kind=="chat-write")Require(i.Contact==(Orb.HasBengali(pair[0])?"রিমা":"Sam")&&i.Value.Length>6,"Recipient or message lost");
                    log("PASS "+i.Kind+" review");
                }
                log(DraftSession.SelfTest().Trim());
                var tasks=new[]{
                    new[]{"Write a short letter to Sam requesting leave for Friday. Use 40 words or less.","sam","friday"},
                    new[]{"রিমাকে একটি ছোট চিঠি লিখে দাও। আগামীকাল দেখা হবে।","রিমা","আগামীকাল"},
                    new[]{"What is the capital of France? One word.","paris",""},
                    new[]{"বাংলাদেশের রাজধানী কী? শুধু নামটি বলো।","ঢাকা",""}};
                using(var brain=new Brain())using(var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(3))){
                    foreach(var sample in tasks){
                        string question=sample[0];bool write=Daily.Writing(question);
                        Require(!write||Policy.Dialogue(question),"Writing sent to desktop");
                        string answer=brain.Answer(new Preferences(),new Turn[0],"",write?Daily.WritingPrompt(question):question,delegate{},delegate{},deadline.Token);
                        log("response first_ms="+brain.FirstMs+" total_ms="+brain.TotalMs+" "+answer.Replace("\n"," ").Substring(0,Math.Min(300,answer.Length)));
                        Require(answer.ToLowerInvariant().Contains(sample[1])&&answer.ToLowerInvariant().Contains(sample[2]),"Answer omitted a required detail");
                    }
                }
            }finally{if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);}
        }
        static void Conversation(Action<string> log){
            using(var brain=new Brain())using(var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(2))){
                foreach(var item in new[]{
                    new[]{"en","What is the capital of France?","france","capital","paris"},
                    new[]{"bn","বাংলাদেশের রাজধানী কী?","বাংলাদেশ","রাজধানী","ঢাকা"},
                    new[]{"bn","বাংলাদেশের রাজধানী কোন শহর?","বাংলাদেশ","রাজধানী","ঢাকা"}
                }){
                    string path=Path.Combine(Program.Temp,Guid.NewGuid().ToString("N")+".wav");
                    try{
                        File.WriteAllBytes(path,item[0]=="bn"?BanglaSpeech.Render(item[1],0,true,deadline.Token,true):VoiceOutput.Render(item[1],new Preferences{Deep=false}));
                        new SpeechSegment(SpeechInput.ReadWave(path)).Save(path);
                        var sw=Stopwatch.StartNew();
                        using(var recognizer=new SpeechTranscriber()){
                            string heard=recognizer.Transcribe(path,path,deadline.Token,item[0],false);
                            log(item[0]+" transcript="+heard+" decode_ms="+recognizer.ElapsedMs);
                            Require(heard.ToLowerInvariant().Contains(item[2])&&heard.ToLowerInvariant().Contains(item[3]),"Transcription lost topic");
                            Require(Policy.Dialogue(heard)||Commands.Parse(heard).Kind=="unknown","Question routed to desktop");
                            string answer=brain.Answer(new Preferences(),new Turn[0],"",heard,delegate{},delegate{},deadline.Token);
                            log("answer="+answer+" first_ms="+brain.FirstMs);
                            Require(answer.ToLowerInvariant().Contains(item[4]),"Answer lost meaning");
                            File.WriteAllBytes(path,VoiceOutput.Render(answer.Replace("*","").Replace("#","").Replace("`",""),new Preferences()));
                            var pcm=SpeechInput.ReadWave(path);
                            Require(pcm.Length>3200 && pcm.Any(x=>Math.Abs((int)x)>100),"No reply audio");
                            log("PASS "+item[0]+" voice_question_to_audio_ms="+sw.ElapsedMilliseconds+" speech_ms="+(pcm.Length/16));
                        }
                    }finally{File.Delete(path);File.Delete(path+".txt");}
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
