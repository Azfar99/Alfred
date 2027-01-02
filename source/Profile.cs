using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Alfred {
    sealed class Fact {
        public string Project, Text, When;
        public override string ToString(){return Project+"    ·    "+Text;}
    }

    sealed class Preferences {
        public int Version=1, Rate=0, Zoom=11, Sensitivity=1;
        public int OrbSize=116,Opacity=94;
        public bool Daylight=false,Compact=false;
        public bool HideOrb=false,Pin=false,ReduceMotion=false,Snap=true,ExitOnClose=false,Bengali=false,FirstRun=true;
        public bool ReleaseAlways=false, Deep=true, Speak=true, UseMemory=true, Wake=false, Follow=false, Mcp=false;
        public string Project="Personal", Style="Concise", Model="Local", Voice="", Output="", WakePhrase="";
        public string Vocabulary="";
        public string CloudKey="", CloudModel="gpt-4.1-mini", OllamaModel="qwen3:4b";
        public List<Fact> Facts=new List<Fact>();
        public List<Recipe> Skills=new List<Recipe>();
    }

    sealed class Profile {
        static readonly byte[] Purpose=Encoding.UTF8.GetBytes("Alfred profile v1");
        readonly string path;
        public string StoragePath {get{return path;}}
        public Preferences P=new Preferences();
        public bool Locked {get;private set;}
        public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=524288,RecursionLimit=16};}
        public Profile(string folder){
            path=Path.Combine(folder,"profile.v1");
            if(!File.Exists(path)) return;
            try{
                if(new FileInfo(path).Length>1000000) throw new InvalidDataException();
                byte[] plain=ProtectedData.Unprotect(File.ReadAllBytes(path),Purpose,DataProtectionScope.CurrentUser);
                var v=Json().Deserialize<Preferences>(Encoding.UTF8.GetString(plain));
                if(v==null||v.Version!=1||v.Facts==null||v.Skills==null||v.Project==null||v.Facts.Any(f=>f==null||f.Text==null||f.Project==null)) throw new InvalidDataException();
                foreach(var recipe in v.Skills)recipe.Check();
                if(v.OrbSize<72||v.OrbSize>180||v.Opacity<40||v.Opacity>100||v.Zoom<10||v.Zoom>16||Math.Abs(v.Rate)>5||v.Sensitivity<0||v.Sensitivity>2) throw new InvalidDataException();
                Vocabulary.Apply("",v.Vocabulary);P=v;
            }catch{Locked=true;}
        }
        public void Save(){
            if(Locked) throw new IOException("Profile cannot be read. Original file preserved. Restore it before saving.");
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                byte[] plain=Encoding.UTF8.GetBytes(Json().Serialize(P));
                if(plain.Length>940000) throw new IOException("Profile full. Export and remove unused entries.");
                File.WriteAllBytes(tmp,ProtectedData.Protect(plain,Purpose,DataProtectionScope.CurrentUser));
                if(File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
            }finally{if(File.Exists(tmp)) File.Delete(tmp);}
        }
        public void Change(Action<Preferences> action){
            string before=Json().Serialize(P);
            try{action(P);Save();}
            catch{P=Json().Deserialize<Preferences>(before);throw;}
        }
        public static void ValidateFact(string text){
            if(text.Length==0||text.Length>512)throw new InvalidOperationException("Use 1–512 characters.");
            if(Regex.IsMatch(text,@"(?i)(password|api[_ -]?key|access.token|secret|পাসওয়ার্ড)\s*[:=]|\bsk-[a-z0-9_-]{12,}"))throw new InvalidOperationException("Keep credentials out of memory.");
        }
        public void Remember(string text){
            text=text.Trim();
            if(P.Facts.Count>=300)throw new InvalidOperationException("Memory limit reached.");
            ValidateFact(text);
            if(P.Facts.Any(f=>f.Project==P.Project&&f.Text==text))return;
            Change(p=>p.Facts.Add(new Fact{Project=p.Project,Text=text,When=DateTime.UtcNow.ToString("o")}));
        }
        public string Relevant(string question){
            if(!P.UseMemory)return "";
            var words=Regex.Split(question.ToLowerInvariant(),@"[^\p{L}\p{M}\p{N}]+").Where(x=>x.Length>1).Distinct().Take(60).ToList();
            return String.Join("\n",P.Facts.Where(f=>f.Project==P.Project).Reverse()
                .Where(f=>words.Any(w=>f.Text.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0))
                .OrderByDescending(f=>words.Count(w=>f.Text.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0))
                .Take(4).Select(f=>f.Text));
        }
        public string Export(){
            string name=Path.Combine(Path.GetDirectoryName(path),"memory-"+Guid.NewGuid().ToString("N")+".json");
            File.WriteAllText(name,Json().Serialize(P.Facts),Encoding.UTF8);
            return name;
        }
    }
}
