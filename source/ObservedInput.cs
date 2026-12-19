using System;
namespace LayoutFlow {
    // Only a bounded character count and field metadata; no characters from
    // uncertified fields are retained. A count never authorizes editing by itself.
    internal sealed class ObservedInput {
        IntPtr window,focus;int epoch,stamp,count;string editorId;
        int currentLength;
        internal int CompletedLength {get;private set;}
        internal void Clear(){currentLength=CompletedLength=count=0;editorId=null;window=focus=IntPtr.Zero;}
        internal void Record(IntPtr target,IntPtr edit,int version,int now,bool space=false){
            if(target!=window||edit!=focus||version!=epoch||unchecked(now-stamp)>10000){Clear();window=target;focus=edit;epoch=version;}
            // Count key positions only. Never retain characters from an uncertified field.
            CompletedLength=space?currentLength:0;
            currentLength=space?0:Math.Min(65,currentLength+1);
            count=Math.Min(64,count+1);stamp=now;
        }
        internal void Bind(string id){if(editorId!=null&&id!=editorId){count=Math.Min(count,1);currentLength=Math.Min(currentLength,1);CompletedLength=0;}editorId=id;}
        internal static bool Verified(string word,string suffix,int length){
            return length>0&&length<=64&&word!=null&&word.Length==length&&word.EndsWith(suffix,StringComparison.Ordinal);
        }
        internal int Available(IntPtr target,IntPtr edit,int version,int now){return window==target&&focus==edit&&epoch==version&&unchecked(now-stamp)<=10000?count:0;}
    }
}
