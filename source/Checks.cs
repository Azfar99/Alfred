using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;

namespace Alfred {
    static class Checks {
        static void Expect(bool b,string message){if(!b)throw new Exception(message);}
        static void Reject(Action action){
            try{action();}catch{return;}
            throw new Exception("Unexpected acceptance");
        }
        public static string Run(){
            string dir=Directory.CreateDirectory(Path.Combine(Program.Temp,Guid.NewGuid().ToString("N"))).FullName;
            var p=new Profile(dir);
            try{
                p.Remember("tea with mint");p.Remember("tea with mint");
                Expect(p.P.Facts.Count==1,"duplicates");p=new Profile(dir);
                Expect(!p.Locked&&p.Relevant("tea")=="tea with mint","memory load");
                Expect(!Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(dir,"profile.v1"))).Contains("tea with mint"),"plaintext");
                p.P.Project="Other";Expect(p.Relevant("tea")=="","project leak");
                p.P.Project="Personal";p.P.UseMemory=false;Expect(p.Relevant("tea")=="","memory opt-out");
                Reject(delegate{p.Remember("password=example");});
                p.P.CloudKey="test-only";string export=p.Export();
                Expect(!File.ReadAllText(export).Contains("test-only"),"secret in export");File.Delete(export);
                p.Change(v=>v.Facts.Clear());Expect(new Profile(dir).P.Facts.Count==0,"delete persistence");
                File.WriteAllText(Path.Combine(dir,"profile.v1"),"corrupt");
                p=new Profile(dir);Expect(p.Locked,"invalid profile");Reject(p.Save);
                Expect(File.ReadAllText(Path.Combine(dir,"profile.v1"))=="corrupt","preserve corrupt data");
                string sample=File.ReadAllText(Path.Combine(Program.Root,"skills","briefing.json"));
                var r=Recipe.Import(sample);
                Reject(delegate{r.Run("");});r.Enabled=true;Expect(r.Run("").Contains("storage"),"workflow");
                Reject(delegate{Recipe.Import(sample.Replace("clock","shell"));});
                Reject(delegate{Recipe.Import(sample.Replace("clock","../clock"));});
                Expect(Policy.Dialogue("Explain how to open calculator")&&Policy.Review("draft-send")&&Policy.Review("new-tool")&&Policy.Review("website"),"permissions");
                Reject(delegate{DeskMcp.Read(false);});Expect(DeskMcp.Read(true).Length>3,"MCP");
                string packet="data: {\"choices\":[{\"delta\":{\"content\":\"বাংলা\"}}]}\n";
                Expect(Brain.ReadStream(new StringReader(packet+"data: [DONE]\n"),delegate{},CancellationToken.None)=="বাংলা","unicode");
                Reject(delegate{Brain.ReadStream(new StringReader(packet),delegate{},CancellationToken.None);});
                Reject(delegate{Brain.ReadStream(new StringReader("data: {}\n"),delegate{},CancellationToken.None);});
                Reject(delegate{Brain.ReadStream(new StringReader(packet),delegate{},new CancellationToken(true));});
                using(var b=new Brain()){
                    Reject(delegate{b.Answer(new Preferences{Model="OpenAI"},new Turn[0],"","hello",delegate{},delegate{},CancellationToken.None);});
                }
                Reject(delegate{WakeSetup.Create("../bad phrase",1,Program.Root);});
                using(var input=new SpeechInput(Path.Combine(Program.Root,"engine","sherpa"),Path.Combine(Program.Root,"models"))){
                    input.Custom="hey alfred";input.KeywordFile=WakeSetup.Create(input.Custom,1,Program.Root);input.ValidateModels();
                }
                Reject(delegate{SpeechTranscriber.SelectCpuModel(dir,"bn");});
                return "PASS protected storage, consent, scope, export, erasure, damaged profile, workflows, MCP subprocess, stream integrity, cancellation, missing key";
            }finally{File.Delete(Path.Combine(dir,"profile.v1"));Directory.Delete(dir);}
        }
        public static void Benchmark(string mode){
            string report=Path.Combine(Program.Root,"build",mode+".txt");
            File.WriteAllText(report,"",Encoding.UTF8);
            Action<string> log=delegate(string line){File.AppendAllText(report,line+Environment.NewLine,Encoding.UTF8);};
            var p=new Preferences();
            if(mode=="chat"){
                using(var b=new Brain())using(var c=new CancellationTokenSource(TimeSpan.FromMinutes(4))){
                    var history=new List<Turn>();
                    foreach(string q in new[]{"My test label is MARIGOLD. What is 17 plus 25? Output only the number.","What was my test label? Reply with just the label.","বাংলাদেশের রাজধানীর নাম বাংলায় লেখো।"}){
                        int chunks=0;string answer=b.Answer(p,history.ToArray(),"",q,log,delegate{chunks++;},c.Token);
                        log("first_ms="+b.FirstMs+" total_ms="+b.TotalMs+" chunks="+chunks+" host_peak_mb="+b.Host.PeakMB+" answer="+answer);
                        history.Add(new Turn("user",q));history.Add(new Turn("assistant",answer));
                    }
                }
            }else if(mode=="listen"){
                for(int n=0;n<7;n++){
                    string audio=Path.Combine(Program.Root,"build","input-"+n+".wav"),output=Path.Combine(Program.Temp,"fixture-"+Guid.NewGuid().ToString("N"));
                    using(var mic=new SpeechTranscriber(Program.Root,Program.Temp)){
                        try{
                            string answer=mic.Transcribe(audio,output,CancellationToken.None,n<2||n==5?"en":"bn",false);
                            log("fixture="+n+" ms="+mic.ElapsedMs+" peak_mb="+(mic.PeakWorkingSetBytes>>20)+" backend="+mic.Backend+" transcript="+answer);
                        }finally{File.Delete(output+".txt");}
                    }
                }
            }else{
                int n=0;
                foreach(string line in new[]{"Open calculator","What time is it","আমার নাম আলফ্রেড","এখন কয়টা বাজে","আজকের meeting কখন শুরু হবে"}){
                    var watch=Stopwatch.StartNew();
                    byte[] bytes=VoiceOutput.Render(line,p);watch.Stop();
                    string input=Path.Combine(Program.Root,"build","voice-"+n+".wav");
                    File.WriteAllBytes(input,bytes);
                    log("fixture="+n+" first_wave_ms="+watch.ElapsedMilliseconds+" bytes="+bytes.Length+" expected="+line);n++;
                }
            }
        }
    }
}
