using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Alfred {
    sealed class DeskButton:Button {
        internal int Destination=-1;
        internal bool Selected,Compact;
        internal Func<bool> Reduced;
        bool hot,down;
        float amount;
        Timer timer;
        internal bool Accent;
        public DeskButton(){
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        void StartTransition(){
            if(timer==null){
                timer=new Timer{Interval=20};
                timer.Tick+=delegate{
                amount=Math.Max(0,Math.Min(1,amount+(hot?.17f:-.17f)));Invalidate();
                    if(amount==0||amount==1)timer.Stop();
                };
            }
            timer.Start();
        }
        protected override void Dispose(bool disposing){if(disposing&&timer!=null)timer.Dispose();base.Dispose(disposing);}
        void Hover(bool value){
            hot=value;
            if(Reduced!=null&&Reduced()){amount=hot?1:0;Invalidate();}
            else StartTransition();
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Hover(true);}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);down=false;Hover(false);}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=e.Button==MouseButtons.Left;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        internal static GraphicsPath Frame(Rectangle r){
            var path=new GraphicsPath();
            int d=Math.Min(18,Math.Min(r.Width,r.Height));
            path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
            path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            path.CloseFigure();return path;
        }
        static void Symbol(Graphics g,int index,int x,int y,Color color){
            var old=g.Save();g.TranslateTransform(x,y);
            using(var pen=new Pen(color,1.5f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                switch(index){
                    case 0:g.DrawLines(pen,new[]{new Point(2,2),new Point(16,2),new Point(16,13),new Point(8,13),new Point(4,16),new Point(4,13),new Point(2,13),new Point(2,2)});g.DrawLine(pen,6,7,12,7);break;
                    case 1:g.DrawEllipse(pen,2,2,14,14);g.DrawEllipse(pen,6,6,6,6);break;
                    case 2:g.DrawRectangle(pen,2,2,5,5);g.DrawRectangle(pen,11,2,5,5);g.DrawRectangle(pen,2,11,5,5);g.DrawLine(pen,11,13,16,13);g.DrawLine(pen,13,11,13,16);break;
                    case 3:g.DrawPolygon(pen,new[]{new Point(1,6),new Point(9,2),new Point(17,6),new Point(9,10)});g.DrawLines(pen,new[]{new Point(1,11),new Point(9,15),new Point(17,11)});break;
                    case 4:g.DrawEllipse(pen,6,1,6,10);g.DrawArc(pen,3,2,12,12,0,180);g.DrawLine(pen,9,14,9,17);break;
                    case 5:g.DrawLines(pen,new[]{new Point(1,10),new Point(5,10),new Point(8,3),new Point(11,15),new Point(14,8),new Point(17,8)});break;
                    case 6:g.DrawPolygon(pen,new[]{new Point(4,2),new Point(14,2),new Point(14,16),new Point(9,12),new Point(4,16)});break;
                    case 7:g.DrawRectangle(pen,1,3,16,11);g.DrawLine(pen,9,14,9,17);g.DrawLine(pen,6,17,12,17);break;
                    case 8:for(int i=0;i<5;i++){int h=new[]{2,5,8,4,2}[i];g.DrawLine(pen,i*4+1,9-h,i*4+1,9+h);}break;
                }
            }
            g.Restore(old);
        }
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Color background=Parent==null?BackColor:Parent.BackColor;
            g.Clear(background);
            bool day=background.GetBrightness()>.6f;
            Color ink=Enabled?ForeColor:day?Color.FromArgb(97,92,89):Color.FromArgb(178,174,167);
            Rectangle rect=new Rectangle(1,1,Width-3,Height-3);
            if(down)rect.Inflate(-1,-1);
            using(var path=Frame(rect)){
                if(Enabled&&Accent&&!SystemInformation.HighContrast){
                    Color edge=day?Color.FromArgb(121,68,22):Color.FromArgb(228,173,103);
                    using(var fill=new LinearGradientBrush(rect,BackColor,edge,80f))g.FillPath(fill,path);
                }else using(var fill=new SolidBrush(Enabled?BackColor:background))g.FillPath(fill,path);
                if(Selected)using(var mark=new Pen(ink,3){StartCap=LineCap.Round,EndCap=LineCap.Round})
                    g.DrawLine(mark,4,Height/2-6,4,Height/2+6);
                if(Enabled&&amount>0)using(var wash=new SolidBrush(Color.FromArgb((int)(amount*20),day?Color.Black:Color.White)))g.FillPath(wash,path);
                if(Selected||Destination<0&&BackColor!=background)using(var stroke=new Pen(Color.FromArgb(Selected?78:36,ink)))g.DrawPath(stroke,path);
                if(Focused&&ShowFocusCues)using(var focus=new Pen(ink,2))g.DrawPath(focus,path);
            }
            var flags=TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis;
            if(Destination>=0){
                Symbol(g,Destination,Compact?(Width-18)/2:14,(Height-18)/2,ink);
                if(Compact)return;
                rect.X=44;rect.Width=Width-103;
                var key=new Rectangle(Width-57,Height/2-10,45,20);
                using(var path=Frame(key))using(var fill=new SolidBrush(Color.FromArgb(18,ink)))g.FillPath(fill,path);
                TextRenderer.DrawText(g,"Ctrl "+(Destination+1),SystemFonts.MessageBoxFont,key,Selected?ink:Studio.Fog,flags|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding);
            }else flags|=TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(g,Text.Trim(),Font,rect,ink,flags);
        }
    }

    sealed partial class Studio {
        readonly int[] menuOrder={0,8,6,1,2,3,4,5,7};
        readonly ToolTip tips=new ToolTip{InitialDelay=350,ReshowDelay=50};
        Label brand,brandLine;
        Button railSwitch;
        bool slim;
        static readonly Color[] dark={Color.FromArgb(17,25,35),Color.FromArgb(11,17,26),Color.FromArgb(32,45,60),Color.FromArgb(240,245,249),Color.FromArgb(172,187,203),Color.FromArgb(136,219,202),Color.FromArgb(248,211,152)};
        static readonly Color[] light={Color.FromArgb(248,249,250),Color.FromArgb(234,238,242),Color.FromArgb(219,227,235),Color.FromArgb(24,36,49),Color.FromArgb(74,91,106),Color.FromArgb(15,93,87),Color.FromArgb(128,72,12)};
        static void Palette(bool daylight){
            var v=daylight?light:dark;Ink=v[0];Night=v[1];Tile=v[2];White=v[3];Fog=v[4];Blue=v[5];Mint=v[6];
        }
        static void Remap(Control control,Color[] previous,Color[] next){
            int fg=Array.IndexOf(previous,control.ForeColor),bg=Array.IndexOf(previous,control.BackColor);
            if(fg>=0)control.ForeColor=next[fg];
            if(bg>=0)control.BackColor=next[bg];
            foreach(Control child in control.Controls)Remap(child,previous,next);
        }
        internal void Theme(bool daylight){
            var prev=daylight?dark:light;var next=daylight?light:dark;
            if(Ink==next[0])return;
            SuspendLayout();Palette(daylight);Remap(this,prev,next);
            if(transcript.TextLength>0){
                int start=transcript.SelectionStart,count=transcript.SelectionLength;
                transcript.SelectAll();transcript.SelectionColor=White;transcript.Select(start,count);
            }
            BrandArt();ResumeLayout();Invalidate(true);
        }
        void Rail(){
            rail.AccessibleName="Workspace navigation";rail.AccessibleRole=AccessibleRole.Grouping;
            brand=TextAt(rail,"A L F R E D",21,13,167,44,17,Mint,true);
            brand.Font=new Font("Georgia",16,FontStyle.Regular);
            brandLine=TextAt(rail,"Search workspace      Ctrl K",25,53,198,24,10,Blue);
            brandLine.Cursor=Cursors.Hand;brandLine.Click+=delegate{FindView();};
            railSwitch=ButtonAt(rail,"‹",193,17,41,ToggleRail);
            railSwitch.Font=FontAt(15,true);railSwitch.BackColor=Night;
            tips.SetToolTip(railSwitch,"Toggle navigation   Ctrl+B");
            for(int i=0;i<nav.Length;i++){
                int key=i,pos=Array.IndexOf(menuOrder,i);
                var b=(DeskButton)ButtonAt(rail,titles[i],9,87+pos*40+(pos/3)*12,225,delegate{View(key);});
                nav[i]=b;b.BackColor=Night;b.ForeColor=Fog;b.Height=38;b.Destination=key;b.TabIndex=pos+1;b.TabStop=key==0;
                b.KeyDown+=delegate(object sender,KeyEventArgs args){
                    int n=args.KeyCode==Keys.Home?0:args.KeyCode==Keys.End?8:args.KeyCode==Keys.Up?(pos+8)%9:args.KeyCode==Keys.Down?(pos+1)%9:-1;
                    if(n>=0){args.SuppressKeyPress=true;nav[menuOrder[n]].Focus();}
                };
                b.PreviewKeyDown+=delegate(object sender,PreviewKeyDownEventArgs args){if(new[]{Keys.Home,Keys.End,Keys.Up,Keys.Down}.Contains(args.KeyCode))args.IsInputKey=true;};
            }
            rail.Paint+=delegate(object sender,PaintEventArgs args){
                using(var line=new Pen(Tile)){
                    args.Graphics.DrawLine(line,rail.Width-1,0,rail.Width-1,rail.Height);
                    foreach(int y in new[]{212,344})args.Graphics.DrawLine(line,18,y,rail.Width-18,y);
                }
            };
            Disposed+=delegate{tips.Dispose();};
        }
        void ToggleRail(){
            profile.Change(v=>v.Compact=!slim);LayoutRail();
        }
        void LayoutRail(){
            if(railSwitch==null||wake==null)return;
            slim=profile.P.Compact||ClientSize.Width<1000;
            int w=slim?64:248;SuspendLayout();rail.Width=w;
            workspace.SetBounds(w+20,18,ClientSize.Width-w-41,ClientSize.Height-39);
            railSwitch.Left=slim?11:193;railSwitch.Text=slim?"›":"‹";
            railSwitch.AccessibleName=slim?"Expand navigation":"Collapse navigation";
            brand.Visible=brandLine.Visible=!slim;
            foreach(DeskButton b in nav){
                b.Compact=slim;b.Width=w-18;
                tips.SetToolTip(b,slim?Tr(titles[b.Destination])+"  Ctrl+"+(b.Destination+1):null);
                b.Invalidate();
            }
            foreach(var control in rail.Controls.OfType<Control>().Where(c=>c==mic||c==wake||c is Button&&c!=railSwitch&&!nav.Contains(c)))control.Visible=!slim;
            ResumeLayout();
        }
        static readonly string[] Topics={"ask talk type question কথা প্রশ্ন","remember facts তথ্য","tools workflow recipe টুল","install provider download মডেল","mic sound wake audio speaker microphone মাইক স্পিকার কণ্ঠ","usage processor ram performance monitor release logs র‍্যাম গতি","history recent search খুঁজুন","settings theme style language appearance ভাষা রং","record notes transcription লিখুন রেকর্ড"};
        internal bool MatchesPage(int i,string term){
            string corpus=titles[i]+" "+bengali[titles[i]]+" "+Topics[i];
            return term.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).All(part=>corpus.IndexOf(part,StringComparison.OrdinalIgnoreCase)>=0)
                ||term.Trim()==(i+1).ToString();
        }
        void FindView(){
            using(var dialog=new Form{Text="Alfred    /    Ctrl+K",BackColor=Ink,ForeColor=White,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(435,405),MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,KeyPreview=true}){
                var term=Field(dialog,profile.P.Bengali?"পাতা খুঁজুন":"Find a view",16,12,400,55);
                var list=new ListBox{Font=FontAt(12),ItemHeight=28,BackColor=Tile,ForeColor=White,BorderStyle=BorderStyle.None,AccessibleName="Matching views"};
                Place(dialog,list,16,83,400,262);
                Label hint=TextAt(dialog,"",16,350,403,36,10,Blue);
                int choice=-1;
                Action refresh=delegate{
                    list.BeginUpdate();
                    try{
                        list.Items.Clear();
                        foreach(int i in menuOrder)if(MatchesPage(i,term.Text))
                            list.Items.Add((i+1)+"    "+Tr(titles[i])+"     ·     Ctrl+"+(i+1));
                        if(list.Items.Count>0)list.SelectedIndex=0;
                        hint.Text=list.Items.Count>0?(profile.P.Bengali?"বাছুন ↑ ↓    খুলুন Enter    ফিরুন Esc":"↑ ↓   Select       Enter   Open       Esc   Back"):
                            (profile.P.Bengali?"কিছু মেলেনি। মাইক, ভাষা বা RAM লিখুন।":"No match. Try mic, theme or RAM.");
                    }finally{list.EndUpdate();}
                };
                Action open=delegate{if(list.SelectedItem!=null){choice=list.SelectedItem.ToString()[0]-'1';dialog.Close();}};
                term.TextChanged+=delegate{refresh();};list.DoubleClick+=delegate{open();};
                dialog.KeyDown+=delegate(object sender,KeyEventArgs e){
                    if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;open();}
                    else if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;dialog.Close();}
                    else if(term.Focused&&list.Items.Count>0&&(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down)){
                        list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.KeyCode==Keys.Up?-1:1)));e.SuppressKeyPress=true;
                    }
                };
                refresh();dialog.ShowDialog(this);if(choice>=0)View(choice);
            }
        }
    }
}
