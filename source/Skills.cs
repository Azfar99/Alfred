using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Alfred {
    // Declarative, finite workflows. No evaluation, filesystem, network or shell steps.
    sealed class Recipe {
        public string Id, Name, Description, Author, License;
        public int Version;
        public string[] Steps;
        public bool Enabled;
        public static readonly string[] Allowed={"clock","date","ram","storage","calculate","word-count"};
        public void Check(){
            if(!Regex.IsMatch(Id??"","\\A[a-z][a-z0-9-]{1,29}\\z")||Version<1||Steps==null||Steps.Length<1||Steps.Length>6||
                Steps.Any(x=>!Allowed.Contains(x))||new[]{Name,Description,Author,License}.Any(x=>String.IsNullOrWhiteSpace(x)||x.Length>120||x.Any(Char.IsControl)))
                throw new InvalidDataException("Invalid skill metadata or operation. Only approved built-in steps can run.");
        }
        public static Recipe Import(string json){
            if(String.IsNullOrWhiteSpace(json)||json.Length>8192)throw new InvalidDataException("Invalid skill length.");
            var fields=Profile.Json().Deserialize<Dictionary<string,object>>(json);
            if(fields==null||fields.Count!=7||fields.Keys.Any(k=>!new[]{"Id","Name","Version","Description","Author","License","Steps"}.Contains(k)))throw new InvalidDataException("Unexpected skill fields.");
            var item=Profile.Json().Deserialize<Recipe>(json);
            item.Check(); item.Enabled=false; return item;
        }
        public string Run(string input){
            Check();
            if(!Enabled)throw new InvalidOperationException("Skill disabled.");
            if(input==null||input.Length>256)throw new InvalidDataException("Skill input too long.");
            var report=new List<string>();
            foreach(string op in Steps){
                string result;
                switch(op){
                    case "clock":result=DateTime.Now.ToString("T");break;
                    case "date":result=DateTime.Now.ToString("D");break;
                    case "ram":result=Helpers.MemoryInfo();break;
                    case "storage":result=Helpers.DiskInfo();break;
                    case "calculate":result=SmallCalculation.Evaluate(input).ToString("0.##########");break;
                    case "word-count":result=Regex.Matches(input,@"\S+").Count.ToString();break;
                    default:throw new InvalidDataException();
                }
                report.Add((report.Count+1)+". "+op+"   "+result);
            }
            return String.Join(Environment.NewLine,report);
        }
        public override string ToString(){return (Enabled?"On    ":"Off    ")+"/"+Id+"    ·    v"+Version+"    "+Name;}
    }

    static class Policy {
        public static bool Review(string kind){
            return !new[]{"time","date","drive","memory-info","disk-info","calculate","timer-remaining","help","input-help","unknown","pause","cancel-power","dictation-stop","dictation-edit-unknown","shutdown","restart"}.Contains(kind);
        }
        public static bool Dialogue(string text){
            if(Commands.Arithmetic(text)||Daily.Parse(text)!=null)return false;
            if(Daily.Writing(text))return true;
            if(Regex.IsMatch(text.Trim(),@"^(?:how (?:much time|long) (?:is )?left (?:on|for) (?:my |the )?timer|how much (?:free ram|disk space))",RegexOptions.IgnoreCase))return false;
            return Regex.IsMatch(text.Trim(),@"^(?:ask |explain |why |how |what (?:is|are) (?!the time|the date)|tell me about |describe |write (?:a |an )|কেন |কীভাবে |কিভাবে |বুঝিয়ে বলো |প্রশ্ন[: ])",RegexOptions.IgnoreCase);
        }
    }

    // One capability, one child, no arbitrary server paths or external listeners.
    static class DeskMcp {
        const string Protocol="2025-11-25";
        public static void Serve(){
            var input=new StreamReader(Console.OpenStandardInput(),Encoding.UTF8);var output=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true};
            bool init=false,ready=false;
            for(int count=0;count<8;count++){
                string line=input.ReadLine();
                if(line==null||line.Length>8192)return;
                var json=Profile.Json();
                var msg=json.Deserialize<Dictionary<string,object>>(line);
                if(!msg.ContainsKey("jsonrpc")||!Object.Equals(msg["jsonrpc"],"2.0")||!msg.ContainsKey("method"))return;
                string method=msg["method"] as string;
                if(method=="notifications/initialized"&&init){ready=true;continue;}
                if(!msg.ContainsKey("id"))continue;
                object result=null;
                if(method=="initialize"&&!init){
                    init=true;result=new{protocolVersion=Protocol,capabilities=new{tools=new{listChanged=false}},serverInfo=new{name="alfred-desk",version="1.0"}};
                }else if(ready&&method=="tools/list"){
                    result=new{tools=new[]{new{name="desk_status",description="Return memory and app drive capacity",inputSchema=new{type="object",properties=new{},additionalProperties=false}}}};
                }else if(ready&&method=="tools/call"&&msg.ContainsKey("params")){
                    var p=msg["params"] as Dictionary<string,object>;
                    if(p!=null&&p.ContainsKey("name")&&Object.Equals(p["name"],"desk_status")&&p.ContainsKey("arguments")&&p["arguments"] is Dictionary<string,object>&&((Dictionary<string,object>)p["arguments"]).Count==0)
                        result=new{content=new[]{new{type="text",text=Helpers.MemoryInfo()+"\n"+Helpers.DiskInfo()}},isError=false};
                }
                object answer=result==null?(object)new{jsonrpc="2.0",id=msg["id"],error=new{code=-32601,message="Tool or method unavailable"}}:
                    new{jsonrpc="2.0",id=msg["id"],result=result};
                output.WriteLine(json.Serialize(answer));
            }
        }
        static Dictionary<string,object> Exchange(Process proc,int id,string method,object body){
            proc.StandardInput.WriteLine(Profile.Json().Serialize(new{jsonrpc="2.0",id=id,method=method,@params=body}));
            proc.StandardInput.Flush();
            var read=proc.StandardOutput.ReadLineAsync();
            if(!read.Wait(5000)||read.Result==null||read.Result.Length>16384)throw new IOException("MCP timed out.");
            var msg=Profile.Json().Deserialize<Dictionary<string,object>>(read.Result);
            if(!Object.Equals(msg["id"],id)||!Object.Equals(msg["jsonrpc"],"2.0")||!msg.ContainsKey("result"))throw new IOException("MCP request refused.");
            return (Dictionary<string,object>)msg["result"];
        }
        public static string Read(bool enabled){
            if(!enabled)throw new InvalidOperationException("Integration disabled.");
            var start=new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,"--mcp-stdio"){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=new UTF8Encoding(false)};
            using(var p=Process.Start(start)){
                try{
                    var hello=Exchange(p,1,"initialize",new{protocolVersion=Protocol,capabilities=new{},clientInfo=new{name="alfred",version="3.0"}});
                    if((string)hello["protocolVersion"]!=Protocol||(string)((Dictionary<string,object>)hello["serverInfo"])["name"]!="alfred-desk")throw new IOException("Unrecognized server.");
                    p.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}");
                    var tools=(System.Collections.ArrayList)Exchange(p,2,"tools/list",new{})["tools"];
                    if(tools.Count!=1||(string)((Dictionary<string,object>)tools[0])["name"]!="desk_status")throw new IOException("Unexpected registry.");
                    var result=Exchange(p,3,"tools/call",new{name="desk_status",arguments=new{}});
                    var content=(System.Collections.ArrayList)result["content"];
                    return (string)((Dictionary<string,object>)content[0])["text"];
                }finally{p.StandardInput.Close();if(!p.WaitForExit(800))p.Kill();}
            }
        }
    }
}
