using System;
using System.Collections.Generic;

namespace LayoutFlow {
    // One missing separator, two exact Russian dictionary words. No document
    // context, recursive segmentation or typo-to-answer lookup table.
    internal sealed class JoinedWords {
        readonly Dictionary<string,long> words;
        readonly Orthography orthography;
        readonly HashSet<string> ignored;
        internal JoinedWords(Dictionary<string,long> words,Orthography orthography,HashSet<string> ignored){this.words=words;this.orthography=orthography;this.ignored=ignored;}
        static bool Listed(string list,string word){return list.IndexOf(" "+word+" ",StringComparison.Ordinal)>=0;}
        bool Part(string word,out long frequency){
            frequency=0;
            if(!words.TryGetValue(word,out frequency)||frequency<2000)return false;
            if(word.Length==1)return Listed(" и я в к с у о а ",word)&&frequency>=10000;
            if(word.Length==2&&!Listed(" не ни на по за до да мы ты он вы их ей её ее им ум уж ах ох эх ну же бы ли то та те ту из ко об от со во ёж ",word))return false;
            return orthography!=null&&orthography.Contains(word);
        }
        internal void Add(string word,Dictionary<string,double> candidates){
            if(word.Length<5||word.Length>24||orthography==null||orthography.Preserves(word)||ignored.Contains(word))return;
            long original;bool attested=words.TryGetValue(word,out original);if(attested&&original>=2000)return;
            // If a possible component was explicitly protected, do not silently
            // substitute a less likely split or a different spelling candidate.
            for(int i=1;i<word.Length;i++)if(ignored.Contains(word.Substring(0,i))||ignored.Contains(word.Substring(i))){candidates.Clear();return;}
            for(int i=1;i<word.Length;i++){
                string left=word.Substring(0,i),right=word.Substring(i);long a,b;
                if(!Part(left,out a)||!Part(right,out b))continue;
                // Subtitle counts include merged particles as well as rare words.
                // An attested source needs a particle boundary; arbitrary noun/verb
                // splits must not override its existing dictionary protection.
                if(attested&&!Listed(" бы ли же таки что ",right)&&!Listed(" не ни ",left))continue;
                // Score a missing separator as one insertion, with geometric
                // frequency so a single extremely common component cannot dominate.
                double score=3*Math.Sqrt(Math.Sqrt((double)a*b));
                if(right=="таки"){
                    if(Listed(" все всё так опять довольно прямо ",left))candidates[left+"-"+right]=score;
                    else {candidates[left+" "+right]=score;candidates[left+"-"+right]=score;}
                }else candidates[left+" "+right]=score;
            }
        }
        internal Decision Analyze(string input,int language,Decision existing,out Decision[] choices){
            choices=null;if(language!=0x419||string.IsNullOrEmpty(input)||input.Length>32||ignored.Contains(input))return null;
            int end=input.Length;while(end>0&&",.!?;:»\"”’)]}".IndexOf(input[end-1])>=0)end--;
            if(end<5||end>24)return null;
            string stem=input.Substring(0,end);int capitals=0;
            foreach(char c in stem){if(!(c>='а'&&c<='я'||c>='А'&&c<='Я'||c=='ё'||c=='Ё'))return null;if(char.IsUpper(c))capitals++;}
            if(capitals>1||capitals==1&&!char.IsUpper(stem[0]))return null;
            var candidates=new Dictionary<string,double>(StringComparer.Ordinal);Add(stem.ToLowerInvariant(),candidates);
            if(candidates.Count==0)return null;
            foreach(var candidate in candidates)if(ignored.Contains(candidate.Key))return null;
            var ranked=new List<KeyValuePair<string,double>>(candidates);ranked.Sort(delegate(KeyValuePair<string,double> a,KeyValuePair<string,double> b){int n=b.Value.CompareTo(a.Value);return n!=0?n:string.CompareOrdinal(a.Key,b.Key);});
            Func<string,Decision> result=delegate(string word){if(capitals==1)word=char.ToUpperInvariant(word[0])+word.Substring(1);return new Decision(input,word+input.Substring(end),language);};
            if(existing!=null){
                // A deleted edge letter can instead be a complete one-letter word
                // separated by a missing space. Preserve both interpretations.
                string lower=stem.ToLowerInvariant(),target=existing.Replacement;
                if(input.Length>end){if(!target.EndsWith(input.Substring(end),StringComparison.Ordinal))return null;target=target.Substring(0,target.Length-input.Length+end);}
                target=target.ToLowerInvariant();
                if(target.Length!=lower.Length-1||target!=lower.Substring(1)&&target!=lower.Substring(0,lower.Length-1))return null;
                string split=null;
                foreach(var candidate in ranked){string[] parts=candidate.Key.Split(' ');if(parts.Length==2&&(parts[0].Length==1&&parts[1]==target||parts[1].Length==1&&parts[0]==target)){split=candidate.Key;break;}}
                if(split==null)return null;choices=new[]{result(split),existing};return null;
            }
            if(ranked.Count==1||ranked[0].Value>=ranked[1].Value*4)return result(ranked[0].Key);
            var alternatives=new List<Decision>();foreach(var candidate in ranked)if(candidate.Value>=ranked[0].Value/4&&alternatives.Count<3)alternatives.Add(result(candidate.Key));
            if(alternatives.Count>=2)choices=alternatives.ToArray();return null;
        }
    }
}
