using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Reflection;

namespace Alfred {
    // Isolated cross-process UI Automation. Never target the user's foreground window or press Enter.
    sealed class EditorProof : IDraftTarget {
        ValuePattern field;
        public string Read(){return field.Current.Value;}
        public void Replace(string expected,string text){
            if(Read()!=expected)throw new InvalidOperationException("Editor changed");
            field.SetValue(text);
            if(Read()!=text)throw new InvalidOperationException("Editor rejected text");
        }
        public void Send(string expected){throw new InvalidOperationException("Delivery is disabled");}
        [STAThread]public static int Main(string[] args){
            if(args.Length==1&&args[0]=="--test-window"){
                var editor=new Form{Text="Alfred integration fixture",ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-15000,-15000)};
                editor.Controls.Add(new TextBox{AccessibleName="Fixture",Dock=DockStyle.Fill});
                var timer=new System.Windows.Forms.Timer{Interval=15000};timer.Tick+=delegate{editor.Close();};timer.Start();
                Application.Run(editor);return 0;
            }
            using(var child=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--test-window"){UseShellExecute=false,CreateNoWindow=true})){
                AutomationElement box=null;
                try{
                    var match=new PropertyCondition(AutomationElement.ProcessIdProperty,child.Id);
                    for(int i=0;i<50&&box==null;i++){
                        Thread.Sleep(100);
                        var window=AutomationElement.RootElement.FindFirst(TreeScope.Children,match);
                        if(window!=null)box=window.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
                    }
                    if(box==null||box.Current.ProcessId!=child.Id||box.Current.Name!="Fixture")throw new Exception("Fixture missing");
                    var target=new EditorProof{field=(ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)};
                    var session=new DraftSession();
                    session.Start(target,"Hello Rima",false);session.Append("আজ দেখা হবে");session.DeleteWord();session.Undo();
                    if(target.Read()!="Hello Rima আজ দেখা হবে")throw new Exception("Editing failed");
                    target.field.SetValue("Manual change");
                    bool blocked=false;
                    try{session.Clear();}catch(Exception){blocked=true;}
                    if(!blocked||target.Read()!="Manual change")throw new Exception("Overwrote manual changes");
                    Console.WriteLine("PASS cross-process Windows editor, English and Bengali, append, delete, undo and conflict");
                    return 0;
                }catch(Exception e){Console.WriteLine(e);return 1;}
                finally{if(!child.HasExited)child.Kill();}
            }
        }
    }
}
