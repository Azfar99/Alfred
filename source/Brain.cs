using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Alfred {
    sealed class LocalHost : IDisposable {
        readonly object gate=new object();
        Process process;
        string url,key;
        bool disposed;
        public bool Loaded {get{lock(gate)return process!=null&&!process.HasExited;}}
        public long SampleResident(){
            if(!Monitor.TryEnter(gate))return -1;
            try{return Loaded?CurrentMB:0;}catch(InvalidOperationException){return 0;}
            finally{Monitor.Exit(gate);}
        }
        public int Child {get{lock(gate)return process==null?0:process.Id;}}
        public long CurrentMB {get{lock(gate){if(process==null)return 0;process.Refresh();return process.WorkingSet64>>20;}}}
        public long CommittedMB {get{lock(gate){if(process==null)return 0;process.Refresh();return process.PrivateMemorySize64>>20;}}}
        // The caller marks the model idle only after the final HTTP read. Never
        // evict while generating, even if a long answer outlives this interval.
        public static bool Expired(double seconds,bool visible,bool pressure){
            return pressure||seconds>=(visible?20:5);
        }
        public bool OverBudget(){
            // A soft retirement point between turns. This never cuts off generation
            // and never forces Windows to page out a live working set.
            try{return CurrentMB>1024||CommittedMB>5632;}catch(InvalidOperationException){return true;}
        }
        public static bool Pressure(){
            try{return new Microsoft.VisualBasic.Devices.ComputerInfo().AvailablePhysicalMemory<2147483648UL;}
            catch{return false;}
        }
        public long PeakMB {get{lock(gate){try{if(process==null)return 0;process.Refresh();return process.PeakWorkingSet64>>20;}catch{return 0;}}}}
        public string Key {get{return key;}}
        public string Start(CancellationToken cancel,Action<string> state){
            lock(gate){
                if(disposed)throw new ObjectDisposedException("Model");
                if(process!=null&&!process.HasExited&&url!=null)return url;
                StopLocked();
                string exe=Path.Combine(Program.Root,"engine","chat","llama-server.exe");
                if(!File.Exists(exe)||!Assets.ModelReady)throw new FileNotFoundException("Open Models and install local chat first. Commands work offline.");
                foreach(int layers in new[]{99,0}){
                    cancel.ThrowIfCancellationRequested();
                    state(layers==0?"Starting local CPU fallback…":"Loading Qwen 3.5 · local…");
                    var listener=new TcpListener(IPAddress.Loopback,0);
                    listener.Start(); int port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
                    string origin="http://127.0.0.1:"+port;
                    key=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
                    var info=new ProcessStartInfo(exe,"-m \""+Assets.Model+"\" -a alfred --host 127.0.0.1 --port "+port+
                        " -c 8192 -np 1 -b 128 -ub 32 --cache-ram 0 --ctx-checkpoints 0 --threads-http 2 --poll 0 --poll-batch 0 -tb 4 -t 5 -ngl "+layers+
                        (layers==0?" --no-repack":" --load-mode none --no-repack")+" --reasoning off --no-webui --no-slots --no-warmup --no-mmproj"){
                        UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe),
                        RedirectStandardError=true,RedirectStandardOutput=true};
                    // Keep weights on the GPU and avoid a large host-visible allocation during upload.
                    if(layers>0){
                        info.EnvironmentVariables["GGML_VK_DISABLE_HOST_VISIBLE_VIDMEM"]="1";
                        info.EnvironmentVariables["GGML_VK_SUBALLOCATION_BLOCK_SIZE"]="67108864";
                    }
                    info.EnvironmentVariables["LLAMA_API_KEY"]=key;
                    info.EnvironmentVariables["LLAMA_CACHE"]=Program.Temp;
                    info.EnvironmentVariables["CUDA_CACHE_PATH"]=Program.Temp;
                    info.EnvironmentVariables["LOCALAPPDATA"]=Program.Temp;
                    info.EnvironmentVariables["APPDATA"]=Program.Temp;
                    info.EnvironmentVariables["XDG_CACHE_HOME"]=Program.Temp;
                    info.EnvironmentVariables["__GL_SHADER_DISK_CACHE_PATH"]=Program.Temp;
                    process=Process.Start(info);ChildLifetime.Track(process);
                    process.BeginErrorReadLine();process.BeginOutputReadLine();
                    try{
                        var sw=Stopwatch.StartNew();
                        while(!process.HasExited&&sw.Elapsed.TotalSeconds<100){
                            if(cancel.WaitHandle.WaitOne(75))cancel.ThrowIfCancellationRequested();
                            try{
                                var check=(HttpWebRequest)WebRequest.Create(origin+"/v1/models");
                                check.Timeout=1250;check.ReadWriteTimeout=1250;check.Proxy=null;check.AllowAutoRedirect=false;
                                check.Headers["Authorization"]="Bearer "+key;
                                using(var response=check.GetResponse())
                                using(var reader=new StreamReader(response.GetResponseStream()))
                                    if(reader.ReadToEnd().Contains("alfred")&&!process.HasExited){url=origin+"/v1/chat/completions";return url;}
                            }catch(WebException ex){if(ex.Response!=null)ex.Response.Close();}
                        }
                    }finally{if(url==null)StopLocked();}
                }
                throw new IOException("Chat engine could not start. Check model integrity, free RAM and Vulkan support.");
            }
        }
        void StopLocked(){
            url=null;
            if(process==null)return;
            try{if(!process.HasExited){process.Kill();process.WaitForExit(2000);}}catch(InvalidOperationException){}
            finally{process.Dispose();process=null;}
        }
        public void Unload(){
            Process old;
            lock(gate){old=process;process=null;url=null;}
            if(old!=null)ThreadPool.QueueUserWorkItem(delegate{
                using(old)try{if(!old.HasExited){old.Kill();old.WaitForExit(2000);}}catch(InvalidOperationException){}
            });
        }
        public void Dispose(){lock(gate){disposed=true;StopLocked();}}
    }

    sealed class Turn {
        public string role,content;
        public Turn(string role,string content){this.role=role;this.content=content;}
    }

    sealed class Brain : IDisposable {
        readonly RetryWindow retry=new RetryWindow();
        public readonly LocalHost Host=new LocalHost();
        public long FirstMs,TotalMs;
        public string Provider="";
        public static string ReadStream(TextReader reader,Action<string> delta,CancellationToken token){
            string line;var answer=new StringBuilder();bool complete=false;
            while((line=reader.ReadLine())!=null){
                token.ThrowIfCancellationRequested();
                if(line.Length>65536)throw new InvalidDataException("Oversized response.");
                if(!line.StartsWith("data:"))continue;
                string data=line.Substring(5).Trim();
                if(data=="[DONE]"){complete=true;break;}
                var root=Profile.Json().Deserialize<Dictionary<string,object>>(data);
                if(!root.ContainsKey("choices"))throw new InvalidDataException("Unexpected model response.");
                var choices=(System.Collections.ArrayList)root["choices"];
                if(choices.Count==0)continue;
                var choice=(Dictionary<string,object>)choices[0];
                if(choice.ContainsKey("finish_reason")&&Object.Equals(choice["finish_reason"],"length"))throw new InvalidDataException("Reply reached the token limit. Ask a shorter follow-up.");
                if(!choice.ContainsKey("delta"))continue;
                var part=choice["delta"] as Dictionary<string,object>;
                if(part==null||!part.ContainsKey("content"))continue;
                string piece=part["content"] as string;
                if(String.IsNullOrEmpty(piece))continue;
                if(answer.Length+piece.Length>16000)throw new InvalidDataException("Reply limit reached.");
                answer.Append(piece);delta(piece);
            }
            token.ThrowIfCancellationRequested();
            if(!complete||String.IsNullOrWhiteSpace(answer.ToString()))throw new IOException("Model stream ended before a complete answer.");
            return answer.ToString();
        }
        public string Answer(Preferences p,Turn[] history,string memories,string question,Action<string> state,Action<string> delta,CancellationToken token){
            var sw=Stopwatch.StartNew();FirstMs=-1;Provider=p.Model;
            try{
                token.ThrowIfCancellationRequested();ProviderAccess.Validate(p);retry.Before(p.Model,DateTime.UtcNow);
                string url,key,model;
                if(p.Model=="OpenAI"){
                    if(String.IsNullOrWhiteSpace(p.CloudKey))throw new InvalidOperationException("No API key in Models.");
                    url="https://api.openai.com/v1/chat/completions";key=p.CloudKey;model=p.CloudModel;
                    history=new Turn[0];memories="";
                }else if(p.Model=="Ollama"){
                    history=new Turn[0];memories="";url="http://127.0.0.1:11434/v1/chat/completions";key="";model=p.OllamaModel;
                }else{
                    url=Host.Start(token,state);key=Host.Key;model="alfred";
                }
                var body=ConversationRequest.Build(p,model,history,memories,question);
                var req=(HttpWebRequest)WebRequest.Create(url);
                req.Method="POST";req.Proxy=null;req.AllowAutoRedirect=false;req.Timeout=90000;req.ReadWriteTimeout=60000;
                req.ContentType="application/json";req.Accept="text/event-stream";req.KeepAlive=false;
                if(key.Length>0)req.Headers["Authorization"]="Bearer "+key;
                byte[] bytes=body.Bytes();req.ContentLength=bytes.Length;
                state("Thinking · "+Provider);
                using(token.Register(req.Abort)){
                    using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);
                    using(var response=(HttpWebResponse)req.GetResponse()){
                        if(response.StatusCode!=HttpStatusCode.OK)throw new IOException("Provider refused the request.");
                        using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)){
                            string result=ReadStream(reader,delegate(string s){
                                if(FirstMs<0){FirstMs=sw.ElapsedMilliseconds;state("Answering · "+Provider);}
                                delta(s);
                            },token);
                            retry.Clear(Provider);return result;
                        }
                    }
                }
            }catch(WebException e){
                var res=e.Response as HttpWebResponse;
                if(token.IsCancellationRequested){if(res!=null)res.Close();token.ThrowIfCancellationRequested();}
                if(res==null||(int)res.StatusCode>=500||(int)res.StatusCode==429)retry.Failed(Provider,DateTime.UtcNow);
                string why=res==null?e.Status.ToString():((int)res.StatusCode).ToString();
                if(res!=null)res.Close();
                throw new IOException("No complete reply from "+Provider+" ("+why+"). Check Models. No automatic cloud retry.");
            }finally{TotalMs=sw.ElapsedMilliseconds;}
        }
        public void Dispose(){Host.Dispose();}
    }
}
