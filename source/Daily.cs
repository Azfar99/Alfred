using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace Alfred {
    internal static class Daily {
        internal static Intent Parse(string raw){
            string text=(raw??"").Trim().TrimEnd('।','?','!','.');
            Match m=Regex.Match(text,@"^(latest news(?: about| on)?|news about|news on|আজকের খবর|সর্বশেষ খবর|খবর বলো|research online|research|look up|রিসার্চ করো|গবেষণা করো|ওয়েবে খুঁজে বলো|ইন্টারনেটে খুঁজে বলো)\s+(.+)$",RegexOptions.IgnoreCase);
            if(m.Success){
                string topic=m.Groups[2].Value.Trim();
                if(topic.Length>240||topic.Any(Char.IsControl))return new Intent("unknown","","Use a shorter topic.");
                bool news=Regex.IsMatch(m.Groups[1].Value,"news|খবর",RegexOptions.IgnoreCase);
                return new Intent(news?"news":"research",topic,news?"News headlines":"Web search");
            }
            m=Regex.Match(text,@"^(.{1,180}?)\s+(?:নিয়ে|নিয়ে|সম্পর্কে|এর)\s+(সর্বশেষ খবর|আজকের খবর|রিসার্চ করো|তথ্য খুঁজে বলো|খবর বলো)$");
            if(m.Success)return new Intent(m.Groups[2].Value.Contains("খবর")?"news":"research",m.Groups[1].Value,"ওয়েব তথ্য");
            if(Regex.IsMatch(text,@"^(?:please )?(?:open (?:my |the )?(?:movie|movies|film|films) folder|(?:আমার )?(?:মুভি|সিনেমা|মুভির|মুভিস|সিনেমার) ফোল্ডার(?:টা)? (?:খোলো|খুলে দাও|ওপেন করো))$",RegexOptions.IgnoreCase))
                return new Intent("movies","","Movies");
            m=Regex.Match(text,@"^(?:(?:how much )?(?:free |disk |free disk )?space(?: is)? (?:left )?(?:on|in) |check drive )([a-z])(?::)?(?: drive)?$|^([a-z])\s*ড্রাইভে (?:কত জায়গা আছে|কতটুকু জায়গা আছে|কত জায়গা খালি|কত জায়গা ফাঁকা|স্টোরেজ কত)$",RegexOptions.IgnoreCase);
            if(m.Success)return new Intent("drive",(m.Groups[1].Value+m.Groups[2].Value).ToUpperInvariant(),"Disk usage");
            return null;
        }
        internal static string Drive(string value,bool bn){
            if(!Regex.IsMatch(value,@"\A[A-Z]\z"))throw new ArgumentException("Use one drive letter.");
            var d=new DriveInfo(value+":\\");
            if(d.DriveType!=DriveType.Fixed||!d.IsReady)throw new IOException("That local drive isn't available.");
            string free=(d.AvailableFreeSpace/1073741824.0).ToString("F1"),total=(d.TotalSize/1073741824.0).ToString("F1");
            return bn?value+" ড্রাইভে "+total+" গিগাবাইটের মধ্যে "+free+" গিগাবাইট ফাঁকা।":
                "Drive "+value+" has "+free+" GiB free out of "+total+" GiB.";
        }
        internal static List<string> Movies(IEnumerable<string> bases){
            var result=new List<string>();
            foreach(string root in bases.Where(x=>!String.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase)){
                foreach(string name in new[]{"Movies","Movie","Films","Cinema","মুভি","সিনেমা"}){
                    string path=Path.Combine(root,name);
                    if(Directory.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0)
                        result.Add(path);
                }
            }
            return result;
        }
        internal static List<string> MovieLocations(){
            string videos=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            var bases=new List<string>{videos};
            foreach(DriveInfo d in DriveInfo.GetDrives()){
                if(d.DriveType!=DriveType.Fixed||!d.IsReady)continue;
                bases.Add(d.Name);
                foreach(string name in new[]{"Media","Videos","Entertainment","Downloads","Personal","Video"})
                    bases.Add(Path.Combine(d.Name,name));
            }
            return Movies(bases);
        }
        internal static string WritingPrompt(string raw){
            string prefix="Write only an editable draft in the requested language. Keep the recipient, dates and amounts as supplied. Use placeholders for missing details. Never claim delivery. Request: ";
            return raw.Length+prefix.Length<=3500?prefix+raw:raw;
        }
        internal static bool Writing(string raw){
            return Regex.IsMatch(raw,@"^(?:please )?(?:write|compose|draft|rewrite|prepare)\s+(?:an? |my |the )?(?:formal |professional |short |polite |friendly )?(?:letter|email|e-mail|reply|application|message|invitation)\b|(?:চিঠি|ইমেইল|ইমেল|আবেদনপত্র|দরখাস্ত|আমন্ত্রণপত্র).*(?:লিখে|লেখো|লিখো|তৈরি)",RegexOptions.IgnoreCase);
        }
        static string Clean(string text,int limit){
            string plain=Regex.Replace(WebUtility.HtmlDecode(text??""),@"<[^>]{1,500}>"," ");
            plain=Regex.Replace(plain,@"[\s\p{Cc}\u202a-\u202e\u2066-\u2069]+"," ").Trim();
            return plain.Length>limit?plain.Substring(0,limit)+"…":plain;
        }
        internal static string Endpoint(string topic,bool news,bool bn){
            if(news)return "https://news.google.com/rss/search?q="+Uri.EscapeDataString(topic+" when:7d")+
                    (bn?"&hl=bn&gl=BD&ceid=BD:bn":"&hl=en-US&gl=US&ceid=US:en");
            return "https://www.bing.com/search?format=rss&q="+Uri.EscapeDataString(topic)+(bn?"&setlang=bn-BD":"&setlang=en-US");
        }
        internal static string Fetch(string topic,bool news,bool bn,CancellationToken token,out string spoken){
            if(String.IsNullOrWhiteSpace(topic)||topic.Length>240||topic.Any(Char.IsControl))throw new ArgumentException("Use one short topic.");
            var request=(HttpWebRequest)WebRequest.Create(Endpoint(topic,news,bn));
            request.UserAgent="AlfredDesktop/3.1.1 (https://github.com/Azfar99/Alfred)";
            request.AllowAutoRedirect=false;request.Timeout=8500;request.ReadWriteTimeout=6500;
            request.KeepAlive=false;request.Proxy=null;request.Accept="application/rss+xml,application/xml,text/xml";
            using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(token)){
                deadline.CancelAfter(12000);
                using(deadline.Token.Register(request.Abort)){
                    try{
                        using(var response=(HttpWebResponse)request.GetResponse()){
                            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>2000000)throw new IOException("Unexpected web response.");
                            using(var stream=response.GetResponseStream())return Results(stream,news,bn,deadline.Token,out spoken);
                        }
                    }catch(WebException ex){
                        if(ex.Response!=null)ex.Response.Close();
                        token.ThrowIfCancellationRequested();throw new IOException("Search service unavailable. Please try again later.");
                    }
                }
            }
        }
        internal static string Results(Stream body,bool news,bool bn,CancellationToken token,out string spoken){
            var doc=new XmlDocument{XmlResolver=null};
            var options=new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=1900000};
            using(var reader=XmlReader.Create(body,options))doc.Load(reader);
            DateTime now=DateTime.UtcNow;
            var list=new List<string>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            spoken="";
            foreach(XmlNode row in doc.SelectNodes("/rss/channel/item")){
                token.ThrowIfCancellationRequested();
                if(row["title"]==null||row["link"]==null)continue;
                string title=Clean(row["title"].InnerText,175);
                Uri uri;
                if(!Uri.TryCreate(row["link"].InnerText,UriKind.Absolute,out uri)||uri.Scheme!="https"||
                   !String.IsNullOrEmpty(uri.UserInfo)||uri.AbsoluteUri.Length>1800||title.Length==0||!seen.Add(title))continue;
                DateTime date=DateTime.MinValue;
                bool valid=row["pubDate"]!=null&&DateTime.TryParse(row["pubDate"].InnerText,CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out date);
                string source=Clean(row["source"]==null?uri.Host:row["source"].InnerText,65);
                string desc=(!news&&row["description"]!=null)?Clean(row["description"].InnerText,270):"";
                string stamp="";
                if(news){
                    if(!valid||date>now.AddMinutes(10)||date<now.AddDays(-8))continue;
                    stamp="  ·  "+date.ToString("yyyy-MM-dd HH:mm")+" UTC";
                }
                if(list.Count==0)spoken=(bn?"প্রথম ফলাফল। ":"The first result is ")+title+". "+desc;
                list.Add((list.Count+1)+". "+title+"\n"+source+stamp+(desc==""?"":"\n"+desc)+"\n"+uri.AbsoluteUri);
                if(list.Count==3)break;
            }
            if(list.Count==0)throw new IOException(bn?"যাচাই করার মতো ফল পাইনি। আরেকটি শব্দ দিয়ে খুঁজুন।":"No usable sources returned. Try a different query.");
            return (news?"Google News":"Bing")+"   ·   "+now.ToString("yyyy-MM-dd HH:mm")+" UTC\n\n"+String.Join("\n\n",list);
        }
    }

    sealed partial class Orb {
        void Lookup(Intent intent){
            bool bn=HasBengali(lastHeard);
            bool web=intent.Kind=="news"||intent.Kind=="research";
            bool movie=intent.Kind=="movies";
            string source=intent.Kind=="news"?"Google News":"Bing";
            if(web&&!Consent((bn?"শুধু এই বিষয়টি পাঠিয়ে ফল খুঁজব? ":"Send this search topic only to ")+source+"\n"+intent.Value))return;
            if(active!=null||closing)return;
            var request=new CancellationTokenSource();var token=request.Token;
            active=request;panel.Working(true);DisposeWake();
            SetState("processing",web?"Looking up public sources…":"Looking for the requested item…");
            ThreadPool.QueueUserWorkItem(delegate{
                string display="",spoken="",problem=null,launch=null;
                try{
                    token.ThrowIfCancellationRequested();
                    if(web)display=Daily.Fetch(intent.Value,intent.Kind=="news",bn,token,out spoken);
                    else if(movie){
                        var choices=Daily.MovieLocations();
                        if(choices.Count==0)throw new IOException(bn?"পরিচিত জায়গায় মুভি ফোল্ডার পাইনি।":"No movie folder found in the known locations.");
                        if(choices.Count>1){
                            display=String.Join("\n",choices.Take(12));spoken=bn?"একাধিক ফোল্ডার পেয়েছি। তালিকাটি দেখুন।":"I found multiple folders. Check the list.";
                        }else launch=choices[0];
                    }else{
                        launch=Helpers.FindApp(intent.Value);
                        if(launch==null)throw new IOException(bn?intent.Value+" খুঁজে পাইনি।":"I couldn't find "+intent.Value+" in the Start menu.");
                    }
                }catch(Exception e){problem=e.Message;}
                Ui(delegate{
                    if(active!=request)return;
                    bool stopped=token.IsCancellationRequested;
                    active=null;request.Dispose();panel.Working(false);
                    try{
                        if(stopped){Feed("Status","Stopped");return;}
                        if(problem!=null){Feed("Status",problem);SpeakLine(problem);return;}
                        if(launch!=null){
                            if(!Consent((movie?"Open movie folder?":"Open "+intent.Value+"?")+"\n"+launch))return;
                            if(movie)Launch(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+launch+"\"");
                            else Launch(launch,null);
                            spoken=bn?(movie?"মুভি ফোল্ডার খুলছি।":intent.Value+" খুলছি।"):"Opening "+(movie?"the movie folder":intent.Value)+".";
                            display=spoken;
                        }
                        Feed(web?"Sources":"Alfred",display);panel.RecallReply(display);
                        SpeakLine(spoken);
                    }catch(Exception e){Feed("Status",e.Message);}
                    finally{if(active==null)AfterWorker();}
                });
            });
        }
    }
}
