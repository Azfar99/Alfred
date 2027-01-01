using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Collections.Generic;
namespace Alfred {
    static class BackendProof {
        static int count;
        static void Check(bool ok,string test){if(!ok)throw new Exception(test);Console.WriteLine("PASS "+(++count)+" "+test);}
        static bool Reject(Action act){
            try{act();return false;}
            catch(IOException){return true;}catch(InvalidDataException){return true;}
            catch(InvalidOperationException){return true;}catch(ArgumentException){return true;}
            catch(OperationCanceledException){return true;}
        }
        static string Body(Preferences p,Turn[] items,string ask){
            return Encoding.UTF8.GetString(ConversationRequest.Build(p,"test",items,"local facts",ask).Bytes());
        }
        static int Main(){
            try{
                var p=new Preferences();
                var q=new Turn("user","আগের কথা");var a=new Turn("assistant","previous answer");
                var pair=new[]{q,a};
                Check(Reject(()=>Body(p,new[]{a,q},"text")),"invalid role");
                Check(Reject(()=>Body(p,new[]{q,null},"text")),"null");
                Check(Reject(()=>Body(p,pair,new string('z',3501))),"question length");
                Check(Reject(()=>Body(p,new[]{q},"text")),"partial");
                string local=Body(p,pair,"ঢাকা");
                Check(local.Contains("local facts")&&local.Contains("আগের কথা")&&local.Contains("ঢাকা"),"local unicode");
                Check(local.Contains("enable_thinking")&&local.Contains("max_tokens"),"local schema");
                var hosted=new Preferences{Model="OpenAI",CloudKey="test-only"};
                string remote=Body(hosted,pair,"test");
                Check(!remote.Contains("আগের কথা")&&!remote.Contains("local facts"),"hosted context isolation");
                Check(!remote.Contains("test-only")&&!remote.Contains("chat_template_kwargs"),"hosted payload");
                Check(remote.Contains("max_completion_tokens")&&!remote.Contains("max_tokens"),"hosted budget");
                Check(!Body(new Preferences{Model="Ollama"},pair,"test").Contains("previous answer"),"ollama isolation");
                Check(Reject(()=>Body(new Preferences{Model="Other"},pair,"text")),"unknown provider");
                Check(Reject(()=>Body(new Preferences{Model="OpenAI"},pair,"text")),"missing token");
                var history=Enumerable.Range(0,12).SelectMany(i=>new[]{new Turn("user","q"+i),a}).ToArray();
                var list=ConversationRequest.Build(p,"test",history,"","ask").messages;
                Check(list.Count==18&&list[1].content=="q4"&&list[15].content=="q11","pair retention");
                var big=new[]{new Turn("user",new string('a',5200)),a,q,a};
                Check(ConversationRequest.Build(p,"test",big,"","ask").messages.Count==4,"character budget");
                Check(ConversationRequest.Build(p,"test",pair,new string('x',4000),"ask").messages[1].content.Length<2200,"fact budget");
                string data="data: {\"choices\":[{\"delta\":{\"content\":\"বাংলা\"}}]}\n";
                string done="data: [DONE]\n";var buffer=new StringBuilder();
                string reply=Brain.ReadStream(new StringReader(":keep-alive\n"+data+data+done),s=>buffer.Append(s),CancellationToken.None);
                Check(reply=="বাংলাবাংলা"&&reply==buffer.ToString(),"ordered frames and comment");
                Check(Reject(()=>Brain.ReadStream(new StringReader(data),s=>{},CancellationToken.None)),"truncation");
                Check(Reject(()=>Brain.ReadStream(new StringReader(done),s=>{},CancellationToken.None)),"no content");
                Check(Reject(()=>Brain.ReadStream(new StringReader("data: {}\n"),s=>{},CancellationToken.None)),"malformed");
                Check(Reject(()=>Brain.ReadStream(new StringReader(data+done),s=>{},new CancellationToken(true))),"cancel stream");
                var work=new Queue<Action>();string ui="";
                var delivery=new AnswerQueue(work.Enqueue,s=>ui+=s);
                for(int i=0;i<1000;i++)delivery.Push(i%2==0?"a":"b");
                Check(work.Count==1&&ui=="","bounded UI dispatch");
                work.Dequeue()();
                Check(ui==String.Concat(Enumerable.Repeat("ab",500)),"order");
                delivery.Push("end");work.Dequeue()();Check(ui.EndsWith("end"),"resume");
                Check(Reject(()=>delivery.Push(new string('X',16001))),"backlog cap");
                var gate=new RetryWindow();DateTime now=DateTime.UtcNow;
                gate.Failed("local",now);gate.Failed("local",now);gate.Before("local",now);
                gate.Failed("local",now);
                Check(Reject(()=>gate.Before("local",now.AddSeconds(19))),"cooldown");
                Check(!Reject(()=>gate.Before("second",now)),"separate provider");
                Check(!Reject(()=>gate.Before("local",now.AddSeconds(20))),"retry");
                gate.Failed("local",now);gate.Failed("local",now);gate.Clear("local");gate.Failed("local",now);
                Check(!Reject(()=>gate.Before("local",now)),"clear after success");
                using(var b=new Brain())Check(Reject(()=>b.Answer(p,pair,"","test",s=>{},s=>{},new CancellationToken(true))),"cancel before start");
                return 0;
            }catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
