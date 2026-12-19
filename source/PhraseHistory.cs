using System;
using System.Collections.Generic;
namespace LayoutFlow {
    // At most three complete words observed in this field; cleared by navigation/focus/undo.
    // Nothing is read back from a document or written to disk.
    internal sealed class PhraseHistory {
        sealed class Word {internal string Text;internal int Language;}
        readonly List<Word> words=new List<Word>();
        internal void Clear(){words.Clear();}
        internal void Remember(Engine engine,string text,int language,bool complete){
            if(!complete||string.IsNullOrEmpty(text)||engine.ForContext(text,language)==null){Clear();return;}
            if(words.Count>0&&words[words.Count-1].Language!=language)Clear();
            words.Add(new Word {Text=text,Language=language});while(words.Count>3)words.RemoveAt(0);
        }
        internal Decision Expand(Engine engine,Decision current,int sourceLanguage,out int previousWords){
            previousWords=0;string original=current.Original,replacement=current.Replacement;
            for(int i=words.Count-1;i>=0;i--){
                var word=words[i];if(word.Language!=sourceLanguage)break;
                var mapped=engine.ForContext(word.Text,sourceLanguage);if(mapped==null||mapped.Language!=current.Language)break;
                original=word.Text+" "+original;replacement=mapped.Replacement+" "+replacement;previousWords++;
            }
            Clear();return new Decision(original,replacement,current.Language);
        }
        internal static Decision ExpandVerified(Engine engine,Decision current,int sourceLanguage,string context,out int previousWords){
            previousWords=0;
            if(context==null||!context.EndsWith(" "+current.Original,StringComparison.Ordinal))return current;
            string[] words=context.Substring(0,context.Length-current.Original.Length-1).Split(' ');
            string original=current.Original,replacement=current.Replacement;
            for(int i=words.Length-1;i>=0&&previousWords<3;i--){
                var mapped=engine.ForContext(words[i],sourceLanguage);
                if(mapped==null||mapped.Language!=current.Language)break;
                original=words[i]+" "+original;replacement=mapped.Replacement+" "+replacement;previousWords++;
            }
            return new Decision(original,replacement,current.Language);
        }
    }
}
