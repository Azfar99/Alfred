using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Alfred {
    sealed partial class Studio {
        readonly Dictionary<Control,string> originals=new Dictionary<Control,string>();
        readonly Dictionary<string,string> bengali=new Dictionary<string,string>{
            {"No saved chats yet. Save a completed reply to return to it here.","কোনো আলাপ রাখা হয়নি। উত্তর পাওয়ার পর আলাপ রাখুন।"},
            {"Search titles on this page","এই পাতার শিরোনাম খুঁজুন"},{"Page","পাতা"},{"Last page","শেষ পাতা"},
            {"No matches on this page","এই পাতায় মিল পাওয়া যায়নি"},{"Search unavailable","এখন খোঁজা যাচ্ছে না"},{"Searching…","খুঁজছি…"},
            {"Dictation","ডিক্টেশন"},{"Record","রেকর্ড"},{"Clear","মুছুন"},{"Use as question","প্রশ্নে নিন"},{"Copy text","লেখা কপি"},{"Restore words","আগের লেখা"},
            {"Ready to dictate","কথা বলার জন্য প্রস্তুত"},{"Edited draft","সম্পাদিত খসড়া"},{"Review before using","ব্যবহারের আগে দেখে নিন"},
            {"Save vocabulary","শব্দতালিকা রাখুন"},{"Heard","যা শুনেছি"},{"Review before sending","পাঠানোর আগে দেখে নিন"},
            {"Ask Alfred","লিখুন"},{"Conversation","আলাপ"},{"Memory","স্মৃতি"},{"Skills","দক্ষতা"},{"Voice","কণ্ঠ"},{"Activity","কার্যকলাপ"},
            {"Models","মডেল"},{"Saved chats","সংরক্ষিত আলাপ"},{"Desktop","ডেস্কটপ"},{"Send","পাঠান"},{"New chat","নতুন আলাপ"},
            {"Exit Alfred","বন্ধ করুন"},{"Pause mic","মাইক বন্ধ"},{"Enable wake","ডাকলে শুনুন"},{"Local time","সময়"},
            {"Attach text","ফাইল দিন"},{"Save a fact","মনে রাখুন"},{"Copy reply","কপি করুন"},{"Edit last","সম্পাদনা"},
            {"Stop   Esc","থামুন  Esc"},{"Talk   Ctrl+Alt+A","বলুন  Ctrl+Alt+A"},{"Voice input","কথা বলুন"},
            {"Save","রাখুন"},{"Save chat","আলাপ রাখুন"},{"Continue","আলাপ খুলুন"},{"Delete","মুছুন"},
            {"Previous","আগের"},{"Next","পরের"},{"Apply","প্রয়োগ"},{"Switch","বদলান"},{"Active project","চলতি প্রকল্প"},
            {"Back up journal","ব্যাকআপ নিন"},{"Recover chats","পুনরুদ্ধার"},{"Enable / disable","চালু বা বন্ধ"},{"Remove","সরান"},
            {"Save provider","সেটিংস রাখুন"},{"Save voice","কণ্ঠ সেট করুন"},{"Install / update","যোগ বা আপডেট"},
            {"Daylight theme","দিনের আলো"},{"Always on top","সব সময় উপরে"},{"Hide orb","অরব আড়াল করুন"},{"Reduced motion","কম নড়াচড়া"},
            {"Snap near edges","কিনারায় আটকান"},{"Orb size","আকার"},{"Opacity %","অস্বচ্ছতা %"},
            {"Close window to exit Alfred","উইন্ডো বন্ধ করলে অ্যাপ বন্ধ হবে"},{"Guide","সহায়িকা"},
            {"Use this project's memories in local answers","লোকাল উত্তরে এই প্রকল্পের স্মৃতি ব্যবহার করুন"},
            {"Remove key","চাবি সরান"},{"Forget all","সব ভুলুন"},{"Forget selected","নির্বাচিতটি ভুলুন"},{"Export all","রপ্তানি"},
            {"Speech rate","কথার গতি"},{"Chat size","লেখার আকার"},{"Recognition","ভাষা শনাক্তকরণ"},{"English speech","ইংরেজি কণ্ঠ"},
            {"Alfred app","আলফ্রেড অ্যাপ"},{"Local chat","লোকাল চ্যাট"},{"Unload model","মডেল বন্ধ করুন"},
            {"Unloaded","বন্ধ"},{"Loading…","চালু হচ্ছে…"},{"Unload local chat after every reply","প্রতিটি উত্তরের পর লোকাল মডেল বন্ধ করুন"},
            {"Search workspace      Ctrl K","খুঁজুন                 Ctrl K"},{"Deep voice","গভীর কণ্ঠ"},{"Test English","ইংরেজি শুনুন"},{"Check mic","মাইক পরীক্ষা"},{"Speaker or headphones","স্পিকার বা হেডফোন"}
        };
        string Tr(string s){string value;return profile.P.Bengali&&bengali.TryGetValue(s,out value)?value:s;}
        void Localize(Control parent){
            foreach(Control c in parent.Controls){
                if(c!=project&&(c is Button||c is Label||c is CheckBox)&&c!=wake){
                    string original;
                    if(!originals.TryGetValue(c,out original)){
                        original=c.Text.Trim();
                        if(bengali.ContainsKey(original))originals[c]=original;else original=null;
                    }
                    if(original!=null){
                        c.Text=(c.Parent==rail?"   ":"")+Tr(original);
                        c.AccessibleName=Tr(original);
                    }
                }
                if(c.HasChildren)Localize(c);
            }
            wake.Text=Tr(muted?"Enable wake":"Pause mic");
            project.Text=Tr(titles[page]);UpdateWelcome();
        }
        public void OpenView(int index){View(index);}
        void DesktopOptions(){
            var p=pages[7];var pref=profile.P;
            var ui=Choice(p,"Interface / ভাষা",8,4,190,"English","বাংলা");ui.SelectedIndex=pref.Bengali?1:0;
            var size=Number(p,"Orb size",222,4,72,180);size.Value=pref.OrbSize;
            var opacity=Number(p,"Opacity %",409,4,40,100);opacity.Value=pref.Opacity;
            var top=Check(p,"Always on top",84);top.Checked=pref.Pin;
            var hide=Check(p,"Hide orb",120);hide.Checked=pref.HideOrb;
            var reduce=Check(p,"Reduced motion",156);reduce.Checked=pref.ReduceMotion;
            var snap=Check(p,"Snap near edges",192);snap.Checked=pref.Snap;
            var exit=Check(p,"Close window to exit Alfred",228);exit.Checked=pref.ExitOnClose;
            var day=Check(p,"Daylight theme",264);day.Checked=pref.Daylight;
            TextAt(p,"Click the orb for quick input. Right-click for settings. You can always get back from the tray. Startup is manual. Ctrl+1–9 switches pages. Ctrl+F searches this chat.",8,298,564,80,10,Fog);
            ButtonAt(p,"Apply",8,385,130,delegate{
                profile.Change(v=>{v.OrbSize=(int)size.Value;v.Opacity=(int)opacity.Value;v.Pin=top.Checked;v.HideOrb=hide.Checked;
                    v.ReduceMotion=reduce.Checked;v.Snap=snap.Checked;v.ExitOnClose=exit.Checked;v.Bengali=ui.SelectedIndex==1;v.Daylight=day.Checked;});
                Theme(day.Checked);Localize(this);LayoutRail();UpdateOrb();Event("desktop.preferences");
                status.Text=profile.P.Bengali?"সেটিংস রাখা হয়েছে":"Desktop preferences saved.";
            },true);
            ButtonAt(p,"Guide",154,385,125,Guide);
        }
        public void Guide(){
            using(var guide=new Form{Text="Welcome to Alfred   ·   শুরু করুন",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(538,398),BackColor=Night,ForeColor=White,Font=Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
                TextAt(guide,"Make Alfred yours",25,18,477,50,19,Mint,true);
                TextAt(guide,"Type a command to get started. No sign-in required.\nবাংলা বা ইংরেজিতে লিখুন। কথা বলতে Talk চাপুন।",27,75,468,66,11,White);
                TextAt(guide,"The microphone stays off until you start it. Enable wake lets Alfred listen locally. Chats are only saved on request. Cloud use needs separate consent.",27,156,480,87,10,Fog);
                int target=0;
                ButtonAt(guide,"Models",26,252,143,delegate{target=3;guide.Close();});
                ButtonAt(guide,"Voice",181,252,143,delegate{target=4;guide.Close();});
                ButtonAt(guide,"Desktop / বাংলা",336,252,166,delegate{target=7;guide.Close();});
                var start=ButtonAt(guide,"Start with commands",26,321,476,delegate{guide.Close();},true);
                guide.AcceptButton=start;guide.ShowDialog(this);View(target);
            }
        }
    }

    sealed partial class Orb {
        Form quick;
        Label quickState,quickReply;
        string recent="";
        void ApplyDesktop(){
            int wanted=profile.P.OrbSize;
            if(diameter!=wanted){
                diameter=wanted;surfaceGraphics.Dispose();surface.Dispose();
                surface=new Bitmap(diameter,diameter,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                surfaceGraphics=Graphics.FromImage(surface);surfaceGraphics.SmoothingMode=SmoothingMode.AntiAlias;
                surfaceGraphics.ScaleTransform(diameter/32f,diameter/32f);ClientSize=new Size(diameter,diameter);
                using(var path=new GraphicsPath()){path.AddEllipse(0,0,diameter,diameter);Region=new Region(path);}
                Location=Clamp(Location);
                if(!System.IO.File.Exists(System.IO.Path.Combine(Program.Data,"position.ini"))&&!Program.Diagnostic){
                    var area=Screen.PrimaryScreen.WorkingArea;
                    Location=Clamp(new Point(area.Right-diameter-18,area.Top+22));
                }
            }
            RefreshOverlay(true);Render();
        }
        void UpdateQuick(string value){
            recent=value.Length>200?value.Substring(0,200)+"…":value;
            if(quickReply!=null&&!quickReply.IsDisposed)quickReply.Text=recent;
        }
        void ShowQuick(){
            if(quick!=null&&!quick.IsDisposed){quick.Activate();return;}
            quick=new Form{Text="Alfred",TopMost=profile.P.Pin,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                FormBorderStyle=FormBorderStyle.FixedToolWindow,BackColor=Color.FromArgb(24,24,23),ForeColor=Color.White,ClientSize=new Size(382,219),Font=new Font("Nirmala UI",10),KeyPreview=true};
            var area=Screen.FromPoint(Location).WorkingArea;
            quick.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-quick.Width,Left+diameter-quick.Width)),
                Top+diameter+quick.Height<area.Bottom?Top+diameter:Math.Max(area.Top,Top-quick.Height));
            quickState=new Label{Text=message,Bounds=new Rectangle(16,10,350,29),ForeColor=Color.FromArgb(237,199,133),AutoEllipsis=true};
            quickReply=new Label{Text=recent,Bounds=new Rectangle(16,44,350,73),AutoEllipsis=true,UseMnemonic=false};
            var box=new TextBox{Bounds=new Rectangle(16,120,350,35),MaxLength=3500,AccessibleName="Quick question"};
            quick.Controls.AddRange(new Control[]{quickState,quickReply,box});
            string[] labels=profile.P.Bengali?new[]{"বলুন","থামুন","খুলুন","পাঠান"}:new[]{"Talk","Stop","Expand","Send"};
            Action[] actions={ManualListen,StopAll,delegate{quick.Close();ShowPanel();},delegate{
                if(active!=null||busy)return;string text=box.Text;box.Clear();Accept(text,false);
            }};
            for(int i=0;i<4;i++){
                var button=new Button{Text=labels[i],Bounds=new Rectangle(16+i*89,166,82,38),FlatStyle=FlatStyle.Flat,
                    ForeColor=i==3?Color.Black:Color.White,BackColor=i==3?Color.FromArgb(237,199,133):Color.FromArgb(44,44,42)};
                button.FlatAppearance.BorderSize=0;var click=actions[i];button.Click+=delegate{click();};quick.Controls.Add(button);
                if(i==3)quick.AcceptButton=button;
            }
            quick.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)quick.Close();};
            if(Program.Diagnostic)Offscreen(quick);quick.Show();box.Focus();
        }
        void SnapOrb(){
            Rectangle area=Screen.FromPoint(Location).WorkingArea;
            int x=Left,y=Top;
            if(profile.P.Snap){
                if(x-area.Left<20)x=area.Left;else if(area.Right-Right<20)x=area.Right-diameter;
                if(y-area.Top<20)y=area.Top;else if(area.Bottom-Bottom<20)y=area.Bottom-diameter;
            }
            Location=Clamp(new Point(x,y));SavePosition();
        }
        void TrayOptions(){
            menu.Items.Clear();
            AddMenu("Open Alfred",ShowPanel,true);
            AddMenu("Quick conversation",ShowQuick,true);
            AddMenu("Talk   Ctrl+Alt+A",ManualListen,true);
            AddMenu(paused?"Enable wake":"Pause microphone",delegate{if(paused)Resume();else Pause();},true);
            AddMenu("Desktop settings",delegate{ShowPanel();panel.OpenView(7);},true);
            AddMenu("Activity",delegate{ShowPanel();panel.OpenView(5);},true);
            if(pendingPower.Length>0)AddMenu("Cancel pending power action",delegate{pendingPower="";},true);
            AddMenu("Exit Alfred",Close,true);menuOpen=true;menu.Show(Cursor.Position);
        }
    }
}
