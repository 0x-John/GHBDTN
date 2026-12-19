using System;
using System.Collections.Generic;

namespace LayoutFlow {
    // Existing dictionary words are shared; the fallback pool stores references only.
    // Temporary search candidates are not retained or written to disk.
    internal sealed class Spelling {
        readonly Dictionary<string,long> en,ru;
        readonly HashSet<string> ignored;
        readonly Orthography orthography;
        readonly Orthography englishOrthography;
        readonly List<string> commonEn=new List<string>();
        readonly TwoEditIndex russianTwoEdit;
        static readonly Dictionary<char,int> EnKeys=Keys(new[]{"qwertyuiop[]","asdfghjkl;'","zxcvbnm,."});
        static readonly Dictionary<char,int> RuKeys=Keys(new[]{"йцукенгшщзхъ","фывапролджэ","ячсмитьбю"});
        static readonly Dictionary<string,string> CommonTypos=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
            {"пожалуста","пожалуйста"},{"пожайлуста","пожалуйста"},{"пожалоста","пожалуйста"},{"пожалста","пожалуйста"},
            {"здраствуйте","здравствуйте"},{"здарствуйте","здравствуйте"},{"извените","извините"},{"спосибо","спасибо"}
        };
        internal Spelling(Dictionary<string,long> en,Dictionary<string,long> ru,HashSet<string> ignored,Orthography orthography=null,Orthography englishOrthography=null){
            this.en=en;this.ru=ru;this.ignored=ignored;this.orthography=orthography;this.englishOrthography=englishOrthography;
            foreach(var entry in en)if(entry.Value>=10000)commonEn.Add(entry.Key);
            russianTwoEdit=new TwoEditIndex();
        }
        static Dictionary<char,int> Keys(string[] rows){var keys=new Dictionary<char,int>();int[] offset={0,1,3};for(int y=0;y<3;y++)for(int x=0;x<rows[y].Length;x++)keys[rows[y][x]]=(y<<16)|(x*4+offset[y]);return keys;}
        static bool Neighbor(char a,char b,int language){
            var keys=language==0x419?RuKeys:EnKeys;int first,second;
            return keys.TryGetValue(a,out first)&&keys.TryGetValue(b,out second)&&Math.Abs((first>>16)-(second>>16))<=1&&Math.Abs((first&65535)-(second&65535))<=5;
        }
        static void Add(Dictionary<string,double> candidates,string word,double weight){double previous;if(!candidates.TryGetValue(word,out previous)||weight>previous)candidates[word]=weight;}
        internal Decision Decide(string input,int language){return Decide(input,language,true);}
        internal Decision Decide(string input,int language,bool allowTwoEdits){Decision[] choices;return Analyze(input,language,allowTwoEdits,out choices);}
        internal Decision Analyze(string input,int language,bool allowTwoEdits,out Decision[] choices){
            choices=null;
            if(language!=0x409 && language!=0x419 || string.IsNullOrEmpty(input) || input.Length>32 || ignored.Contains(input))return null;
            int end=input.Length;
            while(end>0 && ",.!?;:»\"”’)]}".IndexOf(input[end-1])>=0)end--;
            bool shortRussian=language==0x419&&allowTwoEdits&&end==3;
            if(end<4&&!shortRussian || end>24)return null;
            string word=input.Substring(0,end);if(ignored.Contains(word))return null;
            int capitals=0;
            foreach(char c in word){
                if(language==0x409 ? !(c>='a'&&c<='z'||c>='A'&&c<='Z') : !(c>='а'&&c<='я'||c>='А'&&c<='Я'||c=='ё'||c=='Ё'))return null;
                if(char.IsUpper(c))capitals++;
            }
            if(capitals>1 || capitals==1 && !char.IsUpper(word[0]))return null;
            var dictionary=language==0x419?ru:en;string lower=word.ToLowerInvariant(),best;
            if(language==0x419&&CommonTypos.TryGetValue(lower,out best)){
                if(ignored.Contains(best))return null;
                return Result(input,end,best,capitals,language);
            }
            if(dictionary.ContainsKey(lower)||(language==0x419?orthography!=null&&orthography.Preserves(lower):englishOrthography!=null&&englishOrthography.Contains(lower)))return null;
            string alphabet=language==0x419?"абвгдеёжзийклмнопрстуфхцчшщъыьэюя":"abcdefghijklmnopqrstuvwxyz";
            var candidates=new Dictionary<string,double>(StringComparer.Ordinal);
            var transpositions=new HashSet<string>(StringComparer.Ordinal);
            for(int i=0;i<lower.Length;i++){
                if(!shortRussian)Add(candidates,lower.Remove(i,1),3);
                if(i+1<lower.Length && lower[i]!=lower[i+1]){var chars=lower.ToCharArray();char c=chars[i];chars[i]=chars[i+1];chars[i+1]=c;string swapped=new string(chars);Add(candidates,swapped,8);transpositions.Add(swapped);}
                foreach(char c in alphabet)if(c!=lower[i]&&(!shortRussian||Neighbor(lower[i],c,language)))Add(candidates,lower.Substring(0,i)+c+lower.Substring(i+1),Neighbor(lower[i],c,language)?12:1);
            }
            if(!shortRussian)for(int i=0;i<=lower.Length;i++)foreach(char c in alphabet)Add(candidates,lower.Insert(i,c.ToString()),3);
            best=null;double first=0,second=0;long bestFrequency=0;
            // Russian inflected forms are individually rare in subtitle counts.
            // Long, distinctive one-edit matches can be valid without 2000 uses;
            // the confidence margin still rejects competing interpretations.
            long minimum=language==0x419&&allowTwoEdits?(lower.Length==4?20000:lower.Length==5?2000:lower.Length<=7?100:20):(lower.Length==4?20000:2000);
            if(language==0x419&&orthography!=null&&allowTwoEdits&&lower.Length>=6)minimum=10;
            // Three-letter words have many near matches: allow only a physical
            // neighbor or an adjacent swap leading to a very common valid word.
            if(shortRussian)minimum=50000;
            var ranked=new List<KeyValuePair<string,double>>();
            foreach(var candidate in candidates){
                // An explicitly protected possible target must not cause a fallback
                // to a less likely alternative for the same typo.
                if(ignored.Contains(candidate.Key))return null;
                long frequency;if(CommonTypos.ContainsKey(candidate.Key))continue;
                if(!dictionary.TryGetValue(candidate.Key,out frequency)){
                    if(language!=0x419||orthography==null||candidate.Key.Length<6||!orthography.Contains(candidate.Key))continue;
                    frequency=10;
                }
                bool validatedSwap=language==0x419&&allowTwoEdits&&lower.Length>=4&&lower.Length<=5&&transpositions.Contains(candidate.Key)&&frequency>=100&&orthography!=null&&orthography.Contains(candidate.Key);
                if(frequency<minimum&&!validatedSwap)continue;
                if(shortRussian&&(orthography==null||!orthography.Contains(candidate.Key)))continue;
                if(language==0x419&&orthography!=null&&frequency<2000&&!orthography.Contains(candidate.Key))continue;
                double score=Math.Sqrt(frequency)*candidate.Value;
                ranked.Add(new KeyValuePair<string,double>(candidate.Key,score));
                if(score>first){second=first;first=score;best=candidate.Key;bestFrequency=frequency;}else if(score>second)second=score;
            }
            bool confident=best!=null&&first>=second*4;
            // A missing letter is common in fast typing. A neighboring-key match
            // must not silently beat a well-attested insertion interpretation just
            // because its keyboard weight is larger. Keep both for explicit choice.
            var missingAlternatives=new List<string>();
            if(best!=null&&best.Length<=lower.Length){
                foreach(var candidate in ranked){long frequency;
                    if(candidate.Key.Length==lower.Length+1&&dictionary.TryGetValue(candidate.Key,out frequency)&&frequency>=10000&&bestFrequency<=frequency*20&&candidate.Value>=first/12)missingAlternatives.Add(candidate.Key);
                }
                if(missingAlternatives.Count>0)confident=false;
            }
            ranked.Sort(delegate(KeyValuePair<string,double> a,KeyValuePair<string,double> b){int c=b.Value.CompareTo(a.Value);return c!=0?c:string.CompareOrdinal(a.Key,b.Key);});
            var alternatives=new List<string>();
            // The score already incorporates physical key proximity. Offer a choice
            // only when that evidence plus frequency leaves competing candidates.
            if(!confident&&ranked.Count>=2)foreach(var candidate in ranked)if((candidate.Value>=first/4||missingAlternatives.Contains(candidate.Key))&&alternatives.Count<3)alternatives.Add(candidate.Key);
            if(alternatives.Count>=2){
                choices=new Decision[Math.Min(3,alternatives.Count)];for(int i=0;i<choices.Length;i++)choices[i]=Result(input,end,alternatives[i],capitals,language);
            }
            Decision single=confident?Result(input,end,best,capitals,language):null;double singleScore=first;
            if(confident&&bestFrequency>=2000)return single;
            if(!allowTwoEdits||lower.Length<6)return single;
            // Russian deletion signatures retrieve a small candidate set from a
            // wider validated pool; no scan of thousands of words on each key.
            best=null;first=second=0;int bestCost=0;
            var common=language==0x419?russianTwoEdit.Candidates(lower):commonEn;
            var twoRanked=new List<KeyValuePair<string,double>>();
            var previous=new int[27];var current=new int[27];var older=new int[27];
            foreach(string candidate in common){
                if(Math.Abs(candidate.Length-lower.Length)>2||candidate.Length>24||CommonTypos.ContainsKey(candidate))continue;
                int cost=Cost(lower,candidate,language,previous,current,older);if(cost>2)continue;
                if(ignored.Contains(candidate))return null;
                double score=Math.Sqrt(dictionary[candidate])/(cost*cost);
                twoRanked.Add(new KeyValuePair<string,double>(candidate,score));
                if(score>first){second=first;first=score;best=candidate;bestCost=cost;}else if(score>second)second=score;
            }
            if(single!=null){
                // Subtitle corpora also contain rare misspellings. A rare one-edit
                // form must not outrank a much stronger common two-edit correction.
                if(first<singleScore*4)return single;
                if(best==null||first<second*4)return null;
                return Result(input,end,best,capitals,language,bestCost>1);
            }
            if(best==null)return null;
            // Keep an existing one-edit chooser unless the competing winner was
            // already in the legacy high-frequency pool. Newly indexed rarer
            // words must not silently replace those existing alternatives.
            if(choices!=null&&language==0x419&&dictionary[best]<10000)return null;
            if(first<second*4){
                if(choices==null){
                    twoRanked.Sort(delegate(KeyValuePair<string,double> a,KeyValuePair<string,double> b){int n=b.Value.CompareTo(a.Value);return n!=0?n:string.CompareOrdinal(a.Key,b.Key);});
                    var offered=new List<Decision>();foreach(var candidate in twoRanked)if(candidate.Value>=first/4&&offered.Count<3)offered.Add(Result(input,end,candidate.Key,capitals,language,true));
                    if(offered.Count>=2)choices=offered.ToArray();
                }
                return null;
            }
            return Result(input,end,best,capitals,language,bestCost>1);
        }
        static Decision Result(string original,int end,string replacement,int capitals,int language,bool multiple=false){
            if(capitals==1)replacement=char.ToUpperInvariant(replacement[0])+replacement.Substring(1);
            return new Decision(original,replacement+original.Substring(end),language){MultipleEdits=multiple};
        }
        static int Cost(string a,string b,int language,int[] previous,int[] current,int[] older){
            for(int j=0;j<=b.Length;j++){previous[j]=j;older[j]=3;}
            for(int i=1;i<=a.Length;i++){
                current[0]=i;int minimum=current[0];
                for(int j=1;j<=b.Length;j++){
                    int substitution=a[i-1]==b[j-1]?0:Neighbor(a[i-1],b[j-1],language)?1:2;
                    int n=Math.Min(previous[j]+1,Math.Min(current[j-1]+1,previous[j-1]+substitution));
                    if(i>1&&j>1&&a[i-1]==b[j-2]&&a[i-2]==b[j-1])n=Math.Min(n,older[j-2]+1);
                    current[j]=n;if(n<minimum)minimum=n;
                }
                if(minimum>2)return 3;
                var temp=older;older=previous;previous=current;current=temp;
            }
            return previous[b.Length];
        }
    }
}
