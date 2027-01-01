using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Alfred {
    // Only used with the isolated --desktop-check profile. Captures the app client, never the desktop.
    sealed partial class Studio {
        [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);
        internal bool Film {get{return Program.Diagnostic&&Environment.GetEnvironmentVariable("ALFRED_DEMO")=="1";}}
        readonly Stopwatch shotTime=new Stopwatch();
        readonly string shotDir=Path.Combine(Program.Data,"demo");
        int frame;
        internal void Snap(string mark){
            if(!Film)return;
            Directory.CreateDirectory(shotDir);
            if(!shotTime.IsRunning)shotTime.Start();
            Refresh();
            using(var image=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format24bppRgb)){
                using(var g=Graphics.FromImage(image)){
                    IntPtr dc=g.GetHdc();
                    try{if(!PrintWindow(Handle,dc,1))throw new IOException("App preview failed.");}
                    finally{g.ReleaseHdc(dc);}
                }
                image.Save(Path.Combine(shotDir,(frame++).ToString("D4")+".png"),ImageFormat.Png);
            }
            File.AppendAllText(Path.Combine(shotDir,"timeline.txt"),(frame-1)+" "+shotTime.ElapsedMilliseconds+" "+mark+Environment.NewLine);
        }
        internal async Task ScriptInput(TextBox field,string value,string mark){
            field.Text="";
            if(!Film){field.Text=value;return;}
            foreach(var c in value){
                field.AppendText(c.ToString());Snap(mark);await Task.Delay(45);
            }
        }
        internal void HomeForTest(){ResetConversation();View(0);}
        internal async Task ShowPad(){
            ResetConversation();View(8);padLanguage.SelectedIndex=1;
            Snap("pad");await Task.Delay(120);
            CaptureNote("bn",Path.Combine(Program.Root,"build","input-2.wav"));
            var watch=Stopwatch.StartNew();
            while(working&&watch.ElapsedMilliseconds<85000){
                Snap("listen");await Task.Delay(Film?88:50);
            }
            if(working||rawNote.Length==0||rawNote!=pad.Text)throw new Exception("Dictation missing");
            Snap("heard");
            if(!rawNote.Contains("আলফ্রেড"))throw new Exception("Name recognition changed. Check speaker and model.");
            await ScriptInput(rules,"আলফ্রেড = Alfred","vocabulary");
            applyRules.PerformClick();
            if(!pad.Text.Contains("Alfred")||rawNote==pad.Text)throw new Exception("Correction was not applied");
            Snap("corrected");string corrected=pad.Text;
            resetNote.PerformClick();if(pad.Text!=rawNote)throw new Exception("Restore failed");
            pad.Text=corrected;acceptNote.PerformClick();
            if(input.Text!="?"+corrected||Snapshot().Length!=0||page!=0)throw new Exception("Unexpected auto-send");
            Snap("review");
            input.Clear();ResetConversation();
        }
        internal async Task DemoChat(){
            View(0);
            await ScriptInput(input,"?বাংলাদেশের রাজধানীর নাম কী?","ask");
            send.PerformClick();
            var watch=Stopwatch.StartNew();
            while(working&&watch.ElapsedMilliseconds<90000){Snap("answer");await Task.Delay(75);}
            if(working||Snapshot().Length!=2||!lastReply.Contains("ঢাকা"))throw new Exception("Unexpected answer in recorded demo.");
            Snap("reply");
            journal.Save(profile.P.Project,Snapshot());
            View(6);while(searching!=null)await Task.Delay(40);Snap("history");
            await ScriptInput(filter,"বাংলা","search");
            while(searching!=null)await Task.Delay(40);Snap("found");
            profile.Remember("My preferred meeting time is 10 AM.");Reload();View(1);Snap("memory");
            View(0);ResetConversation();Snap("end");
        }
    }
}
