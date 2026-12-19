using System;
namespace LayoutFlow {
    internal static class CaretWord {
        // At most 65 characters before the caret and one after it, read only in
        // a freshly certified editable field. Never reconstruct a partial suffix.
        internal static bool TokenCharacter(char value,bool allowDigits){return Engine.IsTokenCharacter(value)||allowDigits&&value>='0'&&value<='9';}
        internal static string Parse(string before,bool startsAtDocument,string after,bool allowDigits=false){
            if(string.IsNullOrEmpty(before)||after.Length>0&&!char.IsWhiteSpace(after[0]))return null;
            int start=before.Length;while(start>0&&!char.IsWhiteSpace(before[start-1]))start--;
            if(start==before.Length||start==0&&!startsAtDocument||before.Length-start>64)return null;
            string word=before.Substring(start);foreach(char c in word)if(!TokenCharacter(c,allowDigits))return null;
            return word;
        }
        internal static string Context(string before,bool startsAtDocument,string after,string expected,int observed){
            if(observed<=expected.Length||observed>64||Parse(before,startsAtDocument,after)!=expected)return null;
            int start=before.Length-expected.Length,minimum=Math.Max(0,before.Length-observed);
            for(int words=0;words<3;words++){
                if(start<=minimum||before[start-1]!=' ')break;
                int end=start-1,previous=end;while(previous>minimum&&before[previous-1]!=' '&&!char.IsWhiteSpace(before[previous-1]))previous--;
                if(previous==end||previous==0&&!startsAtDocument||previous>0&&!char.IsWhiteSpace(before[previous-1]))break;
                string word=before.Substring(previous,end-previous);bool token=true;foreach(char c in word)if(!Engine.IsTokenCharacter(c)){token=false;break;}
                if(!token)break;start=previous;
            }
            return start==before.Length-expected.Length?null:before.Substring(start);
        }
        internal static string ResolveContext(string before,bool startsAtDocument,string after,string expected,int observed){
            // The current word is already visible and verified. No eligible older
            // word is a completed result, not a reason to wait out the UIA deadline.
            if(Parse(before,startsAtDocument,after)!=expected)return null;
            return Context(before,startsAtDocument,after,expected,observed)??expected;
        }
    }
}
