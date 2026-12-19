using System;
using System.Collections.Generic;
namespace LayoutFlow {
    internal sealed class SessionCorrections {
        readonly HashSet<string> rejected=new HashSet<string>(StringComparer.Ordinal);
        readonly Queue<string> order=new Queue<string>();
        static string Normalize(string value){return value.TrimEnd(" ,.!?;:»\"”’)]}".ToCharArray()).ToLowerInvariant();}
        static string Key(Decision d,int language){return language+"\n"+Normalize(d.Original)+"\n"+Normalize(d.Replacement);}
        internal void Reject(Decision d,int language){if(d==null)return;string key=Key(d,language);if(rejected.Add(key))order.Enqueue(key);while(order.Count>128)rejected.Remove(order.Dequeue());}
        internal bool Contains(Decision d,int language){return d!=null&&rejected.Contains(Key(d,language));}
        internal void Clear(){rejected.Clear();order.Clear();}
        internal int Count {get{return rejected.Count;}}
    }
}
