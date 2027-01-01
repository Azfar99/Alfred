using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Alfred {
    sealed partial class Studio {
        Panel welcome;
        PictureBox art;
        Label headline,subline;
        Button primary,secondary;
        bool NeedsModel {get{return profile.P.Model=="Local"&&!Assets.ModelReady;}}
        void BuildWelcome(Panel parent){
            welcome=new Panel{BackColor=Ink};
            Place(parent,welcome,10,55,parent.Width-28,parent.Height-253);
            Stretch(welcome,true);
            var group=new Panel{Size=new Size(590,190)};
            welcome.Controls.Add(group);
            Action center=delegate{group.Location=new Point(Math.Max(0,(welcome.Width-group.Width)/2),Math.Max(0,(welcome.Height-group.Height)/2));};
            welcome.SizeChanged+=delegate{center();};center();
            art=new PictureBox{BackColor=Ink,AccessibleName="Alfred",SizeMode=PictureBoxSizeMode.Zoom};
            art.Size=new Size(166,166);BrandArt();art.Disposed+=delegate{if(art.Image!=null)art.Image.Dispose();};
            Place(group,art,0,10,166,166);
            headline=TextAt(group,"",194,13,392,52,20,White,true);
            if(!profile.P.Bengali)headline.Font=new Font("Georgia",22);
            subline=TextAt(group,"",196,68,384,54,10.5f,Fog);
            primary=ButtonAt(group,"",197,135,171,delegate{
                if(NeedsModel)View(3);else if(!working)Listen();
            },true);
            secondary=ButtonAt(group,"",380,135,155,delegate{View(6);});
            welcome.BringToFront();UpdateWelcome();
        }
        void BrandArt(){
            var bitmap=new Bitmap(320,320);
            using(var renderer=new OrbVisual())
            using(var g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(10,10);
                renderer.Draw(g,1.4,"idle",0,false,false);
            }
            if(art.Image!=null)art.Image.Dispose();art.Image=bitmap;
            art.BackColor=Ink.GetBrightness()>.6f?Color.FromArgb(28,27,24):Ink;
            using(var ring=new GraphicsPath()){
                ring.AddEllipse(0,0,art.Width,art.Height);
                var previous=art.Region;art.Region=new Region(ring);if(previous!=null)previous.Dispose();
            }
        }
        void UpdateWelcome(){
            if(welcome==null)return;
            bool bn=profile.P.Bengali, setup=NeedsModel;
            headline.Text=bn?"কী নিয়ে কাজ করব?":"How may I help?";
            subline.Text=setup
                ?(bn?"এখনই কমান্ড দিতে পারেন। ব্যক্তিগত চ্যাটের জন্য লোকাল মডেল যোগ করুন।":"Commands are ready. Set up local chat to ask general questions without an API key.")
                :(bn?"বাংলা বা ইংরেজিতে লিখুন। প্রশ্ন হিসেবে পাঠাতে শুরুতে ? দিন।":"Ask in English or বাংলা. Start with ? to treat your message as a question.");
            primary.Text=primary.AccessibleName=setup?(bn?"মডেল যোগ করুন":"Set up local chat"):(bn?"কথা বলুন":"Push to talk");
            secondary.Text=secondary.AccessibleName=bn?"সংরক্ষিত আলাপ":"Saved chats";
            welcome.Visible=transcript.TextLength==0;
            transcript.Visible=transcript.TextLength>0;
        }
    }
}
