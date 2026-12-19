using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace LayoutFlow {
    public sealed class Decision {
        public string Original, Replacement;
        public int Language;
        internal bool MultipleEdits;
        public Decision(string original, string replacement, int language) {
            Original = original; Replacement = replacement; Language = language;
        }
    }

    public sealed class Engine {
        const string English = "`qwertyuiop[]asdfghjkl;'zxcvbnm,./~QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>?";
        const string Russian = "ёйцукенгшщзхъфывапролджэячсмитьбю.ЁЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮ,";
        readonly Dictionary<string, long> en = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, long> ru = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        readonly Spelling spelling;
        readonly Orthography orthography;
        readonly Orthography englishOrthography;
        readonly JoinedWords joined;
        public bool SpellingEnabled = true;
        internal bool LayoutEnabled=true;
        internal PersonalLexicon Vocabulary;
        bool Personal(string input){return Vocabulary!=null&&Vocabulary.Contains(input);}
        internal void ObserveWord(string word,int language,bool noSuggestion){
            if(Vocabulary==null)return;
            if(!noSuggestion||!SpellingEnabled||!PersonalLexicon.AutomaticWord(word)||Personal(word)){Vocabulary.Separate();return;}
            string stem=word.TrimEnd(",.!?;:»\"”’)]}".ToCharArray()).ToLowerInvariant();
            if((language==0x419?ru:en).ContainsKey(stem)||(language==0x419?orthography.Preserves(stem):englishOrthography.Contains(stem))||Ignored.Contains(stem)||Candidate(word,language,true)!=null){Vocabulary.Separate();return;}
            Decision[] alternatives;if(spelling.Analyze(word,language,true,out alternatives)!=null||alternatives!=null){Vocabulary.Separate();return;}
            Vocabulary.Observe(word);
        }
        readonly SessionCorrections session=new SessionCorrections();
        internal void ResetSession(){session.Clear();}
        internal void RejectCorrection(Decision d,int language){
            session.Reject(d,language);if(d==null||d.Language==language)return;
            string[] original=d.Original.Split(' '),replacement=d.Replacement.Split(' ');
            if(original.Length!=replacement.Length||original.Length<2)return;
            for(int i=0;i<original.Length;i++)session.Reject(new Decision(original[i],replacement[i],d.Language),language);
        }
        public readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public int EnglishCount { get { return en.Count; } }
        public int RussianCount { get { return ru.Count; } }

        public Engine() {
            Load("en.txt.gz", en); Load("ru.txt.gz", ru);
            foreach (string s in "github gitlab vscode typescript javascript python windows linux macos codex chatgpt openai npm npx pip dotnet nuget docker kubectl localhost sql css html http https json xml api utf png jpg jpeg pdf txt exe dll cs ru en js ts py md readme winforms wpf sql npm async await return const var let null true false class public private protected namespace using import export function string bool int console writeline layoutflow".Split(' '))
                en[s] = 100000;
            using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("en-tech.lex"))using(var reader=new StreamReader(resource,Encoding.UTF8)){
                string line;while((line=reader.ReadLine())!=null){if(line.StartsWith("#",StringComparison.Ordinal))continue;foreach(string word in line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries))en[word]=100000;}
            }
            orthography=new Orthography();englishOrthography=new Orthography(true);spelling=new Spelling(en,ru,Ignored,orthography,englishOrthography);joined=new JoinedWords(ru,orthography,Ignored);
        }
        static void Load(string name, Dictionary<string, long> destination) {
            using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
                if (resource == null) throw new FileNotFoundException("Missing dictionary: " + name);
                using (var zipped = new GZipStream(resource, CompressionMode.Decompress))
                using (var reader = new StreamReader(zipped, Encoding.UTF8)) {
                    string line;
                    while ((line = reader.ReadLine()) != null) {
                        int space = line.LastIndexOf(' '); long frequency;
                        if (space > 0 && long.TryParse(line.Substring(space + 1), out frequency)) {
                            string word = line.Substring(0, space);
                            if (IsLetters(word)) destination[word] = frequency;
                        }
                    }
                }
            }
        }
        static bool IsLetters(string s) {
            foreach (char c in s) if (!char.IsLetter(c)) return false;
            return s.Length > 0;
        }
        public static bool IsTokenCharacter(char c) {
            return char.IsLetter(c) || c=='!' || English.IndexOf(c) >= 0 || Russian.IndexOf(c) >= 0;
        }
        public static string Map(string input, int sourceLanguage) {
            string from = sourceLanguage == 0x419 ? Russian : English;
            string to = sourceLanguage == 0x419 ? English : Russian;
            var result = new StringBuilder();
            foreach (char c in input) {
                int index = from.IndexOf(c);
                result.Append(index < 0 ? c : to[index]);
            }
            return result.ToString();
        }
        const string RussianShort=" не ни на по за до да мы ты он вы их ей её ее им ум уж ах ох эх ну же бы ли то та те ту из ко об от со во ёж ";
        const string RealEnglishShort=" a i an am as at be by do go he hi if in is it me my no of oh ok on or ox so to up us we and are but can did for get got had has her him his how let may new nor not now off old one our out own per put ran run say see set she sir six ten the too top try two use via was way who why won yes yet you ";
        static bool Listed(string words,string word){return words.IndexOf(" "+word.ToLowerInvariant()+" ",StringComparison.Ordinal)>=0;}
        public Decision Decide(string input,int sourceLanguage){var d=LayoutEnabled?Candidate(input,sourceLanguage,false):null;return session.Contains(d,sourceLanguage)?null:d;}
        public Decision CorrectTypo(string input,int language){return SpellingEnabled&&!Personal(input)?spelling.Decide(input,language):null;}
        internal Decision CompleteWord(string input,int language,out bool spellingOnly){
            Decision[] choices;return CompleteWord(input,language,out spellingOnly,out choices);
        }
        internal Decision CompleteWord(string input,int language,out bool spellingOnly,out Decision[] choices){
            choices=null;if(Personal(input)){spellingOnly=false;return null;}
            var decision=Decide(input,language);spellingOnly=false;
            if(decision==null&&SpellingEnabled){decision=spelling.Analyze(input,language,true,out choices);spellingOnly=decision!=null;}
            bool distant=decision!=null&&decision.MultipleEdits||choices!=null&&Array.TrueForAll(choices,delegate(Decision d){return d.MultipleEdits;});
            if(SpellingEnabled&&(decision==null&&choices==null||spellingOnly||distant)){
                Decision[] joinedChoices;var separated=joined.Analyze(input,language,distant?null:decision,out joinedChoices);
                if(joinedChoices!=null){decision=null;choices=joinedChoices;spellingOnly=false;}
                else if(separated!=null){decision=separated;spellingOnly=true;}
            }
            if(decision==null&&choices==null&&SpellingEnabled&&LayoutEnabled&&CanCombine(input,language)){
                int targetLanguage=language==0x419?0x409:0x419;
                var mapped=spelling.Decide(Map(input,language),targetLanguage,false);
                if(mapped!=null)decision=new Decision(input,mapped.Replacement,targetLanguage);
            }
            if(session.Contains(decision,language))decision=null;
            if(choices!=null){choices=Array.FindAll(choices,delegate(Decision d){return !session.Contains(d,language);});if(choices.Length==0)choices=null;}
            if(decision!=null)choices=null;
            return decision;
        }
        bool CanCombine(string input,int language){
            if(language!=0x409&&language!=0x419||string.IsNullOrEmpty(input)||input.Length<4||input.Length>32||Ignored.Contains(input))return false;
            foreach(char c in input){if(char.IsDigit(c)||c=='_'||c=='@'||c=='\\'||c=='-'||c=='='||c=='/'||c==':')return false;if(char.IsLetter(c)&&(language==0x409?c>127:c<128))return false;}
            int end=input.Length;while(end>0&&!char.IsLetter(input[end-1]))end--;
            string stem=input.Substring(0,end);
            return !Ignored.Contains(stem)&&!(language==0x419?ru:en).ContainsKey(stem)&&!(language==0x419?orthography.Preserves(stem):englishOrthography.Contains(stem));
        }
        internal Decision ForContext(string input,int sourceLanguage){var d=LayoutEnabled?Candidate(input,sourceLanguage,true):null;return session.Contains(d,sourceLanguage)?null:d;}
        Decision Candidate(string input,int sourceLanguage,bool context){
            if(sourceLanguage!=0x409 && sourceLanguage!=0x419)return null;
            if(string.IsNullOrEmpty(input)||input.Length>64||Ignored.Contains(input)||Personal(input))return null;
            foreach(char c in input){
                if(char.IsDigit(c)||c=='_'||c=='@'||c=='\\'||c=='-'||c=='=')return null;
                if(char.IsLetter(c)&&(sourceLanguage==0x409?c>127:c<128))return null;
            }
            var source=sourceLanguage==0x419?ru:en;var target=sourceLanguage==0x419?en:ru;
            int language=sourceLanguage==0x419?0x409:0x419;
            string mapped=Map(input,sourceLanguage);long frequency;
            if(Accept(mapped,target,language,context,out frequency)&&MaySwitch(input,mapped,source,frequency,sourceLanguage,context))return new Decision(input,mapped,language);
            int end=input.Length;
            while(end>0&&!char.IsLetter(input[end-1])){
                end--;string stem=input.Substring(0,end);if(Ignored.Contains(stem))return null;
                string other=Map(stem,sourceLanguage);
                if(Accept(other,target,language,context,out frequency)&&MaySwitch(stem,other,source,frequency,sourceLanguage,context))return new Decision(input,other+input.Substring(end),language);
            }
            return null;
        }
        bool MaySwitch(string original,string mapped,Dictionary<string,long> source,long targetFrequency,int sourceLanguage,bool context){
            if(sourceLanguage==0x419&&orthography.Protected(original))return false;
            if(original.Length<=3&&original.ToUpperInvariant()==original&&original.ToLowerInvariant()!=original)return false;
            if(sourceLanguage==0x409&&original.Length>=4&&englishOrthography.Contains(original))return false;
            long attested;
            if(sourceLanguage==0x419&&orthography.Preserves(original)&&(targetFrequency<100000||source.TryGetValue(original,out attested)&&attested>=100))return false;
            long sourceFrequency;if(!source.TryGetValue(original,out sourceFrequency))return true;
            if(original.Length<=3 && original.ToUpperInvariant()==original && original.ToLowerInvariant()!=original)return false;
            if(sourceLanguage==0x409 && Listed(RealEnglishShort,original))return false;
            // Subtitle dictionaries contain "ns", "lf", "ds", etc. A weak abbreviation
            // must not block a vastly more common Russian pronoun/particle.
            if(original.Length<=3 && targetFrequency>=20000 && targetFrequency>=sourceFrequency*20)return true;
            if(sourceLanguage==0x409 && original.Length==2 && targetFrequency>=10000 && targetFrequency>=sourceFrequency*3)return true;
            if(sourceLanguage==0x419 && targetFrequency>=100000 && targetFrequency>=sourceFrequency*100)return true;
            return context && targetFrequency>=sourceFrequency*2;
        }
        static bool Accept(string word,Dictionary<string,long> target,int language,bool context,out long frequency){
            frequency=0;if(!IsLetters(word)||!target.TryGetValue(word,out frequency))return false;
            if(word.Length>=4)return frequency>=10;
            if(word.Length==3)return frequency>=100;
            if(word.Length==2)return frequency>=1000 && (language==0x419?Listed(RussianShort,word):Listed(RealEnglishShort,word));
            return context && frequency>=10000 && (language==0x419?Listed(" и я в к с у о а ",word):Listed(" a i ",word));
        }
    }
}
