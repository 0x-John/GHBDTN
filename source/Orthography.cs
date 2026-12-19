using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Collections.Generic;
namespace LayoutFlow {
    // Exact membership in a compiled Russian suffix dictionary. No statistical
    // model, generated text, network access, or per-word string objects in RAM.
    internal sealed class Orthography {
        readonly string alphabet;
        readonly byte[] data;
        readonly int edges,root;
        readonly HashSet<string> supplement=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly string[] ReflexiveEndings={"ет","ёт","ит","ут","ют","ат","ят","ешь","ишь","ем","ём","им","ете","ёте","ите","ть","ти","л","ла","ли","ло","й","йте","ю","у"};
        internal Orthography(bool english=false){
            alphabet=english?"abcdefghijklmnopqrstuvwxyz":"абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
            using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream(english?"en-valid.dawg.gz":"ru-valid.dawg.gz"))using(var zip=new GZipStream(resource,CompressionMode.Decompress))using(var memory=new MemoryStream()){
                zip.CopyTo(memory);data=memory.ToArray();
            }
            if(data.Length<20||Encoding.ASCII.GetString(data,0,8)!="LFDAWG01")throw new InvalidDataException("Invalid orthography dictionary");
            int nodes=Read(8),count=Read(12);root=Read(16);edges=20+nodes*5;
            if(nodes<=0||root>=nodes||edges+(long)count*5!=data.Length)throw new InvalidDataException("Invalid orthography index");
            if(!english)using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("ru-tech.lex"))using(var reader=new StreamReader(resource,Encoding.UTF8)){
                string line;while((line=reader.ReadLine())!=null){if(line.Length<3||line[0]=='#')continue;string word=line.Substring(2).Trim();supplement.Add(word);
                    string stem=word;string endings="";
                    switch(line[0]){
                        case 'N':endings="а у ом е "+("гкхжчшщ".IndexOf(word[word.Length-1])>=0?"и":"ы")+" ов ам ами ах";break;
                        case 'F':stem=word.Substring(0,word.Length-1);endings="а "+("гкхжчшщ".IndexOf(stem[stem.Length-1])>=0?"и":"ы")+" е у ой ою ам ами ах";break;
                        case 'J':stem=word.Substring(0,word.Length-1);endings="я ю ем е и ев ям ями ях";break;
                        case 'I':stem=word.Substring(0,word.Length-1);endings="и ю ей ею й ям ями ях";break;
                        case 'A':if(word.EndsWith("ать",StringComparison.Ordinal)){stem=word.Substring(0,word.Length-2);endings="ю ешь ет ем ете ют л ла ли ло й йте ть";}else if(word.EndsWith("ить",StringComparison.Ordinal)){stem=word.Substring(0,word.Length-3);endings="ю ишь ит им ите ят ил ила или ило и ить";}break;
                        case 'V':stem=word.Substring(0,word.Length-5)+"у";endings="ю ешь ет ем ете ют й йте";string past=word.Substring(0,word.Length-2);foreach(string ending in new[]{"л","ла","ли","ло","н","на","ны","но"})supplement.Add(past+ending);break;
                    }
                    foreach(string ending in endings.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))supplement.Add(stem+ending);
                }
            }
        }
        int Read(int offset){return BitConverter.ToInt32(data,offset);}
        internal bool Preserves(string word){
            if(Contains(word))return true;
            // Some legacy sources omit reflexive conjugations. A recognized
            // verb-shaped base is sufficient to preserve user input, never to
            // generate an automatic replacement for another word.
            int reflexive=word.EndsWith("ся",StringComparison.Ordinal)||word.EndsWith("сь",StringComparison.Ordinal)?2:0;
            if(reflexive>0&&word.Length>=6){
                string stem=word.Substring(0,word.Length-reflexive);
                foreach(string ending in ReflexiveEndings)if(stem.EndsWith(ending,StringComparison.Ordinal)&&(supplement.Contains(stem)||ContainsCore(stem)))return true;
            }
            return false;
        }
        internal bool Contains(string word){
            if(supplement.Contains(word))return true;
            // Regular adverbs absent from some noun-oriented spelling lexicons.
            if(word.Length>4&&word.EndsWith("но",StringComparison.Ordinal)&&ContainsCore(word.Substring(0,word.Length-1)+"ый"))return true;
            return ContainsCore(word);
        }
        internal bool Protected(string word){return supplement.Contains(word);}
        bool ContainsCore(string word){
            int node=root;
            for(int i=0;i<word.Length;i++){
                int letter=alphabet.IndexOf(char.ToLowerInvariant(word[i]));if(letter<0)return false;
                int position=20+node*5,start=Read(position),count=data[position+4]&127,low=0,high=count-1,next=-1;
                while(low<=high){int middle=(low+high)/2,edge=edges+(start+middle)*5,value=data[edge];if(value==letter){next=Read(edge+1);break;}if(value<letter)low=middle+1;else high=middle-1;}
                if(next<0)return false;node=next;
            }
            return (data[20+node*5+4]&128)!=0;
        }
    }
}
