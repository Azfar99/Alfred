using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Alfred {
    // Windows system SQLite. Only constant statements cross the native boundary.
    // Parameter buffers are copied immediately. Read text using the exact UTF-8 byte count returned by SQLite.
    sealed class Sql : IDisposable {
        const string Lib="winsqlite3.dll";
        IntPtr db;
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int size,out IntPtr stmt,IntPtr tail);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_text(IntPtr stmt,int index,byte[] data,int bytes,IntPtr destructor);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_text(IntPtr stmt,int col);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_bytes(IntPtr stmt,int col);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_libversion_number();
        internal static bool SupportsWal {get{
            int v=sqlite3_libversion_number();
            return v>=3051003||v==3050007||v==3044006;
        }}
        static string Text(IntPtr stmt,int index){
            var ptr=sqlite3_column_text(stmt,index);
            if(ptr==IntPtr.Zero)return null;
            int length=sqlite3_column_bytes(stmt,index);
            if(length>250000)throw new IOException("Database field exceeds its limit.");
            var bytes=new byte[length];Marshal.Copy(ptr,bytes,0,length);
            return new UTF8Encoding(false,true).GetString(bytes);
        }
        static byte[] Utf(string s){return Encoding.UTF8.GetBytes(s+"\0");}
        static void Check(int result){if(result!=0)throw new IOException("Local database error "+result+". Close other instances or check free space.");}
        internal Sql(string path){
            try{
                Check(sqlite3_open_v2(Utf(path),out db,6,IntPtr.Zero));
                Rows("PRAGMA busy_timeout=850");Rows("PRAGMA foreign_keys=ON");Rows("PRAGMA trusted_schema=OFF");
                Rows("PRAGMA secure_delete=ON");Rows("PRAGMA temp_store=MEMORY");
                if(Rows("PRAGMA foreign_keys")[0][0]!="1")throw new IOException("SQLite foreign keys unavailable.");
            }catch{Dispose();throw;}
        }
        internal List<string[]> Rows(string command,params string[] args){
            IntPtr stmt;
            Check(sqlite3_prepare_v2(db,Utf(command),-1,out stmt,IntPtr.Zero));
            try{
                for(int i=0;i<args.Length;i++){
                    byte[] data=Utf(args[i]);
                    Check(sqlite3_bind_text(stmt,i+1,data,data.Length-1,new IntPtr(-1)));
                }
                var results=new List<string[]>();
                int code;
                while((code=sqlite3_step(stmt))==100){
                    var row=new string[sqlite3_column_count(stmt)];
                    for(int col=0;col<row.Length;col++)row[col]=Text(stmt,col);
                    results.Add(row);
                }
                if(code!=101)Check(code);
                return results;
            }finally{sqlite3_finalize(stmt);}
        }
        internal void Transaction(Action work){
            Rows("BEGIN IMMEDIATE");
            try{work();Rows("COMMIT");}catch{Rows("ROLLBACK");throw;}
        }
        public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}}
    }

    sealed class Record {
        public string Id,Title,Created;
        public override string ToString(){return Created.Substring(0,16).Replace('T',' ')+"  UTC    "+Title;}
    }

    sealed class Journal {
        readonly string file;
        internal static readonly string Backups=@"F:\AI-Workspace\Backups\Alfred";
        const string Stamp="alfred-journal-1";
        static readonly byte[] Entropy=Encoding.UTF8.GetBytes(Stamp);
        static string Seal(string text){return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text),Entropy,DataProtectionScope.CurrentUser));}
        static string Read(string text){return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text),Entropy,DataProtectionScope.CurrentUser));}
        static string Scope(string project){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(project)));}
        internal Journal(string dir){
            file=Path.Combine(dir,"journal.db");
            using(var db=new Sql(file)){
                db.Transaction(delegate{
                    int v=Int32.Parse(db.Rows("PRAGMA user_version")[0][0]);
                    if(v<0||v>3)throw new IOException("Unsupported database version. Update Alfred first.");
                    if(v<1){
                        db.Rows("CREATE TABLE chats(id TEXT PRIMARY KEY NOT NULL, scope TEXT NOT NULL, created TEXT NOT NULL, title TEXT NOT NULL)");
                        db.Rows("CREATE INDEX by_project ON chats(scope,created DESC)");
                        db.Rows("CREATE TABLE messages(chat TEXT NOT NULL REFERENCES chats(id) ON DELETE CASCADE, seq INTEGER NOT NULL CHECK(seq BETWEEN 0 AND 15), value TEXT NOT NULL, PRIMARY KEY(chat,seq)) WITHOUT ROWID");
                        db.Rows("PRAGMA user_version=1");
                    }
                    if(v<2){
                        db.Rows("CREATE TABLE events(id INTEGER PRIMARY KEY, stamp TEXT NOT NULL, kind TEXT NOT NULL CHECK(length(kind) BETWEEN 1 AND 35))");
                        db.Rows("PRAGMA user_version=2");
                    }
                    if(v<3){
                        db.Rows("CREATE INDEX IF NOT EXISTS by_project_recent ON chats(scope,created DESC,id DESC)");
                        db.Rows("PRAGMA user_version=3");
                    }
                    ValidateShape(db,"chats","id,scope,created,title");
                    ValidateShape(db,"messages","chat,seq,value");
                    ValidateShape(db,"events","id,stamp,kind");
                    if(db.Rows("SELECT name FROM sqlite_master WHERE type IN ('trigger','view') LIMIT 1").Count!=0)
                        throw new IOException("Unexpected journal objects.");
                    if(db.Rows("PRAGMA quick_check")[0][0]!="ok"||db.Rows("PRAGMA foreign_key_check").Count!=0)throw new IOException("Database needs recovery.");
                });
                if(Sql.SupportsWal&&db.Rows("PRAGMA journal_mode=WAL")[0][0]!="wal")
                    throw new IOException("Cannot enable the local journal. Use a writable local folder.");
            }
        }
        static void ValidateShape(Sql db,string table,string expected){
            if(String.Join(",",db.Rows("PRAGMA table_info("+table+")").Select(r=>r[1]))!=expected||
               db.Rows("SELECT name FROM sqlite_master WHERE type='table' AND name=?",table).Count!=1)
                throw new IOException("Unexpected journal schema. Preserve the original and verify the backup.");
        }
        static readonly HashSet<string> EventKinds=new HashSet<string>(new[]{
            "permission.allow","permission.deny","skill.run","desktop.preferences","chat.save","chat.delete",
            "backup.created","backup.imported","memory.delete","memory.export","memory.clear","skill.install",
            "skill.toggle","mcp.toggle","mcp.status"});
        public void Audit(string code){
            if(!EventKinds.Contains(code))throw new ArgumentException("Unrecognized audit event.");
            if(!Regex.IsMatch(code,@"\A[a-z.-]{1,35}\z"))throw new ArgumentException("Invalid event code.");
            using(var db=new Sql(file))db.Transaction(delegate{
                db.Rows("INSERT INTO events(stamp,kind) VALUES(?,?)",DateTime.UtcNow.ToString("s"),code);
                db.Rows("DELETE FROM events WHERE id <= (SELECT max(id)-250 FROM events)");
            });
        }
        public string Activity(){
            using(var db=new Sql(file))return String.Join("\r\n",db.Rows("SELECT stamp,kind FROM events ORDER BY id DESC LIMIT 60").Select(x=>x[0].Replace('T',' ')+" UTC    "+x[1]));
        }
        public string Save(string project,Turn[] turns){
            string id=null;
            using(var db=new Sql(file))db.Transaction(delegate{id=Insert(db,project,turns);});
            return id;
        }
        static string Insert(Sql db,string project,Turn[] turns){
            if(turns==null||turns.Length<2||turns.Length>16||turns.Length%2!=0)throw new InvalidOperationException("Complete at least one model conversation before saving.");
            string id=Guid.NewGuid().ToString("N");
            if(turns.Any(t=>t==null||String.IsNullOrWhiteSpace(t.content)||t.content.Length>16000))throw new InvalidDataException("Invalid turn.");
            string title=turns[0].content.Split('\n')[0];
            int cut=Math.Min(title.Length,68);
            if(cut>0&&Char.IsHighSurrogate(title[cut-1]))cut--;
            db.Rows("INSERT INTO chats VALUES(?,?,?,?)",id,Scope(project),DateTime.UtcNow.ToString("o"),Seal(title.Substring(0,cut)));
            for(int i=0;i<turns.Length;i++){
                if(turns[i].role!=(i%2==0?"user":"assistant"))throw new InvalidDataException("Invalid turn.");
                db.Rows("INSERT INTO messages VALUES(?,?,?)",id,i.ToString(),Seal(turns[i].content));
            }
            return id;
        }
        public int Import(string project,Journal archive){
            if(archive==null||String.Equals(file,archive.file,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a separate recovery copy.");
            int count=0;
            using(var db=new Sql(file))db.Transaction(delegate{
                for(int start=0;;start+=80){
                    var rows=archive.Find(project,"",start);
                    foreach(var record in rows){
                        Insert(db,project,archive.Open(project,record.Id));
                        count++;
                    }
                    if(rows.Count<80)break;
                }
            });
            return count;
        }
        public List<Record> Find(string project,string query,int offset){
            return Find(project,query,offset,CancellationToken.None);
        }
        public List<Record> Find(string project,string query,int offset,CancellationToken cancel){
            cancel.ThrowIfCancellationRequested();
            if(offset<0)throw new ArgumentOutOfRangeException("offset");
            var page=new List<Record>();
            using(var db=new Sql(file)){
                var titles=db.Rows("SELECT id,created,title FROM chats WHERE scope=? ORDER BY created DESC,id DESC LIMIT 80 OFFSET ?",Scope(project),offset.ToString());
                foreach(var row in titles){
                    cancel.ThrowIfCancellationRequested();
                    page.Add(new Record{Id=row[0],Created=row[1],Title=Read(row[2])});
                }
            }
            return String.IsNullOrWhiteSpace(query)?page:TitleSearch.Match(page,query,cancel);
        }
        public bool HasPage(string project,int offset){
            if(offset<0)throw new ArgumentOutOfRangeException("offset");
            using(var db=new Sql(file))return db.Rows("SELECT id FROM chats WHERE scope=? ORDER BY created DESC,id DESC LIMIT 1 OFFSET ?",Scope(project),offset.ToString()).Count!=0;
        }
        public Turn[] Open(string project,string id){
            using(var db=new Sql(file)){
                var items=db.Rows("SELECT value,seq FROM messages JOIN chats ON chats.id=messages.chat WHERE chats.scope=? AND chats.id=? ORDER BY seq",Scope(project),id);
                if(items.Count==0||items.Count>16||items.Count%2!=0||items.Where((x,i)=>x[1]!=i.ToString()).Any())throw new IOException("Conversation unavailable.");
                return items.Select((x,i)=>new Turn(i%2==0?"user":"assistant",Read(x[0]))).ToArray();
            }
        }
        public void Forget(string project,string id){
            using(var db=new Sql(file))db.Rows("DELETE FROM chats WHERE id=? AND scope=?",id,Scope(project));
        }
        public string Snapshot(){
            Directory.CreateDirectory(Backups);
            for(var d=new DirectoryInfo(Backups);d!=null;d=d.Parent)
                if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Choose a physical backup directory.");
            string dst=Path.Combine(Backups,"Alfred-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")+".db");
            using(var db=new Sql(file))db.Rows("VACUUM INTO ?",dst);
            using(var check=new Sql(dst)){
                if(check.Rows("PRAGMA integrity_check")[0][0]!="ok"||check.Rows("PRAGMA foreign_key_check").Count!=0)throw new IOException("Backup failed verification.");
            }
            return dst;
        }
        // Open only an app-created local archive. Validate a copy without replacing the active database.
        public static Journal Recovery(string path,string newFolder){
            var f=new FileInfo(path);
            if(!String.Equals(f.DirectoryName,Backups,StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(f.Name,@"^Alfred-\d{8}-\d{6}-[0-9a-f]{32}\.db$")||
               !f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0||Directory.Exists(newFolder))throw new IOException("Select an Alfred backup from the configured folder.");
            Directory.CreateDirectory(newFolder);File.Copy(path,Path.Combine(newFolder,"journal.db"));
            return new Journal(newFolder);
        }
    }
}
