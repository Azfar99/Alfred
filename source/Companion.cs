using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Alfred {
    sealed partial class Orb {
        readonly Profile profile=new Profile(Program.Data);
        readonly Brain brain=new Brain();
        readonly List<Turn> turns=new List<Turn>();
        Studio panel;
        CancellationTokenSource active;
        long lastPeak;
        DateTime lastChat=DateTime.MinValue;
        bool oneShot,listenOnReady,replyActive,approval;
        int followCount;
        string customWake="";
        void ShowPanel(){
            if(panel==null||panel.IsDisposed){
                panel=new Studio(profile);if(Program.Diagnostic)Offscreen(panel);
                panel.Submit=delegate(string text){Accept(text,false);};
                panel.CaptureNote=CaptureNote;
                panel.ModelUsage=brain.Host.SampleResident;
                panel.ReleaseIdle=delegate{
                    if(replyActive||active!=null)return;
                    lastChat=DateTime.MinValue;brain.Host.Unload();
                };
                panel.Listen=ManualListen;
                panel.CheckInput=CheckMicrophone;
                panel.PreviewVoice=delegate(string line,Preferences prefs){
                    if(busy||active!=null||inputBusy||capturingNote)return;
                    SpeakLine(line,true,prefs);
                };
                panel.Stop=StopAll;
                panel.Toggle=delegate{if(paused)Resume();else Pause();};
                panel.Clear=delegate{
                    StopAll();turns.Clear();UpdateQuick("");
                    if(!replyActive){lastChat=DateTime.MinValue;brain.Host.Unload();}
                    if(quick!=null&&!quick.IsDisposed)foreach(var field in quick.Controls.OfType<TextBox>())field.Clear();
                };
                panel.ExitApp=Close;
                panel.Snapshot=delegate{return turns.ToArray();};
                panel.Restore=delegate(Turn[] items){turns.Clear();turns.AddRange(items);};
                panel.UpdateOrb=ApplyDesktop;
                panel.Changed=UpdateQuick;

                panel.SaveVoice=delegate(string language){
                    SetSpeechLanguage(language);
                    if(!paused){CloseSpeechInput();StartWake();}
                };
                panel.Download=Download;
                panel.Status(phase,message,paused,audioLevel,speechLanguage);
                panel.FormClosing+=delegate(object sender,FormClosingEventArgs e){
                    if(!closing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;if(profile.P.ExitOnClose)BeginInvoke(new Action(Close));else panel.Hide();}
                };
            }
            panel.Show();if(panel.WindowState==FormWindowState.Minimized)panel.WindowState=FormWindowState.Normal;
            if(!Program.Diagnostic)panel.Activate();
        }
        void Feed(string name,string value){
            if(panel!=null&&!panel.IsDisposed)panel.Entry(name,value);
        }
        void StopAll(){
            followCount=0;listenOnReady=false;afterCue=false;wakeEndSample=-1;
            if(active!=null)active.Cancel();
            if(job!=null)job.Cancel();
            speech.Cancel();retryCommand=false;
            if(dictating)StopDictation(false);
            if(oneShot){oneShot=false;Pause();}
            else if(!busy&&!inputBusy&&!paused&&!closing)StartWake();
        }
        void CheckMicrophone(){
            if(active!=null||busy||closing||inputBusy||screenshotBusy)return;
            if(!paused){panel.Progress("Pause mic before a 3-second level check.");return;}
            var request=new CancellationTokenSource();active=request;panel.Working(true);
            var ct=request.Token;capturingNote=true;
            ThreadPool.QueueUserWorkItem(delegate{
                string result;
                try{
                    using(var mic=new SpeechInput(Path.Combine(Program.Root,"engine","sherpa"),Path.Combine(Program.Root,"models"))){
                        mic.Enabled=false;mic.Start();noteDevice=mic;
                        try{
                            Ui(delegate{SetState("recording","Speak now · 3 seconds · No audio is saved");});
                            if(ct.WaitHandle.WaitOne(3000))ct.ThrowIfCancellationRequested();
                            if(mic.CurrentSample<16000||mic.Error!="")throw new IOException("No microphone input. "+mic.Error);
                            result=mic.PeakInput<2?"Very low signal · Check the headset mute switch and Windows input.":
                                "Mic peak "+mic.PeakInput+" / 100 · "+(mic.VoiceFrameCount>0?"Speech detected":"No clear speech. Move closer and retry.");
                        }finally{noteDevice=null;}
                    }
                }catch(OperationCanceledException){result="Microphone check stopped.";}
                catch(Exception ex){result=ex.Message;}
                Ui(delegate{active=null;capturingNote=false;request.Dispose();AfterWorker();panel.Progress(result);});
            });
        }
        void ManualListen(){
            if(closing||approval||capturingNote||inputBusy)return;
            if(active!=null){listenOnReady=true;active.Cancel();return;}
            if(dictating){StopDictation(true);return;}
            if(busy){if(job!=null)job.Cancel();retryCommand=false;return;}
            if(paused){oneShot=true;listenOnReady=true;paused=false;StartWake();return;}
            if(speechInput==null){listenOnReady=true;StartWake();return;}
            BeginListen();
        }
        void AfterWorker(){
            if(panel!=null&&!panel.IsDisposed)panel.Working(false);
            if(listenOnReady){listenOnReady=false;ManualListen();return;}
            if(!busy&&!paused&&!closing)ContinueListening();
            else if(paused)SetState("paused","Microphone off · Ctrl+Alt+A to talk");
        }
        void Download(int mode){
            if(active!=null||busy||closing)return;
            var request=new CancellationTokenSource();active=request;panel.Working(true);
            panel.Progress("Starting download…");
            ThreadPool.QueueUserWorkItem(delegate{
                string message;
                try{
                    Assets.Install(mode,delegate(string s){Ui(delegate{if(request==active)panel.Progress(s);});},request.Token);
                    message=mode==2?"Bangla recognition installed. Choose বাংলা in Voice.":mode==1?"Bengali speech installed":"Local model installed";
                }catch(Exception ex){message=request.IsCancellationRequested?"Download paused. Click Install to resume.":"Download failed · "+ex.Message;}
                Ui(delegate{if(request==active){active=null;request.Dispose();AfterWorker();panel.Progress(message);}});
            });
        }
        bool Consent(string summary){
            if(approval)return false;
            approval=true;DisposeWake();string was=phase;phase="permission";Render();
            try{
                bool ok=MessageBox.Show(panel!=null&&panel.Visible?(IWin32Window)panel:this,
                    summary+"\n\nAllow this action once?","Alfred  ·  Review action",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
                if(panel!=null)panel.Event(ok?"permission.allow":"permission.deny");return ok;
            }finally{phase=was;approval=false;if(!busy&&!paused&&speechInput!=null)speechInput.Enabled=profile.P.Wake;}
        }
        internal static bool HasBengali(string text){return Regex.IsMatch(text??"", @"[\u0980-\u09ff]");}
        internal static bool IsGreeting(string text){
            return Regex.IsMatch((text??"").Trim(),@"\A(?:(?:hi|hey|hello|ok(?:ay)?|হাই|হ্যালো|হেলো|ওকে)[\s,!.?।]+)?(?:(?:are you there|can you hear me)[\s,!.?।]+)?(?:alfred|আলফ্রেড|অ্যালফ্রেড)[\s,!.?।]*\z|\A(?:hi|hey|hello|are you there|can you hear me|হাই|হ্যালো|হেলো|শুনতে পাচ্ছ|তুমি কি আছো)[\s,!.?।]*\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        }
        string Greeting(){
            bool bn=speechLanguage=="bn"||speechLanguage=="auto"&&(profile.P.Bengali||HasBengali(lastHeard));
            return bn&&BanglaSpeech.Available?"জি, বলুন।":"Yes, I'm here.";
        }
        void Greet(bool follow){
            string line=Greeting();
            Feed("Alfred",line);SetState("activating",line);
            if(profile.P.Speak){
                if(follow){afterCue=true;listenOnReady=true;}
                SpeakLine(line);
            }else if(follow){retryCommand=true;commandRetries=0;}
        }
        void Accept(string raw,bool voice){
            if(closing||approval)return;
            raw=(raw??"").Trim();
            if(raw.Length==0)return;
            if(active!=null||(!voice&&busy)||inputBusy||screenshotBusy){Feed("Status","Finish or stop the current request first.");return;}
            if(raw.Length>3500){Feed("Status","Please use 3,500 characters or fewer.");return;}
            if(IsGreeting(raw)){
                Feed("You",raw);lastHeard=raw;Greet(voice&&!oneShot&&!paused);return;
            }
            bool question=Policy.Dialogue(raw)||raw.StartsWith("?",StringComparison.Ordinal);
            if(raw.StartsWith("?",StringComparison.Ordinal))raw=raw.Substring(1).Trim();
            if(!question&&raw.StartsWith("/",StringComparison.Ordinal)){
                if(quick==null||!quick.Visible)ShowPanel();Feed("You",raw);
                int at=raw.IndexOf(' ');string name=at<0?raw.Substring(1):raw.Substring(1,at-1);
                string input=at<0?"":raw.Substring(at+1);
                try{
                    if(name=="remember"){
                        if(!Consent("Store a memory for "+profile.P.Project+"?\n"+input))return;
                        profile.Remember(input);Feed("Memory","Saved to "+profile.P.Project);panel.Reload();return;
                    }
                    var item=profile.P.Skills.FirstOrDefault(x=>x.Id==name);
                    if(item==null)throw new ArgumentException("No matching skill. Check Skills.");
                    panel.Event("skill.run");Feed("Plan",String.Join(" → ",item.Steps));Feed("Result",item.Run(input));
                }catch(Exception ex){Feed("Status",ex.Message);}
                return;
            }
            if(!question&&raw.Length<300){
                var intent=Commands.Parse(raw);
                if(intent!=null&&intent.Kind!="unknown"){
                    Feed("You",raw);lastHeard=raw;HandleIntent(intent);return;
                }
            }
            if(String.IsNullOrWhiteSpace(raw))return;
            if(quick==null||!quick.Visible)ShowPanel();Feed("You",raw);panel.MarkQuestion(raw);
            if(!ProviderAccess.Confirm(profile.P.Model,raw,Consent)){Feed("Status","Request cancelled. Check the selected provider.");return;}
            if(profile.P.Model=="Local"&&!Assets.ModelReady){
                SetState("offline","Model not installed · Commands available");
                Feed("Alfred","Local chat needs one model download. Open Models → Install chat. Voice commands still work.");return;
            }
            string prompt=raw,context=profile.Relevant(raw);
            string modelPrompt=Daily.Writing(prompt)?Daily.WritingPrompt(prompt):prompt;
            Turn[] recent=turns.ToArray();
            var request=new CancellationTokenSource();active=request;
            var ct=request.Token;var prefs=profile.P;
            replyActive=true;lastChat=DateTime.MinValue;panel.Working(true);
            panel.Entry("Alfred · "+prefs.Model,"");
            SetState("processing","Preparing reply…");
            if(speechInput!=null)speechInput.Enabled=!oneShot&&prefs.Wake;
            ThreadPool.QueueUserWorkItem(delegate{
                string result=null,problem=null,outputWarning=null;
                Action<string> progress=delegate(string s){
                    if(s.StartsWith("Speech unavailable"))outputWarning=s;
                    Ui(delegate{if(request==active&&!ct.IsCancellationRequested)SetState(s.StartsWith("Speaking")?"speaking":"processing",s);});
                };
                var display=new AnswerQueue(Ui,delegate(string chunk){if(active==request&&!ct.IsCancellationRequested)panel.Append(chunk);});
                VoiceOutput output=prefs.Speak?new VoiceOutput(prefs,ct,progress):null;
                try{
                    result=brain.Answer(prefs,recent,context,modelPrompt,progress,delegate(string delta){
                        display.Push(delta);
                        if(output!=null)output.Append(delta);
                    },ct);
                }catch(Exception ex){problem=ex.Message;}
                finally{
                    long peak=brain.Host.PeakMB;
                    Ui(delegate{
                        if(request!=active)return;
                        lastPeak=peak;
                        if(ct.IsCancellationRequested||problem!=null||prefs.Model!="Local"||prefs.ReleaseAlways||LocalHost.Pressure()||brain.Host.OverBudget()){
                            brain.Host.Unload();lastChat=DateTime.MinValue;
                        }else lastChat=DateTime.UtcNow;
                    });
                    if(output!=null)try{output.Finish();}catch(Exception e){outputWarning=e.Message;}
                }
                Ui(delegate{
                    if(active!=request)return;
                    bool stopped=ct.IsCancellationRequested;
                    active=null;replyActive=false;request.Dispose();
                    if(stopped)Feed("Status","Stopped");
                    else if(problem!=null)Feed("Status",problem);
                    else{
                        panel.RecallReply(result);
                        turns.Add(new Turn("user",prompt));turns.Add(new Turn("assistant",result));
                        if(turns.Count>16)turns.RemoveRange(0,2);
                        panel.Latency(brain.Provider,brain.FirstMs,brain.TotalMs,lastPeak);
                        if(outputWarning!=null)Feed("Voice",outputWarning);
                        if(voice&&!paused&&prefs.Follow&&followCount<2){followCount++;listenOnReady=true;}else followCount=0;
                    }
                    AfterWorker();
                    if(!stopped&&problem!=null)SetState("error","Reply failed · see Conversation");
                });
            });
        }
        void SpeakLine(string line,bool preview=false,Preferences settings=null){
            if((!preview&&!profile.P.Speak)||active!=null||closing||String.IsNullOrEmpty(line))return;
            var request=new CancellationTokenSource();active=request;
            var ct=request.Token;
            Interlocked.Exchange(ref speechBusy,1);DisposeWake();
            SetState("speaking",line);
            if(panel!=null)panel.Working(true);
            ThreadPool.QueueUserWorkItem(delegate{
                var voice=new VoiceOutput(settings??profile.P,ct,delegate(string s){if(s.StartsWith("Speech unavailable"))Ui(delegate{Feed("Voice",s);panel.Progress(s);});});
                try{voice.Append(line);voice.Finish();}catch(Exception ex){Ui(delegate{Feed("Voice",ex.Message);});}
                Ui(delegate{
                    if(active==request){active=null;request.Dispose();Interlocked.Exchange(ref speechBusy,0);AfterWorker();}
                });
            });
        }
    }

    static class WakeSetup {
        public static string Create(string phrase,int sensitivity,string root){
            string wake=Path.Combine(root,"models","wake");
            string[] lines=File.ReadAllLines(Path.Combine(wake,"keywords.txt"));
            if(phrase!=""){
                if(!Regex.IsMatch(phrase,@"\A[a-z]{2,14} [a-z]{2,14}\z"))throw new ArgumentException("Use two English words for the optional wake phrase.");
                var tokens=new HashSet<string>(File.ReadAllLines(Path.Combine(wake,"tokens.txt")).Select(x=>x.Split(' ')[0]));
                var encoded=new List<string>();
                foreach(string word in phrase.ToUpperInvariant().Split(' ')){
                    string left="▁"+word;
                    while(left.Length>0){
                        int size=left.Length;while(size>0&&!tokens.Contains(left.Substring(0,size)))size--;
                        if(size==0)throw new ArgumentException("These words aren't in the wake engine vocabulary.");
                        encoded.Add(left.Substring(0,size));left=left.Substring(size);
                    }
                }
                lines=new[]{String.Join(" ",encoded)+" :3.0 #0.10 @"+phrase.Replace(' ','_')};
            }
            string path=Path.Combine(Program.Temp,"wake-"+sensitivity+"-"+phrase.Replace(' ','_')+".txt");
            File.WriteAllLines(path,lines.Select(x=>x.Replace("#0.10",new[]{"#0.25","#0.10","#0.05"}[sensitivity])),new UTF8Encoding(false));
            return path;
        }
    }
}
