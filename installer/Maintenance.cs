using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Alfred maintenance")]
[assembly: AssemblyVersion("3.1.1.0")]
namespace AlfredSetup {
    static class Maintenance {
        const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Alfred";
        static readonly string Root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        static string App {get{return Path.Combine(Root,"Alfred.exe");}}
        static string Link {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Alfred.lnk");}}
        static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
        static void Check(bool result,string problem){if(!result)throw new IOException(problem);}
        static string Hash(string file){
            using(var input=File.OpenRead(file))using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
        }
        static void Physical(string path){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Cannot operate through a link or junction. "+path);
        }
        static string Child(string root,string relative){
            string path=Path.GetFullPath(Path.Combine(root,relative));
            Check(!Path.IsPathRooted(relative)&&!relative.Contains(":")&&path.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase),"Invalid installation path.");
            for(var d=new DirectoryInfo(Path.GetDirectoryName(path));d!=null;d=d.Parent)if(d.Exists)Physical(d.FullName);
            if(Directory.Exists(path)||File.Exists(path))Physical(path);
            return path;
        }
        static void Shortcut(bool create){
            if(!create&&!File.Exists(Link))return;
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic shortcut=shell.CreateShortcut(Link);
            if(File.Exists(Link)&&!Same((string)shortcut.TargetPath,App)){
                Check(!create,"A different Alfred desktop shortcut already exists. Preserve or rename that shortcut first.");return;
            }
            if(!create){File.Delete(Link);return;}
            shortcut.TargetPath=App;shortcut.Arguments="--panel";shortcut.WorkingDirectory=Root;
            shortcut.IconLocation=App+",0";shortcut.Description="Open the Alfred dashboard";shortcut.Save();
            Check(File.Exists(Link),"Unable to create the desktop shortcut.");
        }
        static bool Registered(){
            using(var key=Registry.CurrentUser.OpenSubKey(Key))
                return key!=null&&Same(key.GetValue("InstallLocation") as string,Root);
        }
        static void Register(){
            using(var prior=Registry.CurrentUser.OpenSubKey(Key)){
                if(prior!=null&&!Registered()){
                    string other=prior.GetValue("InstallLocation") as string;
                    Check(!String.IsNullOrEmpty(other)&&!File.Exists(Path.Combine(other,"Alfred.exe")),"A different Alfred installation is registered. Uninstall it first.");
                }
            }
            long size=0;
            foreach(var rel in Package.Core){
                var file=Child(Root,rel);
                Check(File.Exists(file),"Missing "+rel);size+=new FileInfo(file).Length;
            }
            Shortcut(true);
            using(var key=Registry.CurrentUser.CreateSubKey(Key)){
                key.SetValue("DisplayName","Alfred");
                key.SetValue("DisplayVersion","3.1.1");
                key.SetValue("Publisher","Azfar99");
                key.SetValue("DisplayIcon","\""+App+"\",0");
                key.SetValue("InstallLocation",Root);
                key.SetValue("InstallDate",DateTime.Today.ToString("yyyyMMdd"));
                key.SetValue("EstimatedSize",(int)(size/1024));
                var shell=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
                key.SetValue("UninstallString","\""+shell+"\" -NoProfile -File \""+Path.Combine(Root,"Remove-Alfred.ps1")+"\"");
                key.SetValue("NoRepair",1);key.SetValue("NoModify",1);
                key.SetValue("URLInfoAbout","https://github.com/Azfar99/Alfred");
            }
        }

