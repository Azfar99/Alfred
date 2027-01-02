using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Alfred {
    static class BanglaSpeech {
        static readonly string Folder=Path.Combine(Program.Root,"engine","voice");
        static readonly string Engine=Path.Combine(Folder,"piper","piper.exe");
        static readonly string Model=Path.Combine(Folder,"bn.onnx");
        public static bool Available {get{return File.Exists(Engine)&&File.Exists(Model)&&File.Exists(Model+".json");}}
        public static byte[] Render(string text,int speed,bool deep,CancellationToken token,bool fixture=false){
            // This Piper runtime accepts one code point per ID. Adapt only the five unsupported clusters in the pinned file.
            string config=File.ReadAllText(Model+".json");
            foreach(string pair in new[]{"aɪ","aʊ","ɔɪ","eɪ","oʊ"})
                config=Regex.Replace(config,",\\s*\""+pair+"\"\\s*:\\s*\\[\\s*16[1-5]\\s*\\]","",RegexOptions.CultureInvariant);
            string stem=Path.Combine(Program.Temp,Guid.NewGuid().ToString("N"));
            string wav=stem+".wav",cfg=stem+".json";
            try{
                File.WriteAllText(cfg,config,new UTF8Encoding(false));
                var start=new System.Diagnostics.ProcessStartInfo(Engine,"-m \""+Model+"\" -c \""+cfg+"\" -f \""+wav+
                    "\" -s "+(deep?"9":"0")+(fixture?" --noise_scale 0 --noise_w 0":"")+" --length_scale "+((deep?0.82:1.0)-speed*0.05).ToString(System.Globalization.CultureInfo.InvariantCulture)){
                    WorkingDirectory=Path.GetDirectoryName(Engine),UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
                start.EnvironmentVariables["LOCALAPPDATA"]=Program.Temp;
                using(var proc=System.Diagnostics.Process.Start(start)){
                    ChildLifetime.Track(proc);proc.BeginErrorReadLine();proc.BeginOutputReadLine();
                    byte[] line=Encoding.UTF8.GetBytes(text.Replace('\n',' ').Replace('\r',' ')+"\n");
                    proc.StandardInput.BaseStream.Write(line,0,line.Length);proc.StandardInput.Close();
                    var clock=System.Diagnostics.Stopwatch.StartNew();
                    while(!proc.WaitForExit(40)){
                        if(token.IsCancellationRequested||clock.ElapsedMilliseconds>15000){
                            try{proc.Kill();proc.WaitForExit(1500);}catch(InvalidOperationException){}
                            token.ThrowIfCancellationRequested();throw new TimeoutException("Voice timeout.");
                        }
                    }
                    if(proc.ExitCode!=0||!File.Exists(wav))throw new IOException("Bengali voice failed.");
                }
                return File.ReadAllBytes(wav);
            }finally{if(File.Exists(wav))File.Delete(wav);if(File.Exists(cfg))File.Delete(cfg);}
        }
    }

    sealed class VoiceOutput {
        public static volatile int OutputLevel;
        readonly BlockingCollection<string> phrases=new BlockingCollection<string>(16);
        readonly StringBuilder buffer=new StringBuilder();
        readonly Task player;bool skipping;readonly Action<string> notify;
        static readonly object gate=new object();
        static string cachedKey;
        static byte[] cue;
        public static byte[] Render(string line,Preferences p){return Render(line,p,CancellationToken.None);}
        static byte[] Render(string line,Preferences p,CancellationToken token){
            // Cache only a fixed acknowledgement. Never retain chat text or personal audio.
            bool fixedCue=line=="Yes, I'm here."||line=="জি, বলুন।";
            string key=fixedCue?line+"|"+p.Rate+"|"+p.Deep+"|"+p.Voice:null;
            if(fixedCue)lock(gate){if(cachedKey==key&&cue!=null)return cue;}
            byte[] result=Speaker.Prepare(Synthesize(line,p,token),p.Deep);
            if(fixedCue)lock(gate){cachedKey=key;cue=result;}
            return result;
        }
        static byte[] Synthesize(string line,Preferences p,CancellationToken token){
            bool bn=Regex.IsMatch(line,@"[\u0980-\u09ff]");
            if(bn&&BanglaSpeech.Available)return BanglaSpeech.Render(line,p.Rate,p.Deep,token);
            using(var speaker=new SpeechSynthesizer())using(var wave=new MemoryStream()){
                if(bn){
                    bool found=false;
                    foreach(var voice in speaker.GetInstalledVoices())if(voice.Enabled&&voice.VoiceInfo.Culture.TwoLetterISOLanguageName=="bn"){speaker.SelectVoice(voice.VoiceInfo.Name);found=true;break;}
                    if(!found)throw new InvalidOperationException("Install Bengali speech from Models to hear Bangla.");
                }else{
                    string male=null,selected=null;
                    foreach(var option in speaker.GetInstalledVoices()){
                        if(!option.Enabled)continue;
                        if(option.VoiceInfo.Name==p.Voice)selected=p.Voice;
                        if(option.VoiceInfo.Gender==VoiceGender.Male&&option.VoiceInfo.Culture.TwoLetterISOLanguageName=="en")male=option.VoiceInfo.Name;
                    }
                    if(selected!=null)speaker.SelectVoice(selected);
                    else if(p.Deep&&male!=null)speaker.SelectVoice(male);
                }
                speaker.Rate=p.Rate+(p.Deep?1:0);speaker.SetOutputToWaveStream(wave);speaker.Speak(line);speaker.SetOutputToNull();
                return wave.ToArray();
            }
        }
        public VoiceOutput(Preferences p,CancellationToken token,Action<string> state){
            notify=state;player=Task.Run(delegate{
                try{
                    foreach(string piece in phrases.GetConsumingEnumerable(token)){
                        token.ThrowIfCancellationRequested();
                        byte[] pcm=Render(piece,p,token);
                        Speaker.Play(pcm,token,delegate{state("Speaking · Esc to stop");},p.Output);
                    }
                }catch(OperationCanceledException){}
                catch(Exception ex){state("Speech unavailable · "+ex.Message);}
            });
        }
        public void Append(string fragment){
            foreach(char c in fragment){
                if(c!='*'&&c!='#'&&c!=96)buffer.Append(c);
                if("।?!\n".IndexOf(c)>=0||c=='.'&&buffer.Length>16||buffer.Length>115&&Char.IsWhiteSpace(c)||buffer.Length>=240)Flush();
            }
        }
        void Flush(){
            string line=buffer.ToString().Trim();buffer.Clear();
            if(line.Length>0&&!skipping&&!phrases.TryAdd(line)){
                skipping=true;notify("Speech unavailable · Long reply continues as text.");
            }
        }
        public void Finish(){
            try{Flush();}finally{phrases.CompleteAdding();player.GetAwaiter().GetResult();phrases.Dispose();}
        }
    }
}
