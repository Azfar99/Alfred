using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Alfred {
    static class SelectedText {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern uint GetFinalPathNameByHandle(SafeFileHandle file,StringBuilder result,uint size,uint flags);
        internal static bool IsLink(FileAttributes flags){return (flags&FileAttributes.ReparsePoint)!=0;}
        internal static string Read(string path,bool recipe){
            if(String.IsNullOrWhiteSpace(path)||path.Length<4||path[1]!=':'||path[2]!='\\'||path.IndexOf(':',2)>=0)
                throw new IOException("Choose a local file by its full path.");
            var f=new FileInfo(path);
            var drive=new DriveInfo(Path.GetPathRoot(f.FullName));
            if(drive.DriveType!=DriveType.Fixed&&drive.DriveType!=DriveType.Removable)
                throw new IOException("Use a local drive for imports.");
            string ext=f.Extension.ToLowerInvariant();
            if(recipe?ext!=".json":!new[]{".txt",".csv",".md"}.Contains(ext))
                throw new IOException(recipe?"Choose a JSON recipe.":"Choose a UTF-8 text, CSV or Markdown file.");
            for(var d=f.Directory;d!=null;d=d.Parent)if(IsLink(d.Attributes))throw new IOException("Select the original folder outside shortcuts or linked directories.");
            if(IsLink(f.Attributes))throw new IOException("Select an ordinary file.");
            using(var input=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.Read)){
                var final=new StringBuilder(32768);
                uint n=GetFinalPathNameByHandle(input.SafeFileHandle,final,(uint)final.Capacity,0);
                if(n==0||n>=final.Capacity||!String.Equals(final.ToString(),@"\\?\"+f.FullName,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Windows could not confirm the selected local path.");
                long size=input.Length;
                if(size<1||size>(recipe?8192:2000000))throw new IOException("Choose a nonempty file within the import limit.");
                byte[] buffer=new byte[(int)size];int at=0;
                while(at<buffer.Length){
                    int read=input.Read(buffer,at,buffer.Length-at);
                    if(read==0)throw new EndOfStreamException();
                    at+=read;
                }
                string value=new UTF8Encoding(false,true).GetString(buffer).TrimStart('\uFEFF');
                if(value.IndexOf('\0')>=0||String.IsNullOrWhiteSpace(value))throw new IOException("Select readable UTF-8 text.");
                return value;
            }
        }
    }

    static class ProviderAccess {
        public static bool Confirm(string name,string prompt,Func<string,bool> ask){
            if(name=="Local")return true;
            if(ask==null)return false;
            if(name=="OpenAI")return ask("Send only this message to OpenAI? Your API account may be charged.\n\n"+prompt);
            if(name=="Ollama")return ask("Send this message to Ollama on this PC? Check that its selected model runs locally. No history or memories are included.\n\n"+prompt);
            return false;
        }
        public static void Validate(Preferences p){
            if(p.Model=="Local")return;
            if(p.Model!="OpenAI"&&p.Model!="Ollama")throw new InvalidOperationException("Choose a supported provider in Models.");
            string id=p.Model=="OpenAI"?p.CloudModel:p.OllamaModel;
            if(String.IsNullOrWhiteSpace(id)||id.Length>100||id.Any(Char.IsControl))
                throw new InvalidOperationException("Choose a valid model ID in Models.");
            if(p.Model=="Ollama"&&id.IndexOf("cloud",StringComparison.OrdinalIgnoreCase)>=0)
                throw new InvalidOperationException("Choose a local Ollama model.");
            if(p.Model=="OpenAI"&&(String.IsNullOrWhiteSpace(p.CloudKey)||p.CloudKey.Length>512||p.CloudKey.Any(x=>x<33||x>126)))
                throw new InvalidOperationException("Enter a valid API key in Models.");
        }
    }
}
