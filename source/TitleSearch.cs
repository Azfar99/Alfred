using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Alfred {
    // Private titles never enter the persistent full-text index. A search lives for one page.
    static class TitleSearch {
        static readonly string[] Concepts={
            "meeting meetings appointment conference সভা মিটিং বৈঠক",
            "work job কাজ চাকরি","study lesson পড়া পড়া পড়াশোনা শিক্ষা",
            "travel trip journey ভ্রমণ সফর","money budget expense খরচ বাজেট টাকা",
            "project projects প্রকল্প প্রজেক্ট","code programming coding কোড প্রোগ্রামিং",
            "music song songs গান সংগীত","voice speech audio কণ্ঠ ভয়েস ভয়েস",
            "food recipe খাবার রান্না","home house বাসা বাড়ি বাড়ি","time clock সময় সময় ঘড়ি",
            "health doctor medicine স্বাস্থ্য ডাক্তার চিকিৎসা","note notes নোট","file files ফাইল"
        };
        static readonly Dictionary<string,int> Lexicon=Build();
        static Dictionary<string,int> Build(){
            var words=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<Concepts.Length;i++)foreach(var w in Concepts[i].Split(' '))words[w.Normalize()]=i;
            return words;
        }
        internal static string[] Terms(string text){
            return Regex.Matches(text.Normalize(),@"[\p{L}\p{M}\p{Nd}]+").Cast<Match>()
                .Select(m=>m.Value).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToArray();
        }
        static double[] Vector(string[] words){
            var v=new double[Concepts.Length];int k;
            foreach(string word in words)if(Lexicon.TryGetValue(word,out k))v[k]=1;
            return v;
        }
        static double Cosine(double[] a,double[] b){
            double dot=0,na=0,nb=0;
            for(int i=0;i<a.Length;i++){dot+=a[i]*b[i];na+=a[i]*a[i];nb+=b[i]*b[i];}
            return dot==0?0:dot/Math.Sqrt(na*nb);
        }
        internal static List<Record> Match(List<Record> page,string query,CancellationToken cancel){
            var words=Terms(query);
            if(words.Length==0)return new List<Record>();
            var vector=Vector(words);
            var lexical=new Dictionary<int,double>();
            using(var index=new Sql(":memory:")){
                bool fts=true;
                try{index.Rows("CREATE VIRTUAL TABLE titles USING fts5(body,tokenize='unicode61 categories ''L* N* Co M*''')");}
                catch(IOException){fts=false;}
                if(fts){
                    for(int i=0;i<page.Count;i++){
                        cancel.ThrowIfCancellationRequested();
                        index.Rows("INSERT INTO titles(rowid,body) VALUES(?,?)",(i+1).ToString(),page[i].Title.Normalize());
                    }
                    string expression=String.Join(" OR ",words.Select(w=>"\""+w+"\"*"));
                    int rank=0;
                    foreach(var row in index.Rows("SELECT rowid FROM titles WHERE titles MATCH ? ORDER BY bm25(titles),rowid",expression))
                        lexical[Int32.Parse(row[0])-1]=1.0/(1+rank++);
                }
            }
            var results=new List<KeyValuePair<Record,double>>();
            for(int i=0;i<page.Count;i++){
                cancel.ThrowIfCancellationRequested();
                var title=page[i].Title;double score;
                lexical.TryGetValue(i,out score);
                if(title.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0)score+=2;
                score+=0.65*Cosine(vector,Vector(Terms(title)));
                if(score>0)results.Add(new KeyValuePair<Record,double>(page[i],score));
            }
            return results.OrderByDescending(r=>r.Value).Select(r=>r.Key).ToList();
        }
    }
}