        // Build a complete plan before removing anything. Never trust a local editable manifest.
        static void Tree(string root,string path,List<string> files,HashSet<string> dirs){
            if(!Directory.Exists(path))return;
            Physical(path);dirs.Add(path);
            foreach(var f in Directory.EnumerateFileSystemEntries(path)){
                Check(f.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase),"Invalid installation path.");
                Physical(f);
                if(Directory.Exists(f))Tree(root,f,files,dirs);else files.Add(f);
            }
        }
        static void Remove(string root,bool packages,bool data){
            var files=new List<string>();var dirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names=new List<string>(Package.Core);
            names.Add("release-manifest.json");
            string launcher=Child(root,"Start-Alfred.cmd");
            if(File.Exists(launcher)&&Hash(launcher)=="C0B0B7C5C01EA6F80AE3746B998B1A866D81223A412C3E3ED586D0DF1A2354C3")names.Add("Start-Alfred.cmd");
            if(packages)foreach(string file in new[]{"models/ggml-bengali-q5_1.bin","models/Qwen3.5-4B-Q4_K_M.gguf"}){
                names.Add(file);names.Add(file+".part");
            }
            foreach(string name in names){
                string file=Child(root,name);
                if(File.Exists(file))files.Add(file);
                for(var parent=Directory.GetParent(file);parent!=null&&!Same(parent.FullName,root);parent=parent.Parent)dirs.Add(parent.FullName);
            }
            foreach(string dir in new[]{"temp","cache"})Tree(root,Child(root,dir),files,dirs);
            if(packages)foreach(string dir in new[]{"engine/chat","engine/voice"})Tree(root,Child(root,dir),files,dirs);
            if(data)Tree(root,Child(root,"data"),files,dirs);
            foreach(var file in files){
                Physical(file);
                using(var test=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){}
            }
            foreach(var file in files){Physical(file);File.Delete(file);}
            foreach(var dir in dirs.OrderByDescending(s=>s.Length))
                if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir,false);
        }
        static bool Choose(out bool packages,out bool data){
            using(var dialog=new Form{Text="Uninstall Alfred",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(580,330),
                FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,
                BackColor=Color.FromArgb(25,26,27),ForeColor=Color.White,Font=new Font("Segoe UI",10)}){
                var gold=Color.FromArgb(237,199,133);
                var title=new Label{Text="Remove Alfred",ForeColor=gold,Font=new Font("Segoe UI",18,FontStyle.Bold),Bounds=new Rectangle(24,18,520,43)};
                var info=new Label{Text="The app, bundled speech engine, cache and shortcut will be removed.\nLeave the boxes clear to keep your downloads and personal data.",Bounds=new Rectangle(28,70,535,53)};
                var models=new CheckBox{Text="Also delete downloaded AI, voice and recognition packages",Bounds=new Rectangle(30,126,525,32)};
                var personal=new CheckBox{Text="Also delete personal chats, notes, memories and settings",Bounds=new Rectangle(30,163,525,32)};
                var path=new Label{Text=Root,UseMnemonic=false,AutoEllipsis=true,Bounds=new Rectangle(28,208,525,30),ForeColor=gold};
                var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,Bounds=new Rectangle(277,264,126,40),FlatStyle=FlatStyle.Flat};
                var remove=new Button{Text="Uninstall",DialogResult=DialogResult.OK,Bounds=new Rectangle(417,264,132,40),FlatStyle=FlatStyle.Flat,BackColor=gold,ForeColor=Color.Black};
                dialog.Controls.AddRange(new Control[]{title,info,models,personal,path,cancel,remove});dialog.CancelButton=cancel;dialog.AcceptButton=cancel;
                var result=dialog.ShowDialog();packages=models.Checked;data=personal.Checked;
                return result==DialogResult.OK&&(!data||MessageBox.Show("Permanently delete personal data in "+Path.Combine(Root,"data")+"?","Alfred",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes);
            }
        }

        static void SelfTest(){
            for(int n=0;n<4;n++){
                string test=Child(Root,"removal-test-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(test);
                string model="models/ggml-bengali-q5_1.bin",notes="data/notes/test.txt",voice="engine/voice/test.bin";
                foreach(var item in new[]{"Alfred.exe",model,notes,voice,"keep.me","cache/test","docs/user-file.txt"}){
                    string f=Child(test,item);Directory.CreateDirectory(Path.GetDirectoryName(f));File.WriteAllText(f,"fixture");
                }
                bool packages=(n&1)!=0,data=(n&2)!=0;
                bool rejected=false;try{Child(test,"../escape");}catch(IOException){rejected=true;}
                Check(rejected,"Path protection");
                Remove(test,packages,data);
                Check(!File.Exists(Child(test,"Alfred.exe"))&&File.Exists(Child(test,"keep.me"))&&File.Exists(Child(test,"docs/user-file.txt")),"Core removal");
                Check(File.Exists(Child(test,model))!=packages&&File.Exists(Child(test,voice))!=packages&&File.Exists(Child(test,notes))!=data,"Option mismatch");
                Remove(test,true,true);
                File.Delete(Child(test,"keep.me"));File.Delete(Child(test,"docs/user-file.txt"));
                Directory.Delete(Child(test,"docs"),false);Directory.Delete(test,false);
            }
        }
        [STAThread]static int Main(string[] args){
            bool test=args.Length==1&&args[0]=="--self-test";
            try{
                Check(Root.Length>3&&!Root.StartsWith(@"\\"),"Use a local application folder.");
                string final=Child(Root,"Remove-Alfred.ps1");
                Check(Same(Hash(final),Package.Cleanup),"Missing or modified removal helper. Reinstall the original package.");
                if(test){SelfTest();return 0;}
                if(args.Length==1&&args[0]=="--register"){Register();return 0;}
                if(args.Length!=0)return 2;
                Check(Registered(),"Use Control Panel for the registered copy of Alfred.");
                Application.EnableVisualStyles();
                bool packages,data;
                if(!Choose(out packages,out data))return 0;
                foreach(var p in Process.GetProcessesByName("Alfred"))using(p){
                    if(!p.HasExited&&Same(p.MainModule.FileName,App))
                        throw new IOException("Alfred is running. Choose Exit from its tray menu, then start uninstall again.");
                }
                Remove(Root,packages,data);
                Shortcut(false);
                if(Registered())Registry.CurrentUser.DeleteSubKey(Key,false);
                MessageBox.Show("Alfred has been uninstalled.\n"+(packages?"Downloaded packages removed.":"Downloaded packages kept.")+
                    "\n"+(data?"Personal data removed.":"Personal data kept.")+"\nExternal backups and other files are unchanged.","Alfred");
                return 42; // Allow the Control Panel wrapper to remove the two maintenance files.
            }catch(Exception e){
                if(test)File.WriteAllText(Path.Combine(Root,"maintenance-test.txt"),e.ToString());
                else MessageBox.Show(e.Message,"Alfred maintenance",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}
