using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Net;
using System.Threading;
namespace Alfred {
    static class Assets {
        public static readonly string Model=Path.Combine(Program.Root,"models","Qwen3.5-4B-Q4_K_M.gguf");
        public static bool ModelReady {get{return File.Exists(Path.Combine(Program.Root,"engine","chat","llama-server.exe"))&&File.Exists(Model)&&new FileInfo(Model).Length==2740937888L;}}
        const string WeightUrl="https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/e87f176479d0855a907a41277aca2f8ee7a09523/Qwen3.5-4B-Q4_K_M.gguf";
        const string LlamaUrl="https://github.com/ggml-org/llama.cpp/releases/download/b13880/llama-b13880-bin-win-vulkan-x64.zip";
        const string VoiceUrl="https://huggingface.co/rhasspy/piper-voices/resolve/8d2c956a41f53fda9e69322732b123196795ab29/bn/bn_BD/google/medium/bn_BD-google-medium.onnx";
        const string ASR="https://media.githubusercontent.com/media/Azfar99/Alfred/8e846eb6b5a70314787f8637c018308afdd5e14d/models/ggml-bengali-q5_1.bin";
        const string Piper="https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_windows_amd64.zip";
        public static void Probe(){
            string report=Path.Combine(Program.Root,"build","sources.txt");File.WriteAllText(report,"");
            foreach(string uri in new[]{WeightUrl,LlamaUrl,Piper,VoiceUrl,VoiceUrl+".json",ASR}){
                var req=(HttpWebRequest)WebRequest.Create(uri);
                req.Timeout=20000;req.ReadWriteTimeout=20000;req.AddRange(0,3);req.UserAgent="Alfred/3";req.KeepAlive=false;
                using(var response=(HttpWebResponse)req.GetResponse()){
                    if(response.ResponseUri.Scheme!="https"||response.GetResponseStream().ReadByte()<0)throw new IOException();
                    File.AppendAllText(report,new Uri(uri).Host+" "+(int)response.StatusCode+Environment.NewLine);
                }
            }
        }
        public static string Hash(string path){
            using(var h=SHA256.Create())using(var f=File.OpenRead(path))
                return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
        }
        static HttpWebResponse OpenDownload(HttpWebRequest request,string part,long offset){
            try{return (HttpWebResponse)request.GetResponse();}
            catch(WebException e){
                using(var response=e.Response as HttpWebResponse){
                    if(offset<=0||response==null||response.StatusCode!=HttpStatusCode.RequestedRangeNotSatisfiable)throw;
                }
                File.Delete(part);
                throw new IOException("Saved fragment is invalid. Retry to download from the beginning.");
            }
        }
        static void Fetch(string url,string expected,string target,bool archive,Action<string> state,CancellationToken token){
            token.ThrowIfCancellationRequested();
            string name=Path.GetFileName(target);
            if(File.Exists(target)&&Hash(target)==expected)return;
            if(archive&&Directory.Exists(target)){
                if(!File.Exists(Path.Combine(target,name=="chat"?"llama-server.exe":@"piper\piper.exe")))throw new IOException("Incomplete runtime directory. Move it aside to repair.");
                return;
            }
            if(File.Exists(target))throw new IOException("Unexpected existing file. Move it aside first: "+name);
            string part=Path.Combine(Program.Temp,name+".part");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            long offset=File.Exists(part)?new FileInfo(part).Length:0;
            if(offset>0&&Hash(part)==expected){offset=-1;}
            if(offset>=0){
                var req=(HttpWebRequest)WebRequest.Create(url);
                req.Timeout=90000;req.ReadWriteTimeout=90000;req.UserAgent="Alfred/3";req.KeepAlive=false;
                if(offset>0)req.AddRange(offset);
                using(token.Register(req.Abort))
                using(var response=OpenDownload(req,part,offset)){
                    if(response.ResponseUri.Scheme!="https")throw new IOException("Insecure download.");
                    if(response.StatusCode==HttpStatusCode.PartialContent){
                        string range=response.Headers[HttpResponseHeader.ContentRange]??"";
                        if(!range.StartsWith("bytes "+offset.ToString(System.Globalization.CultureInfo.InvariantCulture)+"-",StringComparison.OrdinalIgnoreCase))
                            throw new IOException("Unexpected server offset. Saved partial download preserved.");
                    }else if(response.StatusCode==HttpStatusCode.OK)offset=0;
                    else throw new IOException("Unexpected server response.");
                    using(var file=new FileStream(part,offset>0?FileMode.Append:FileMode.Create,FileAccess.Write))
                    using(var input=response.GetResponseStream()){
                        var buffer=new byte[1024*128];int n;
                        long prev=-1;
                        while((n=input.Read(buffer,0,buffer.Length))!=0){
                            token.ThrowIfCancellationRequested();
                            file.Write(buffer,0,n);
                            if(file.Length>3000000000L)throw new IOException("Unexpected download size.");
                            long mb=file.Length>>20;
                            if(mb!=prev){state(name+" · "+mb+" MB");prev=mb;}
                        }
                    }
                }
            }
            state("Checking SHA-256 · "+name);
            if(Hash(part)!=expected){File.Delete(part);throw new IOException("Download hash mismatch. File rejected.");}
            token.ThrowIfCancellationRequested();
            if(!archive){File.Move(part,target);return;}
            string stage=Path.Combine(Program.Temp,Guid.NewGuid().ToString("N"));
            ZipFile.ExtractToDirectory(part,stage);
            token.ThrowIfCancellationRequested();
            if(!File.Exists(Path.Combine(stage,name=="chat"?"llama-server.exe":@"piper\piper.exe")))
                throw new IOException("Runtime executable missing from the verified archive.");
            Directory.Move(stage,target); File.Delete(part);
        }
        public static void Install(int mode,Action<string> state,CancellationToken token){
            if(mode==2){
                Fetch(ASR,
                      "a5a806b5832c18d0763d897ba01b1c3679910876417b4f7f2e3818d8eed85bde",Path.Combine(Program.Root,"models","ggml-bengali-q5_1.bin"),false,state,token);
            }else if(mode==1){
                string dir=Path.Combine(Program.Root,"engine","voice");
                Fetch(Piper,"f3c58906402b24f3a96d92145f58acba6d86c9b5db896d207f78dc80811efcea",dir,true,state,token);
                Fetch(VoiceUrl+".json","d33f871f293f8351498884ee61b23eba39daf92e760e997d7532d819258788fb",Path.Combine(dir,"bn.onnx.json"),false,state,token);
                Fetch(VoiceUrl,"825dd8c2315957e0287a14b9744eca1852a688bc369ae33cf8d005b28d9e4ab1",Path.Combine(dir,"bn.onnx"),false,state,token);
            }
            else{
                Fetch(LlamaUrl,"7cdfd16bd222b31295d97ef27154d55a0604b097fa6231e773dd00152900b95a",Path.Combine(Program.Root,"engine","chat"),true,state,token);
                Fetch(WeightUrl,"00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4",Model,false,state,token);
            }
        }
    }
}
