using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Alfred {
    sealed class WelcomePanel:Panel {
        internal Image Badge;
        public WelcomePanel(){DoubleBuffered=true;ResizeRedraw=true;}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            if(Width<100||Height<90)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Rectangle area=new Rectangle(0,0,Width-1,Height-1);
            using(var path=DeskButton.Frame(area)){
                var saved=g.Save();
                g.SetClip(path,CombineMode.Intersect);
                using(var fill=new SolidBrush(Studio.Tile))g.FillRectangle(fill,area);
                int w=Math.Min(Width*4/10,390);
                var right=new Rectangle(Width-w,0,w,Height);
                using(var fade=new LinearGradientBrush(right,Studio.Tile,Studio.Ink,0f)){
                    fade.WrapMode=WrapMode.TileFlipX;g.FillRectangle(fade,right);
                }
                g.TranslateTransform(Width-w/2,Height/2);
                using(var pen=new Pen(Color.FromArgb(43,Studio.Mint),1)){
                    for(int i=0;i<10;i++){
                        g.RotateTransform(11);
                        g.DrawEllipse(pen,-112-i*5,-76-i*4,224+i*10,152+i*8);
                    }
                }
                g.ResetTransform();
                int cx=Width-w/2,cy=Height/2;
                int size=Math.Min(174,Math.Min(w-28,Height-32));
                using(var disk=new SolidBrush(Color.FromArgb(17,25,35)))
                    g.FillEllipse(disk,cx-size/2,cy-size/2,size,size);
                if(Badge!=null)g.DrawImage(Badge,cx-size/2,cy-size/2,size,size);
                g.Restore(saved);
                using(var stroke=new Pen(Color.FromArgb(52,Studio.Fog)))g.DrawPath(stroke,path);
            }
        }
    }
    sealed partial class Studio {
        WelcomePanel welcome;
        Label headline,subline,kicker;
        Button primary,secondary;
        bool NeedsModel {get{return profile.P.Model=="Local"&&!Assets.ModelReady;}}
        void BuildWelcome(Panel parent){
            welcome=new WelcomePanel{BackColor=Ink};
            Place(parent,welcome,10,55,parent.Width-28,parent.Height-253);
            Stretch(welcome,true);
            var group=new Panel{Size=new Size(435,213),BackColor=Tile};
            welcome.Controls.Add(group);
            BrandArt();
            welcome.Disposed+=delegate{if(welcome.Badge!=null)welcome.Badge.Dispose();};
            Action center=delegate{
                int w=Math.Min(welcome.Width*4/10,390);
                group.SetBounds(30,Math.Max(8,(welcome.Height-213)/2),Math.Min(480,welcome.Width-w-32),213);
            };
            welcome.SizeChanged+=delegate{center();};center();
            kicker=TextAt(group,"",0,0,370,25,9,Blue,true);
            headline=TextAt(group,"",0,27,390,56,23,White,true);
            subline=TextAt(group,"",1,85,380,60,11,Fog);
            primary=ButtonAt(group,"",0,160,170,delegate{
                if(NeedsModel)View(3);else if(!working&&Toggle!=null)Toggle();
            },true);
            secondary=ButtonAt(group,"",182,160,163,delegate{View(4);});
            secondary.BackColor=Ink;
            welcome.BringToFront();UpdateWelcome();
        }
        void BrandArt(){
            var bitmap=new Bitmap(224,224);
            using(var renderer=new OrbVisual())
            using(var g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Night);g.ScaleTransform(7,7);
                renderer.Draw(g,1.4,"idle",0,false,false);
            }
            if(welcome.Badge!=null)welcome.Badge.Dispose();
            welcome.Badge=bitmap;welcome.Invalidate();
        }
        void UpdateWelcome(){
            if(welcome==null||headline==null)return;
            bool bn=profile.P.Bengali,setup=NeedsModel;
            kicker.Text=bn?"আলফ্রেড    /    ব্যক্তিগত কর্মক্ষেত্র":"ALFRED     /     PERSONAL WORKSPACE";
            headline.Text=bn?"কী নিয়ে কাজ করব?":"At your service.";
            subline.Text=setup?
                (bn?"কমান্ড দিতে পারেন। সাধারণ প্রশ্নের জন্য লোকাল মডেল যোগ করুন।":"Commands are ready. Add local chat to answer general questions on this PC."):
                (muted?(bn?"ডাকলে শুনতে মাইক চালু করুন। একবার কিছু বলতে নিচের টক বোতাম চাপুন।":"Enable wake to say “Hello Alfred”. For a single question, press Talk below."):
                       (bn?"‘হ্যালো আলফ্রেড’ বলে একটু থামুন, অথবা সঙ্গে সঙ্গেই প্রশ্ন করুন।":"Say “Hello Alfred” and wait for my reply, or ask your question right away."));
            primary.Text=primary.AccessibleName=setup?(bn?"মডেল যোগ করুন":"Set up local chat"):Tr(muted?"Enable wake":"Pause mic");
            secondary.Text=secondary.AccessibleName=bn?"কণ্ঠ ও মাইক":"Voice settings";
            welcome.Visible=transcript.TextLength==0;
            transcript.Visible=transcript.TextLength>0;
        }
    }
}
