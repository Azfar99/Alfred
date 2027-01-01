using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Alfred {
    // Rules run after recognition and intent selection. Output is always data.
    static class Vocabulary {
        internal static string Apply(string text,string rules){
            if(String.IsNullOrWhiteSpace(rules))return text;
            if(rules.Length>2400)throw new InvalidDataException("Vocabulary is limited to 2400 characters.");
            var pairs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string line in rules.Split('\n')){
                if(String.IsNullOrWhiteSpace(line))continue;
                var pair=line.Trim().Split('=');
                if(pair.Length!=2||pair.Any(v=>!Regex.IsMatch(v.Trim(),@"\A[\p{L}\p{M}\p{N} .+#'-]{1,54}\z")||v.Trim().Length==0))
                    throw new InvalidDataException("Write one pair per line, for example আলফ্রেড = Alfred.");
                if(pairs.Count>=32||pairs.ContainsKey(pair[0].Trim()))throw new InvalidDataException("Use up to 32 unique phrases.");
                pairs.Add(pair[0].Trim(),pair[1].Trim());
            }
            if(pairs.Count==0)return text;
            string pattern=@"(?<![\p{L}\p{M}\p{N}_])(?:"+String.Join("|",pairs.Keys.OrderByDescending(x=>x.Length).Select(Regex.Escape))+@")(?![\p{L}\p{M}\p{N}_])";
            var result=Regex.Replace(text,pattern,m=>pairs[m.Value],RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(150));
            if(result.Length>12000)throw new InvalidDataException("Corrected text is too long.");
            return result;
        }
        internal static void Verify(){
            if(Apply("আজকের মেতিন কখন শুরু হবে।","মেতিন=meeting")!="আজকের meeting কখন শুরু হবে।"||
               Apply("Alfred Alfredson","Alfred=Assistant\nAssistant=Other")!="Assistant Alfredson"||
               Apply("new york","new=old\nnew york=NYC")!="NYC"||
               Apply("some text","")!="some text")throw new Exception("Vocabulary");
            try{Apply("abc","bad rule");throw new Exception("Invalid rule");}catch(InvalidDataException){}
        }
    }

    sealed partial class Studio {
        internal Action<string,string> CaptureNote;
        TextBox pad,rules;
        ComboBox padLanguage;
        Label padStatus,original;
        Button recordNote,stopNote,applyRules,acceptNote,resetNote,copyNote;
        string rawNote="";
        void PadPage(){
            var p=pages[8];
            padLanguage=Choice(p,"Recognition",8,0,184,"Automatic","বাংলা","English");
            recordNote=ButtonAt(p,"Record",206,20,125,delegate{
                if(pad.TextLength==0||Confirm("Replace this draft with a new recording?"))CaptureNote(new[]{"auto","bn","en"}[padLanguage.SelectedIndex],null);
            },true);
            stopNote=ButtonAt(p,"Stop   Esc",344,20,119,delegate{Stop();});
            padStatus=TextAt(p,"Speak one thought at a time. Review the text before using it.",8,69,p.Width-22,35,10,Blue);Stretch(padStatus);
            original=TextAt(p,"",8,105,p.Width-24,50,11,Fog);original.AutoEllipsis=true;Stretch(original);
            pad=NoteBox(p,"Editable dictation",162,119,12000);
            pad.TextChanged+=delegate{if(pad.Focused)padStatus.Text=Tr("Edited draft");};
            acceptNote=ButtonAt(p,"Use as question",8,295,162,UseNote,true);
            resetNote=ButtonAt(p,"Restore words",181,295,143,delegate{pad.Text=rawNote;padStatus.Text=Tr("Original words restored");});
            copyNote=ButtonAt(p,"Copy text",335,295,110,delegate{if(pad.TextLength>0){Clipboard.SetText(pad.Text);padStatus.Text=Tr("Copied");}});
            ButtonAt(p,"Clear",456,295,95,delegate{if(!working)ClearNote();});
            TextAt(p,"Personal vocabulary    /    heard = preferred     ·     আলফ্রেড = Alfred",8,348,595,34,10,Fog);
            rules=NoteBox(p,"Your local correction rules",388,75,2400);
            rules.Text=profile.P.Vocabulary??"";
            applyRules=ButtonAt(p,"Save vocabulary",8,477,176,delegate{
                string value=rules.Text.Trim();Vocabulary.Apply("",value);
                if(rawNote!=""&&pad.Text!=Vocabulary.Apply(rawNote,profile.P.Vocabulary)&&!Confirm("Replace your edits with a corrected copy of the original words?"))return;
                profile.Change(v=>v.Vocabulary=value);
                if(rawNote!="")pad.Text=Vocabulary.Apply(rawNote,value);
                padStatus.Text=Tr("Vocabulary saved on this PC");
            });
            TextAt(p,"One correction per line. Applies to dictation only.",198,476,399,48,10,Fog);
        }
        TextBox NoteBox(Panel p,string title,int top,int height,int limit){
            var box=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Font=FontAt(12),AccessibleName=title,
                BackColor=Tile,ForeColor=White,BorderStyle=BorderStyle.FixedSingle,MaxLength=limit};
            Place(p,box,8,top,p.Width-33,height);Stretch(box);return box;
        }
        internal void ClearNote(){
            rawNote=original.Text=pad.Text="";
            padStatus.Text=Tr("Ready to dictate");
        }
        internal void PreviewNote(string value,long elapsed){
            rawNote=value;original.Text=Tr("Heard")+"   /   "+value;
            pad.Text=Vocabulary.Apply(rawNote,profile.P.Vocabulary);
            padStatus.Text=Tr("Review before using")+"    ·    "+elapsed+" ms";
        }
        void UseNote(){
            string value=pad.Text.Trim();if(value.Length<1||value.Length>3499)throw new InvalidOperationException("Select a draft of 1–3499 characters.");
            if((input.TextLength>0||attachment!="")&&!Confirm("Replace the current draft and remove its attachment?"))return;
            attachment="";input.Text="?"+value;View(0);input.SelectionStart=input.TextLength;status.Text=Tr("Review before sending");
        }
        void NoteWorking(bool value){
            stopNote.Enabled=value;
            pad.Enabled=rules.Enabled=applyRules.Enabled=acceptNote.Enabled=recordNote.Enabled=copyNote.Enabled=resetNote.Enabled=padLanguage.Enabled=!value;
        }
        internal void NoteStatus(string text){padStatus.Text=text;}
    }

    sealed partial class Orb {
        volatile SpeechInput noteDevice;
        bool capturingNote;
        void CaptureNote(string language,string fixture){
            if(active!=null||busy||inputBusy||dictating||closing||!paused||speechInput!=null){
                panel.NoteStatus("Pause wake listening and finish the current task before recording.");return;
            }
            if(fixture!=null&&!Program.Diagnostic)throw new InvalidOperationException();
            var request=new CancellationTokenSource();active=request;
            var token=request.Token;capturingNote=true;panel.Working(true);panel.NoteStatus("Starting…");
            ThreadPool.QueueUserWorkItem(delegate{
                string path=Path.Combine(Program.Temp,"note-"+Guid.NewGuid().ToString("N"));
                string result=null,error=null;long elapsed=0;
                try{
                    if(fixture==null){
                        using(var input=new SpeechInput(Path.Combine(Program.Root,"engine","sherpa"),Path.Combine(Program.Root,"models"))){
                            input.Enabled=false;input.Start();noteDevice=input;
                            try{
                                using(var session=input.BeginSession()){
                                    Ui(delegate{if(!token.IsCancellationRequested){SetState("recording","Recording dictation");panel.NoteStatus("Listening   ·   Pause for a second to finish");}});
                                    var seg=session.Next(token,30,1.05,10);
                                    if(seg==null)throw new IOException("No speech detected. Check your microphone and retry.");
                                    seg.Save(path+".wav");
                                }
                            }finally{noteDevice=null;}
                        }
                    }
                    token.ThrowIfCancellationRequested();
                    Ui(delegate{if(!token.IsCancellationRequested){SetState("processing","Transcribing on this PC");panel.NoteStatus("Transcribing on this PC…");}});
                    using(var decoder=new SpeechTranscriber()){
                        result=decoder.Transcribe(fixture??path+".wav",path,token,language,true);elapsed=decoder.ElapsedMs;
                    }
                    if(String.IsNullOrWhiteSpace(result))throw new IOException("No usable speech. Try again.");
                }catch(Exception e){error=e.Message;}
                finally{TryDelete(path+".wav");TryDelete(path+".txt");}
                Ui(delegate{
                    if(active!=request)return;
                    active=null;capturingNote=false;request.Dispose();AfterWorker();
                    if(token.IsCancellationRequested)panel.NoteStatus("Cancelled. Your previous draft is unchanged.");
                    else if(error!=null)panel.NoteStatus("Dictation unavailable. "+error);
                    else try{panel.PreviewNote(result,elapsed);}catch(Exception ex){panel.NoteStatus(ex.Message);}
                });
            });
        }
    }
}
