using System;
using System.Collections.Concurrent;
using System.IO;
using System.Media;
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
        public static byte[] Render(string text,int speed){
            // This Piper runtime accepts one code point per ID. Adapt only the five unsupported clusters in the pinned file.
            string config=File.ReadAllText(Model+".json");
            foreach(string pair in new[]{"aɪ","aʊ","ɔɪ","eɪ","oʊ"})
                config=Regex.Replace(config,",\\s*\""+pair+"\"\\s*:\\s*\\[\\s*16[1-5]\\s*\\]","",RegexOptions.CultureInvariant);
            string stem=Path.Combine(Program.Temp,Guid.NewGuid().ToString("N"));
            string wav=stem+".wav",cfg=stem+".json";
            try{
                File.WriteAllText(cfg,config,new UTF8Encoding(false));
                var start=new System.Diagnostics.ProcessStartInfo(Engine,"-m \""+Model+"\" -c \""+cfg+"\" -f \""+wav+
                    "\" --length_scale "+(1.0-speed*0.06).ToString(System.Globalization.CultureInfo.InvariantCulture)){
                    WorkingDirectory=Path.GetDirectoryName(Engine),UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
                start.EnvironmentVariables["LOCALAPPDATA"]=Program.Temp;
                using(var proc=System.Diagnostics.Process.Start(start)){
                    proc.BeginErrorReadLine();proc.BeginOutputReadLine();
                    byte[] line=Encoding.UTF8.GetBytes(text.Replace('\n',' ').Replace('\r',' ')+"\n");
                    proc.StandardInput.BaseStream.Write(line,0,line.Length);proc.StandardInput.Close();
                    if(!proc.WaitForExit(15000)){proc.Kill();throw new TimeoutException("Voice timeout.");}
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
        readonly Task player;
        public static byte[] Render(string line,Preferences p){
            bool bn=Regex.IsMatch(line,@"[\u0980-\u09ff]");
            if(bn&&BanglaSpeech.Available)return BanglaSpeech.Render(line,p.Rate);
            using(var speaker=new SpeechSynthesizer())using(var wave=new MemoryStream()){
                if(bn){
                    bool found=false;
                    foreach(var voice in speaker.GetInstalledVoices())if(voice.Enabled&&voice.VoiceInfo.Culture.TwoLetterISOLanguageName=="bn"){speaker.SelectVoice(voice.VoiceInfo.Name);found=true;break;}
                    if(!found)throw new InvalidOperationException("Install Bengali speech from Models to hear Bangla.");
                }else if(!String.IsNullOrEmpty(p.Voice))speaker.SelectVoice(p.Voice);
                speaker.Rate=p.Rate;speaker.SetOutputToWaveStream(wave);speaker.Speak(line);speaker.SetOutputToNull();
                return wave.ToArray();
            }
        }
        public VoiceOutput(Preferences p,CancellationToken token,Action<string> state){
            player=Task.Run(delegate{
                try{
                    foreach(string piece in phrases.GetConsumingEnumerable(token)){
                        token.ThrowIfCancellationRequested();
                        byte[] pcm=Render(piece,p);
                        using(var audio=new MemoryStream(pcm))using(var sound=new SoundPlayer(audio)){
                            sound.Load();
                            using(token.Register(delegate{sound.Stop();})){
                                token.ThrowIfCancellationRequested();state("Speaking · Esc to stop");
                                int start=0;
                                for(int i=12;i<pcm.Length-8;i+=8+BitConverter.ToInt32(pcm,i+4)){
                                    if(Encoding.ASCII.GetString(pcm,i,4)=="data"){start=i+8;break;}
                                    if(BitConverter.ToInt32(pcm,i+4)<=0)break;
                                }
                                var clock=System.Diagnostics.Stopwatch.StartNew();
                                int bytesPerSecond=BitConverter.ToInt32(pcm,28);
                                using(var meter=new Timer(delegate{
                                    int pos=start+((int)(clock.Elapsed.TotalSeconds*bytesPerSecond)&~1);
                                    int peak=0;
                                    for(int i=pos;i+1<pcm.Length&&i<pos+1000;i+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(pcm,i)));
                                    OutputLevel=Math.Min(100,peak/180);
                                },null,0,30)){
                                    try{sound.PlaySync();}finally{meter.Change(Timeout.Infinite,Timeout.Infinite);OutputLevel=0;}
                                }
                            }
                        }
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
            if(line.Length>0&&!phrases.TryAdd(line))throw new IOException("Speech queue full. Disable read aloud for long answers.");
        }
        public void Finish(){
            try{Flush();}finally{phrases.CompleteAdding();player.GetAwaiter().GetResult();phrases.Dispose();}
        }
    }
}
