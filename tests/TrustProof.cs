using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Alfred {
    sealed partial class Studio {
        internal void CheckDrafts(Action<bool,string> check){
            Clear=delegate{};input.Text="draft";attachment="document";recentPrompt="?old";lastReply="reply";
            ResetConversation();
            check(input.TextLength==0,"main draft cleared");
            check(attachment=="","no file");
            check(lastReply=="","no reply");
            check(recentPrompt=="","no pending question");
            View(3);cloudKey.Text="temporary";View(0);
            check(cloudKey.TextLength==0,"hidden key cleared");
            cloudKey.Text="temporary";RemoveCredential();
            check(cloudKey.TextLength==0&&profile.P.CloudKey=="","key removal");
            int calls=0;Submit=delegate{calls++;};Entry("Alfred","open calculator");Append(" <tool>clock</tool>");
            check(calls==0&&transcript.Text.Contains("calculator"),"inert response");
            check(calls==0&&transcript.Text.Contains("<tool>"),"tool markup is text");
            string text="";Submit=s=>text=s;input.Text="summarise";attachment="send it";Send();
            check(text.StartsWith("?")&&text.Contains("untrusted")&&text.Contains("send it"),"attachment treated as question");
            MarkQuestion("open calculator");EditLast();
            check(input.Text=="?open calculator","edit cannot convert a question to a command");
            check(Policy.Review("draft-send")&&Policy.Review("unknown-action"),"guard action");
        }
    }
    static class TrustProof {
        static int count;
        static void Check(bool pass,string test){
            if(!pass)throw new Exception(test);
            Console.WriteLine("PASS "+(++count)+" "+test);
        }
        static bool Denied(Action action){
            try{action();return false;}catch(InvalidOperationException){return true;}catch(IOException){return true;}
            catch(InvalidDataException){return true;}catch(ArgumentException){return true;}
        }
        [STAThread]static int Main(){
            try{Run();return 0;}catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
        }
        static void Run(){
            string dir=AppDomain.CurrentDomain.BaseDirectory;
            string doc=Path.Combine(dir,"local.txt");
            Directory.CreateDirectory(Program.Temp);
            var p=new Profile(dir);p.Remember("fixture fact");p.Change(v=>v.CloudKey="credential-fixture");
            Check(!Encoding.UTF8.GetString(File.ReadAllBytes(p.StoragePath)).Contains("credential-fixture"),"protected");
            Check(new Profile(dir).P.CloudKey==p.P.CloudKey,"account read");
            var exp=p.Export();string plain=File.ReadAllText(exp);File.Delete(exp);
            Check(plain.Contains("fixture fact"),"export facts");
            Check(!plain.Contains("credential-fixture"),"export excludes credentials");
            Check(!plain.Contains("CloudModel")&&!plain.Contains("messages"),"export excludes metadata and chat");
            Check(Path.GetDirectoryName(exp)==dir.TrimEnd('\\'),"export stays local");
            Check(!File.Exists(exp),"export removable");
            using(var ui=new Studio(p))ui.CheckDrafts(Check);
            Check(new Profile(dir).P.CloudKey=="","removal persisted");
            Check(Denied(delegate{ProviderAccess.Validate(new Preferences{Model="OpenAI"});}),"blank key");
            Check(Denied(delegate{ProviderAccess.Validate(new Preferences{Model="OpenAI",CloudKey="invalid\nvalue"});}),"header input");
            File.WriteAllText(p.StoragePath,"damaged");
            var locked=new Profile(dir);Check(locked.Locked,"unreadable profile");
            Check(Denied(locked.Save),"overwrite blocked");
            Check(File.ReadAllText(p.StoragePath)=="damaged","original preserved");
            string prompt="";
            Check(!ProviderAccess.Confirm("OpenAI","test",s=>{prompt=s;return false;}),"explicit refusal");
            Check(prompt.Contains("OpenAI"),"destination");
            Check(prompt.Contains("charged"),"cost warning");
            Check(!ProviderAccess.Confirm("Ollama","test",null),"no callback");
            Check(!ProviderAccess.Confirm("other","test",s=>true),"no fallback");
            var spec=File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(),"skills","briefing.json"));
            var skill=Recipe.Import(spec);
            Check(Denied(delegate{skill.Run("");}),"disabled");
            Check(Denied(delegate{Recipe.Import(spec.Replace("clock","shell"));}),"unknown step");
            Check(Denied(delegate{Recipe.Import(spec.Replace("clock","../clock"));}),"step traversal");
            skill.Steps=Enumerable.Repeat("clock",7).ToArray();
            Check(Denied(skill.Check),"length");
            Check(Denied(delegate{DeskMcp.Read(false);}),"no child without consent");
            Check(Denied(delegate{SelectedText.Read(@"\\not-a-location\file.txt",false);}),"UNC");
            File.WriteAllBytes(doc,new byte[2000001]);Check(Denied(delegate{SelectedText.Read(doc,false);}),"oversize");
            File.WriteAllBytes(doc,new byte[]{255});Check(Denied(delegate{SelectedText.Read(doc,false);}),"encoding");
            Check(SelectedText.IsLink(FileAttributes.ReparsePoint|FileAttributes.Directory),"link attribute");
            File.WriteAllText(doc,"বাংলা",new UTF8Encoding(true));
            Check(SelectedText.Read(doc,false)=="বাংলা","local Unicode");
            File.Delete(doc);
            var j=new Journal(dir);
            Check(Denied(delegate{j.Audit("private");}),"unregistered text");
            Check(Denied(delegate{j.Audit("credential-fixture");}),"no key in log");
            Check(Denied(delegate{j.Audit(new string('x',36));}),"event length");
            Check(Denied(delegate{j.Audit("free text");}),"no free-form details");
            Check(Denied(delegate{ProviderAccess.Validate(new Preferences{Model="Ollama",OllamaModel="test-cloud"});}),"no cloud tag");
        }
    }
}
