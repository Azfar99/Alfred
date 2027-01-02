using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Alfred {
    sealed partial class Studio {
        internal void ValidateLabels(){
            profile.P.Bengali=true;Localize(this);
            if(!nav[0].Text.Contains("আলাপ"))throw new Exception("Localization not applied");
            profile.P.Bengali=false;Localize(this);
            if(!nav[0].Text.Contains("Conversation"))throw new Exception("Language not restored");
        }
        internal async Task VerifySearch(){
            string scope=profile.P.Project;
            string fixture=journal.Save(scope,new[]{new Turn("user","meeting"),new Turn("assistant","test")});
            try{
                View(6);filter.Text="no result";filter.Text="সভা";
                for(int i=0;i<150&&searching!=null;i++)await Task.Delay(20);
                if(saved.Items.Count!=1||((Record)saved.SelectedItem).Id!=fixture)throw new Exception("Bilingual lookup or stale result");
                filter.Text="meeting";View(0);await Task.Delay(210);
                if(saved.Items.Count!=0||searching!=null)throw new Exception("Search escaped active view");
            }finally{journal.Forget(scope,fixture);filter.Clear();CancelLookup();View(0);}
        }
        internal bool ContainsReply(string text){return transcript.Text.Contains(text);}
    }
    sealed partial class Orb {
        async void VerifyJourney(){
            string report=Path.Combine(Program.Data,"journey.txt");
            Action<string> test=delegate(string text){File.AppendAllText(report,text+Environment.NewLine);};
            try{
                var watch=Stopwatch.StartNew();
                profile.P.Speak=false;profile.P.HideOrb=true;paused=true;
                ApplyDesktop();ShowPanel();panel.ValidateLabels();
                if(speechInput!=null||!paused)throw new Exception("Unexpected mic startup");
                DailyTasks(test);
                var lookup=Stopwatch.StartNew();
                await panel.VerifySearch();test("PASS saved search rapid replacement, bilingual result and view cancellation. fixture_ms="+lookup.ElapsedMilliseconds);
                long lookupTime=lookup.ElapsedMilliseconds;
                var skill=Recipe.Import(File.ReadAllText(Path.Combine(Program.Root,"skills","briefing.json")));
                skill.Enabled=true;profile.P.Skills.Add(skill);
                panel.Hide();ShowQuick();
                test("shell_ms="+(watch.ElapsedMilliseconds-lookupTime)+" app_mb="+(Process.GetCurrentProcess().WorkingSet64>>20));
                var textBox=quick.Controls.OfType<TextBox>().Single();textBox.Text="/brief";
                ((Button)quick.AcceptButton).PerformClick();
                if(!quickReply.Text.Contains("storage")||panel.Visible)throw new Exception("Quick tool flow");
                test("PASS overlay skill result, mic off and UI language switch");
                var sw=Stopwatch.StartNew();
                using(var canvas=new Bitmap(144,144))using(var graphics=Graphics.FromImage(canvas)){
                    graphics.ScaleTransform(4.5f,4.5f);
                    foreach(string phase in new[]{"idle","listening","recording","processing","thinking","permission","tool","speaking","background","paused","error","offline"}){
                        for(int i=0;i<10;i++)orbVisual.Draw(graphics,i/30.0,phase,0,phase=="paused",false);
                        canvas.Save(Path.Combine(Program.Data,phase+".png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                test("120_frames_with_png_ms="+sw.ElapsedMilliseconds);
                if(Assets.ModelReady){
                    textBox.Text="?Return exactly the result of 20 + 22 as digits.";
                    ((Button)quick.AcceptButton).PerformClick();
                    await WaitForReply();
                    if(turns.Count!=2||turns[1].role!="assistant")throw new Exception("Missing completed pair.");
                    string result=turns[1].content;
                    if(!System.Text.RegularExpressions.Regex.IsMatch(result,@"(?<!\d)(42|৪২)(?!\d)")||
                       !quickReply.Text.Contains(result)||!panel.ContainsReply(result))
                        throw new Exception("Model output did not agree across the two views.");
                    test("PASS model to compact and main views. first_ms="+brain.FirstMs+" total_ms="+brain.TotalMs);
                    string id=new Journal(Program.Data).Save(profile.P.Project,turns.ToArray());
                    turns.Clear();
                    panel.Restore(new Journal(Program.Data).Open(profile.P.Project,id));
                    if(turns.Count!=2)throw new Exception("History");
                    if(brain.Host.Loaded)using(var worker=Process.GetProcessById(brain.Host.Child)){
                        var idle=Stopwatch.StartNew();
                        do{RetireModel();await Task.Delay(100);}while(!worker.HasExited&&idle.Elapsed.TotalSeconds<24);
                        if(!worker.HasExited)throw new Exception("Idle model was retained");
                        test("PASS real idle process release. wait_ms="+idle.ElapsedMilliseconds);
                    }
                    textBox.Text="?List the first 200 numbers in order, one per line.";((Button)quick.AcceptButton).PerformClick();
                    await Task.Delay(160);
                    sw.Restart();StopAll();await WaitForReply();
                    if(turns.Count!=2)throw new Exception("Cancelled request saved");
                    test("PASS recovery and cancellation. cancel_ms="+sw.ElapsedMilliseconds);
                }
                textBox.Text="unsent draft";panel.Clear();
                if(textBox.TextLength!=0||quickReply.Text.Length!=0||turns.Count!=0)throw new Exception("Overlay context survived reset");
                test("PASS overlay and conversation reset");
                quick.Close();ShowPanel();
                if(!panel.Visible)throw new Exception("Expand");
                if(File.Exists(Path.Combine(Program.Root,"build","input-2.wav"))&&File.Exists(Path.Combine(Program.Root,"models","ggml-bengali-q5_1.bin"))){
                    panel.HomeForTest();panel.Snap("home");if(panel.Film){panel.Theme(true);panel.Snap("day");panel.Theme(false);panel.Snap("dark");}await panel.ShowPad();test("PASS real ASR fixture, reversible vocabulary and review without auto-send");
                    if(panel.Film){await panel.DemoChat();test("PASS recorded local Bengali answer, save and lookup");}
                }
                test("PASS desktop flow");
            }catch(Exception ex){Environment.ExitCode=1;test(ex.ToString());}
            finally{Close();}
        }
        void DailyTasks(Action<string> log){
            if(!Program.Diagnostic||!Program.Data.StartsWith(Path.Combine(Program.Root,"build","journey-"),StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Fixtures require isolated app data");
            Action<bool,string> check=delegate(bool ok,string name){if(!ok)throw new Exception(name);log("PASS "+name);};
            foreach(string[] item in new[]{
                new[]{"এখন কয়টা বাজে","time"},new[]{"What is the time?","time"},new[]{"What is the date?","date"},
                new[]{"আজকের তারিখ বলো","date"},new[]{"How much free RAM is there?","memory-info"},
                new[]{"How much disk space is available?","disk-info"},new[]{"How much time is left on my timer?","timer-remaining"}
            })check(!Policy.Dialogue(item[0])&&Commands.Parse(item[0]).Kind==item[1],"local route "+item[1]);
            check(Helpers.MemoryInfo().Contains("GB")&&Helpers.DiskInfo().Contains("GB"),"live RAM and free storage");
            foreach(string[] pair in new[]{
                new[]{"হিসাব করো ১২৫ গুণ ৮","1000"},new[]{"Calculate 1000 minus 125.","875"},
                new[]{"What is 15 plus 27?","42"},new[]{"Calculate 10% * 1500","150"},new[]{"১২ গুণ ৩","36"}
            }){
                var calc=Commands.Parse(pair[0]);
                check(!Policy.Dialogue(pair[0])&&calc.Kind=="calculate"&&
                    SmallCalculation.Evaluate(calc.Value).ToString(System.Globalization.CultureInfo.InvariantCulture)==pair[1],"calculation "+pair[1]);
            }
            var note=Commands.Parse("নোট লিখে রাখো কাল দুধ কিনতে হবে");
            check(note.Kind=="note-save"&&Policy.Review(note.Kind),"note permission");
            Helpers.SaveNote(note.Value);
            check(File.ReadAllText(Helpers.NotesFile).Contains("কাল দুধ কিনতে হবে"),"isolated note write and read");
            var timer=Commands.Parse("set a twenty-five minute timer");
            check(timer.Kind=="timer"&&timer.Value=="1500"&&Policy.Review(timer.Kind),"spoken 25 minute timer");
            UpdateTimer(timer);UpdateTimer(Commands.Parse("এক মিনিটের টাইমার দাও"));
            string file=Path.Combine(Program.Data,"timers.txt");
            check(timers.Count==2&&File.ReadAllLines(file).Length==2,"two persisted timers");
            check(!TakeDueTimers(DateTime.UtcNow)&&TakeDueTimers(DateTime.UtcNow.AddSeconds(70))&&timers.Count==1,"simulated deadline expires only the shorter timer");
            var cancel=Commands.Parse("Cancel my timer.");
            check(cancel.Kind=="timer-cancel"&&Policy.Review(cancel.Kind),"cancel authorization");
            UpdateTimer(cancel);check(timers.Count==0&&File.ReadAllLines(file).Length==0,"timer cancellation persists");
            check(Commands.Parse("set a timer for -5 minutes").Kind=="unknown"&&Commands.Parse("do not cancel my timer").Kind=="unknown","reject negative timers");
            check(Commands.Parse("কম্পিউটার বন্ধ করো না").Kind=="unknown"&&Policy.Review("draft-send")&&Policy.Review("website"),"negative command and external action gates");
            check(VoiceActions.ParseDictation("Please open Notepad and send it.").Kind=="draft-dictate","dictation is literal");
            profile.Remember("Project KITE meeting at noon");
            check(new Profile(Program.Data).Relevant("KITE").Contains("noon"),"memory survives reopen");
            check(!brain.Host.Loaded,"all routine tasks without chat model");
        }
        async Task WaitForReply(){
            var sw=Stopwatch.StartNew();
            while(active!=null){if(sw.Elapsed.TotalSeconds>135)throw new TimeoutException();await Task.Delay(20);}
        }
        static void Offscreen(Form target){
            target.ShowInTaskbar=false;target.StartPosition=FormStartPosition.Manual;
            target.Location=new Point(SystemInformation.VirtualScreen.Left-3000,SystemInformation.VirtualScreen.Top-2000);
        }
    }
}
