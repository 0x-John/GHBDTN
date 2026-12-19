using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
namespace LayoutFlow {
    internal sealed class PersonalLexicon : IDisposable {
        internal sealed class Entry {internal string Word,Kind;internal int Count;}
        readonly object gate=new object(),io=new object();
        readonly Dictionary<string,Entry> entries=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
        readonly string path;
        readonly Timer timer;
        string last="";bool disposed;
        internal volatile string LastError;
        internal bool Enabled=true;
        internal PersonalLexicon(string path){this.path=path;Load();timer=new Timer(delegate{Flush();},null,Timeout.Infinite,Timeout.Infinite);}
        static string Key(string value){return (value??"").Trim().TrimEnd(",.!?;:»\"”’)]}".ToCharArray()).ToLowerInvariant();}
        internal static bool AutomaticWord(string value){
            if(string.IsNullOrEmpty(value))return false;string word=Key(value);if(word.Length<4||word.Length>24)return false;
            int repeat=0;char previous='\0';foreach(char c in word){repeat=c==previous?repeat+1:1;previous=c;if(repeat>=4)return false;}
            int script=0,capitals=0;foreach(char c in value.TrimEnd(",.!?;:»\"”’)]}".ToCharArray())){if(char.IsUpper(c))capitals++;int next=c>='a'&&c<='z'||c>='A'&&c<='Z'?1:c>='а'&&c<='я'||c>='А'&&c<='Я'||c=='ё'||c=='Ё'?2:0;if(next==0||script!=0&&script!=next)return false;script=next;}
            return capitals<=1&&(capitals==0||char.IsUpper(value[0]));
        }
        internal bool Contains(string word){lock(gate){Entry e;return entries.TryGetValue(Key(word),out e)&&e.Kind!="P";}}
        internal void Separate(){lock(gate)last="";}
        internal void Observe(string word){
            if(!Enabled||!AutomaticWord(word))return;word=Key(word);
            lock(gate){if(disposed||word==last)return;last=word;Entry e;if(!entries.TryGetValue(word,out e)){if(!MakeRoom())return;e=new Entry{Word=word,Kind="P"};entries[word]=e;}if(e.Kind!="P")return;e.Count=Math.Min(3,e.Count+1);if(e.Count>=3)e.Kind="A";Schedule();}
        }
        internal bool Add(string word){word=Key(word);if(word.Length<1||word.Length>64||word.IndexOfAny(new[]{' ','\t','\r','\n'})>=0)return false;lock(gate){if(disposed||!entries.ContainsKey(word)&&!MakeRoom())return false;entries[word]=new Entry{Word=word,Kind="M",Count=3};Schedule();}return true;}
        // Confirm only a current learning entry. A stale selection must never evict another word.
        internal bool ConfirmPending(string word){
            lock(gate){
                Entry entry;
                if(disposed||!entries.TryGetValue(word,out entry)||entry.Kind!="P")return false;
                entry.Kind="M";entry.Count=3;Schedule();return true;
            }
        }
        bool MakeRoom(){if(entries.Count<2000)return true;Entry discard=null;foreach(var entry in entries.Values)if(entry.Kind=="P"&&(discard==null||entry.Count<discard.Count))discard=entry;if(discard==null)return false;entries.Remove(discard.Word);return true;}
        internal void Remove(string word){lock(gate){entries.Remove(Key(word));Schedule();}}
        internal void Clear(){lock(gate){entries.Clear();last="";Schedule();}}
        internal List<Entry> Snapshot(){lock(gate){var result=new List<Entry>();foreach(var e in entries.Values)result.Add(new Entry{Word=e.Word,Kind=e.Kind,Count=e.Count});result.Sort(delegate(Entry a,Entry b){return string.Compare(a.Word,b.Word,StringComparison.OrdinalIgnoreCase);});return result;}}
        void Schedule(){if(path!=null&&!disposed)timer.Change(600,Timeout.Infinite);}
        void Load(){if(path==null||!File.Exists(path))return;try{if(new FileInfo(path).Length>2*1024*1024)return;foreach(string line in File.ReadAllLines(path)){var p=line.Split('\t');int count;if(p.Length!=3||!int.TryParse(p[0],out count)||p[1]!="P"&&p[1]!="A"&&p[1]!="M")continue;string word=Key(p[2]);if(word.Length==0||word.Length>64||word.IndexOf(' ')>=0||entries.Count>=2000)continue;entries[word]=new Entry{Word=word,Kind=p[1],Count=Math.Max(0,Math.Min(3,count))};}}catch(Exception e){LastError=e.Message;}}
        internal void Export(string target){var lines=new List<string>{"# GHBDTN personal vocabulary v1"};foreach(var e in Snapshot())lines.Add(e.Count+"\t"+e.Kind+"\t"+e.Word);File.WriteAllLines(target,lines,Encoding.UTF8);}
        internal void Import(string source){if(new FileInfo(source).Length>2*1024*1024)throw new IOException("Список слишком большой (максимум 2 МиБ).");foreach(string line in File.ReadAllLines(source)){if(line.StartsWith("#"))continue;var p=line.Split('\t');if(p.Length==3){if(p[1]=="P")continue;Add(p[2]);}else Add(line);}}
        internal void Flush(){if(path==null)return;lock(io){try{var lines=new List<string>();foreach(var e in Snapshot())lines.Add(e.Count+"\t"+e.Kind+"\t"+e.Word);SettingsStore.Write(Path.GetDirectoryName(path),Path.GetFileName(path),string.Join("\n",lines),false);if(File.Exists(path+".bak"))File.Delete(path+".bak");LastError=null;}catch(Exception e){LastError=e.Message;}}}
        public void Dispose(){lock(gate){if(disposed)return;disposed=true;timer.Dispose();}Flush();}
    }
}
