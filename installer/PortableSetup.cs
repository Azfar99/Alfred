using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Alfred Desktop Setup")]
[assembly: AssemblyVersion("3.1.1.0")]
namespace AlfredSetup {
    static class Payload {
        public static void Extract(string folder,Action<int> progress) {
            string path=Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
            if(path.StartsWith(@"\\")||Directory.Exists(path)||File.Exists(path)||path.Length>150)
                throw new IOException("Choose a new, short local installation folder. Existing installations will be preserved.");
            var parent=Directory.GetParent(path);
            if(parent==null||!parent.Exists)throw new IOException("Select an existing parent directory.");
            for(var p=parent;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Choose a physical directory outside junctions.");
            if(new DriveInfo(Path.GetPathRoot(path)).AvailableFreeSpace<650000000L)throw new IOException("At least 650 MB of free space is required.");
            string stage=Path.Combine(parent.FullName,"Alfred-setup-"+Guid.NewGuid().ToString("N"));
            using(var file=Assembly.GetExecutingAssembly().GetManifestResourceStream("app.zip")){
                using(var h=SHA256.Create()){
                    string sha=BitConverter.ToString(h.ComputeHash(file)).Replace("-","");
                    if(!String.Equals(sha,Release.Sha,StringComparison.OrdinalIgnoreCase))throw new IOException("Embedded archive failed integrity validation.");
                }
                file.Position=0;
                using(var archive=new ZipArchive(file,ZipArchiveMode.Read)){
                    Directory.CreateDirectory(stage);
                    int i=0;
                    foreach(var entry in archive.Entries){
                        string name=entry.FullName.Replace('/','\\');
                        if(name.Contains(":")||name.StartsWith("\\")||name.Split('\\').Any(x=>x=="."||x==".."))throw new IOException("Invalid archive member.");
                        string target=Path.GetFullPath(Path.Combine(stage,name));
                        if(!target.StartsWith(stage+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid archive path.");
                        if(entry.Name=="")continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        using(var source=entry.Open())using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write))source.CopyTo(output);
                        progress(++i*100/archive.Entries.Count);
                    }
                }
            }
            foreach(string name in new[]{"Alfred.exe","models/ggml-small-q5_1.bin","engine/sherpa/onnxruntime.dll","release-manifest.json"})
                if(!File.Exists(Path.Combine(stage,name)))throw new IOException("The application payload is incomplete.");
            Directory.Move(stage,path);
        }
    }
    static class Setup {
        [STAThread]static int Main(string[] args){
            if(args.Length==1&&args[0]=="--verify-payload"){
                string baseDir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification");
                try{Directory.CreateDirectory(baseDir);Payload.Extract(Path.Combine(baseDir,"Alfred"),delegate{});return 0;}
                catch(Exception ex){File.WriteAllText(Path.Combine(baseDir,"validation.txt"),ex.ToString());return 1;}
            }
            Application.EnableVisualStyles();
            var f=new Form{Text="Alfred  /  Windows x64",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(605,338),
                FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,BackColor=Color.FromArgb(24,24,23),ForeColor=Color.White,Font=new Font("Segoe UI",10)};
            var title=new Label{Text="Alfred   3.1.1",ForeColor=Color.FromArgb(237,199,133),Font=new Font("Segoe UI",19,FontStyle.Bold),Left=24,Top=18,Width=530,Height=46};
            var note=new Label{Text="Desktop setup   ·   Windows x64   ·   .NET Framework 4.8 and VC++ x64 required\n\nChoose a new local folder. Setup adds a desktop shortcut and a Control Panel entry for this user. Local chat and Bengali speech are optional downloads.",Left=26,Top=74,Width=552,Height=102};
            var path=new TextBox{Text=Path.Combine(Directory.Exists(@"F:\")?@"F:\":AppDomain.CurrentDomain.BaseDirectory,"Alfred-3.1.1"),Left=28,Top=187,Width=433};
            var pick=new Button{Text="Browse",Left=473,Top=184,Width=100,Height=32,BackColor=Color.FromArgb(44,44,42),FlatStyle=FlatStyle.Flat};
            pick.Click+=delegate{using(var s=new FolderBrowserDialog{Description="Choose the parent directory"})if(s.ShowDialog()==DialogResult.OK)path.Text=Path.Combine(s.SelectedPath,"Alfred-3.1.1");};
            var bar=new ProgressBar{Left=28,Top=237,Height=8,Width=545};
            var install=new Button{Text="Install Alfred",Left=403,Top=268,Width=170,Height=42,BackColor=title.ForeColor,ForeColor=f.BackColor,FlatStyle=FlatStyle.Flat};
            f.FormClosing+=delegate(object o,FormClosingEventArgs e){if(!install.Enabled)e.Cancel=true;};
            install.Click+=async delegate{
                string dest=path.Text.Trim();
                try{
                    dest=Path.GetFullPath(dest);
                    using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Alfred")){
                        if(key!=null&&File.Exists(Path.Combine((key.GetValue("InstallLocation") as string)??"","Alfred.exe")))
                            throw new IOException("Alfred is already installed. Exit from the tray and use Control Panel to uninstall first. You can keep your packages and personal data.");
                    }
                    install.Enabled=path.Enabled=pick.Enabled=false;
                    var progress=new Progress<int>(n=>bar.Value=n);
                    await Task.Run(()=>Payload.Extract(dest,((IProgress<int>)progress).Report));
                    var start=new System.Diagnostics.ProcessStartInfo(Path.Combine(dest,"Uninstall.exe"),"--register"){
                        UseShellExecute=false,WorkingDirectory=dest,CreateNoWindow=true};
                    using(var child=System.Diagnostics.Process.Start(start)){
                        await Task.Run(()=>child.WaitForExit());
                        if(child.ExitCode!=0)throw new IOException("Files installed in "+dest+". Windows registration was not completed.");
                    }
                    bar.Value=100;install.Enabled=true;
                    MessageBox.Show(f,"Installed in "+dest+"\n\nOpen Alfred on your desktop. Use Control Panel to uninstall or keep optional packages.","Alfred");
                    f.Close();
                }catch(Exception e){install.Enabled=path.Enabled=pick.Enabled=true;MessageBox.Show(f,e.Message,"Setup stopped");}
            };
            f.Controls.AddRange(new Control[]{title,note,path,pick,bar,install});Application.Run(f);return 0;
        }
    }
}
