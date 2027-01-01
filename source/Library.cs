using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Alfred {
    sealed partial class Studio {
        Journal journal;
        public Func<Turn[]> Snapshot;
        public Action<Turn[]> Restore;
        public Action UpdateOrb;
        public Action<string> Changed;
        ListBox saved;
        TextBox filter;
        readonly Label storeState=new Label();
        int offset;
        bool storing;
        string recentPrompt="",lastReply="";
        public static void GuardedAudit(Journal journal,string action){
            if(journal!=null)try{journal.Audit(action);}catch(IOException){/* A failed journal must not authorize an action. */}
        }
        public void Event(string code){
            try{if(journal!=null)journal.Audit(code);}
            catch{if(!IsDisposed)status.Text="Event log unavailable";}
        }
        async void StoreJob(Func<string> op){
            if(storing||working||journal==null)return;storing=true;pages[6].Enabled=false;
            try{storeState.Text="Working…";string message=await Task.Run(op);if(!IsDisposed){storeState.Text=message;RefreshList();}}
            catch(Exception e){if(!IsDisposed)storeState.Text=e.Message;}
            finally{storing=false;if(!IsDisposed)pages[6].Enabled=!working;}
        }
        void RefreshList(){
            if(journal==null)return;
            try{
                saved.Items.Clear();foreach(var r in journal.Find(profile.P.Project,filter.Text,offset))saved.Items.Add(r);
                if(saved.Items.Count>0)saved.SelectedIndex=0;
            }catch(Exception e){storeState.Text=e.Message;}
        }
        void ResetConversation(){
            Clear();input.Clear();transcript.Clear();UpdateWelcome();
            attachment=recentPrompt=lastReply="";
        }
        public void MarkQuestion(string prompt){recentPrompt="?"+prompt;}
        void ShowTurns(Turn[] turns){
            ResetConversation();Restore(turns);
            foreach(var t in turns){
                Entry(t.role=="user"?"You":"Alfred",t.content);
                if(t.role=="assistant")lastReply=t.content;
                if(t.role=="user")MarkQuestion(t.content);
            }
            if(Changed!=null)Changed(lastReply);View(0);
        }
        void Library(){
            var p=pages[6];
            try{journal=new Journal(Path.GetDirectoryName(profile.StoragePath));}
            catch(Exception ex){TextAt(p,"Journal is unavailable. Original files preserved.\n"+ex.Message,8,18,550,104,11,Fog);return;}
            filter=Field(p,"Find saved titles on this page",8,0,293,100);
            filter.TextChanged+=delegate{RefreshList();};
            ButtonAt(p,"Previous",315,20,106,delegate{offset=Math.Max(0,offset-80);RefreshList();});
            ButtonAt(p,"Next",431,20,108,delegate{if(journal.Find(profile.P.Project,"",offset+80).Count>0)offset+=80;RefreshList();});
            saved=new ListBox();List(p,saved,83,148,"Saved conversations");
            ButtonAt(p,"Save chat",8,242,135,delegate{
                var copy=Snapshot();string scope=profile.P.Project;
                if(copy.Length==0)throw new InvalidOperationException("Complete a model reply first.");
                if(!Confirm("Save the last "+copy.Length/2+" exchanges, including any document excerpts, under "+scope+"?"))return;
                StoreJob(delegate{journal.Save(scope,copy);journal.Audit("chat.save");return "Conversation saved.";});
            },true);
            ButtonAt(p,"Continue",153,242,124,delegate{
                var record=saved.SelectedItem as Record;
                if(record!=null&&Confirm("Replace this window's unsaved conversation?"))ShowTurns(journal.Open(profile.P.Project,record.Id));
            });
            ButtonAt(p,"Delete",287,242,118,delegate{
                var record=saved.SelectedItem as Record;
                if(record!=null&&Confirm("Delete this saved conversation? Existing backups are unchanged.")){
                    journal.Forget(profile.P.Project,record.Id);Event("chat.delete");RefreshList();storeState.Text="Deleted";
                }
            });
            TextAt(p,"Chat history stays off until you save. A journal backup includes all saved projects and the last 250 activity codes. It excludes API credentials and your preferences.",8,294,576,78,10,Fog);
            ButtonAt(p,"Back up journal",8,386,179,delegate{
                if(Confirm("Create a verified copy in "+Journal.Backups+"?"))StoreJob(delegate{string file=journal.Snapshot();journal.Audit("backup.created");return file;});
            });
            ButtonAt(p,"Recover chats",197,386,166,delegate{
                if(!Directory.Exists(Journal.Backups))throw new IOException("No archive folder on F.");
                using(var open=new OpenFileDialog{InitialDirectory=Journal.Backups,Filter="Alfred journals|Alfred-*.db",RestoreDirectory=true}){
                    if(open.ShowDialog()!=DialogResult.OK)return;
                    var path=open.FileName;string scope=profile.P.Project;
                    if(!Confirm("Copy this journal into a new recovery folder and import saved chats for "+scope+" as new copies?"))return;
                    StoreJob(delegate{
                        string destination=Path.Combine(Journal.Backups,"recovery-"+Guid.NewGuid().ToString("N"));
                        var copy=Journal.Recovery(path,destination);
                        var ids=new List<string>();
                        for(int start=0;;start+=80){
                            var list=copy.Find(scope,"",start);ids.AddRange(list.Select(x=>x.Id));if(list.Count<80)break;
                        }
                        var rows=ids.Select(id=>copy.Open(scope,id)).ToArray();
                        foreach(var row in rows)journal.Save(scope,row);
                        journal.Audit("backup.imported");
                        return rows.Length+" conversations restored. Originals and recovery copy retained.";
                    });
                }
            });
            storeState.ForeColor=Mint;storeState.Text="Save only what you need. Use the same Windows account for recovery.";
            Place(p,storeState,8,434,577,68);
        }
        void EditLast(){
            if(!working&&recentPrompt.Length>0){
                input.Text=recentPrompt;input.SelectionStart=input.TextLength;input.Focus();
            }
        }
        void Search(){
            string what=Microsoft.VisualBasic.Interaction.InputBox("Text to find","Search conversation","").Trim();
            if(what.Length==0)return;
            int from=transcript.SelectionStart+transcript.SelectionLength;
            int pos=transcript.Text.IndexOf(what,from,StringComparison.OrdinalIgnoreCase);
            if(pos<0)pos=transcript.Text.IndexOf(what,StringComparison.OrdinalIgnoreCase);
            if(pos<0){status.Text="No match";return;}
            transcript.Focus();transcript.Select(pos,what.Length);transcript.ScrollToCaret();
        }
        public void RecallReply(string answer){
            lastReply=answer;
            if(Changed!=null)Changed(answer);
        }
    }
}
