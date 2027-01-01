using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Alfred {
    static class JournalProof {
        static int count;
        static void Check(bool ok,string label){
            if(!ok)throw new Exception("FAIL "+label);
            Console.WriteLine("PASS "+(++count)+" "+label);
        }
        static bool Reject(Action action){
            try{action();return false;}catch(OperationCanceledException){return true;}
            catch(InvalidOperationException){return true;}catch(IOException){return true;}
            catch(ArgumentException){return true;}catch(InvalidDataException){return true;}
        }
        static int Main(){
            try{Verify();return 0;}catch(Exception e){Console.WriteLine(e.ToString());return 1;}
        }
        static void Verify(){
            string root=AppDomain.CurrentDomain.BaseDirectory;
            var j=new Journal(root);
            string path=Path.Combine(root,"journal.db"), project="team' OR 1=1 --";
            var pair=new[]{new Turn("user","PrivateNeedle meeting in ঢাকা"),new Turn("assistant","উত্তর")};
            string id=j.Save(project,pair);
            using(var db=new Sql(path)){
                Check(db.Rows("PRAGMA journal_mode")[0][0]=="wal","WAL");
                Check(db.Rows("PRAGMA temp_store")[0][0]=="2","memory temp");
                Check(db.Rows("PRAGMA busy_timeout")[0][0]=="850","lock deadline");
                Check(db.Rows("PRAGMA foreign_keys")[0][0]=="1","FK");
                Check(db.Rows("PRAGMA secure_delete")[0][0]=="1","secure delete");
                Check(db.Rows("PRAGMA user_version")[0][0]=="3","v3");
                db.Rows("DROP TABLE events");db.Rows("PRAGMA user_version=1");
            }
            j=new Journal(root);j.Audit("chat.save");
            Check(j.Activity().Contains("chat.save"),"v1 events");
            using(var db=new Sql(path)){db.Rows("PRAGMA user_version=2");db.Rows("DROP INDEX by_project_recent");}
            j=new Journal(root);
            Check(j.Open(project,id)[0].content==pair[0].content,"v2 survived");
            using(var db=new Sql(path)){db.Rows("PRAGMA user_version=999");}
            Check(Reject(delegate{new Journal(root);}),"future denied");
            using(var db=new Sql(path)){db.Rows("PRAGMA user_version=3");}
            string broken=Directory.CreateDirectory(Path.Combine(root,"broken")).FullName;
            using(var db=new Sql(Path.Combine(broken,"journal.db"))){db.Rows("PRAGMA user_version=3");db.Rows("CREATE TABLE chats(id TEXT)");}
            Check(Reject(delegate{new Journal(broken);}),"schema shape");
            using(var db=new Sql(path)){
                Check(db.Rows("SELECT ?",project)[0][0]==project,"bound literals");
                Check(db.Rows("SELECT ?","বাংলা")[0][0]=="বাংলা","UTF8");
                Check(db.Rows("SELECT ?","")[0][0]=="","empty");
                Check(Reject(delegate{db.Rows("INSERT INTO messages VALUES('outside',0,'bad')");}),"FK orphan");
            }
            Check(j.Find(project,"",0).Single().Id==id,"quoted scope");
            Check(j.Open(project,id).Length==2,"pair");
            Check(Reject(delegate{j.Save(project,new[]{pair[0]});}),"odd");
            Check(Reject(delegate{j.Save(project,new[]{pair[0],pair[0]});}),"role");
            Check(j.Find(project,"",0).Count==1,"write rollback");
            using(var db=new Sql(path)){db.Rows("UPDATE messages SET seq=2 WHERE seq=1");}
            Check(Reject(delegate{j.Open(project,id);}),"gap");
            using(var db=new Sql(path)){db.Rows("UPDATE messages SET seq=1 WHERE seq=2");}
            Check(j.Find("other","",0).Count==0,"scope list");
            Check(Reject(delegate{j.Open("other",id);}),"scope open");
            j.Forget("other",id);
            Check(j.Open(project,id).Length==2,"scope delete");
            var discard=j.Save(project,pair);j.Forget(project,discard);
            using(var db=new Sql(path)){Check(db.Rows("SELECT seq FROM messages WHERE chat=?",discard).Count==0,"cascade");}
            Check(j.Open(project,id)[1].content=="উত্তর","reply");
            using(var db=new Sql(":memory:")){
                db.Rows("CREATE VIRTUAL TABLE idx USING fts5(title)");
                Check(db.Rows("SELECT count(*) FROM idx")[0][0]=="0","FTS5");
            }
            j.Save(project,new[]{new Turn("user","unrelated"),pair[1]});
            Check(j.Find(project,"ঢাকা",0).Single().Id==id,"literal Bengali");
            Check(j.Find(project,"সভা",0).Single().Id==id,"concept");
            Check(j.Find(project,"\" OR * ()",0).Count==0,"operator as data");
            Check(!Encoding.UTF8.GetString(File.ReadAllBytes(path)).Contains("PrivateNeedle"),"sealed database");
            for(int i=0;i<79;i++)j.Save(project,pair);
            using(var db=new Sql(path)){db.Rows("UPDATE chats SET created='2027-01-01T00:00:00'");}
            var clock=Stopwatch.StartNew();var first=j.Find(project,"",0);var second=j.Find(project,"",80);
            Check(first.Count==80,"page cap");
            Check(second.Count==1&&first.All(r=>r.Id!=second[0].Id),"offset");
            Check(first[0].Id==first.Select(x=>x.Id).OrderByDescending(x=>x,StringComparer.Ordinal).First(),"stable order");
            Check(Reject(delegate{j.Find(project,"test",0,new CancellationToken(true));}),"cancel");
            Check(TitleSearch.Terms(String.Join(" ",Enumerable.Range(1,50))).Length==12,"term cap");
            j.Audit("mcp.status");Check(j.Activity().Contains("mcp.status"),"audit");
            Check(Reject(delegate{j.Audit("contains a private sentence");}),"code only");
            using(var db=new Sql(path)){
                db.Transaction(delegate{for(int i=0;i<260;i++)db.Rows("INSERT INTO events(stamp,kind) VALUES('now','fixture')");});
                j.Audit("chat.delete");
                Check(db.Rows("SELECT count(*) FROM events")[0][0]=="250","cap");
                Check(j.Activity().Split('\n').Length==60,"latest");
                Check(db.Rows("EXPLAIN QUERY PLAN SELECT id FROM chats WHERE scope=? ORDER BY created DESC,id DESC LIMIT 80",project).Any(r=>r[3].Contains("by_project_recent")),"plan");
            }
            Console.WriteLine("Page reads and event fixture ms "+clock.ElapsedMilliseconds);
            string archive=j.Snapshot();
            try{
                Check(Path.GetPathRoot(archive).Equals(@"F:\",StringComparison.OrdinalIgnoreCase)&&File.Exists(archive),"F snapshot");
                string dest=Path.Combine(root,"restored");
                var restored=Journal.Recovery(archive,dest);
                Check(restored.Open(project,id)[1].content=="উত্তর","separate restore");
                Check(j.Open(project,id)[1].content=="উত্তর","original");
                Check(Reject(delegate{Journal.Recovery(archive,dest);}),"no overwrite");
                using(var db=new Sql(Path.Combine(dest,"journal.db"))){
                    Check(db.Rows("PRAGMA integrity_check")[0][0]=="ok"&&db.Rows("PRAGMA foreign_key_check").Count==0,"integrity");
                }
                string copyDir=Directory.CreateDirectory(Path.Combine(root,"target")).FullName;
                var target=new Journal(copyDir);
                var sample=j.Save("sample",pair);
                j.Save("sample",pair);
                using(var sql=new Sql(path))sql.Rows("UPDATE messages SET seq=2 WHERE chat=? AND seq=1",sample);
                Check(Reject(delegate{target.Import("sample",j);})&&target.Find("sample","",0).Count==0,"failed import atomic");
                using(var sql=new Sql(path))sql.Rows("UPDATE messages SET seq=1 WHERE chat=? AND seq=2",sample);
                Check(target.Import("sample",j)==2&&target.Find("sample","",0).Count==2&&target.Find(project,"",0).Count==0,"import scoped");
                Check(Reject(delegate{target.Import("sample",target);}),"no self import");
            }finally{File.Delete(archive);}
        }
    }
}
