using System;
using System.IO;
using System.Text;
namespace LayoutFlow {
    internal static class SettingsStore {
        internal static string Root {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LayoutFlow","settings");}}
        static readonly string[] Names={"enabled.txt","spelling.txt","ignored.txt","excluded.txt"};
        internal static void Import(string legacy){
            foreach(string name in Names){string source=Path.Combine(legacy,name),target=Path.Combine(Root,name);if(!File.Exists(target)&&File.Exists(source))Write(Root,name,File.ReadAllText(source));}
        }
        internal static void Write(string root,string name,string value,bool backup=true){
            Directory.CreateDirectory(root);string path=Path.Combine(root,name),temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{File.WriteAllText(temp,value,new UTF8Encoding(false));if(File.Exists(path))File.Replace(temp,path,backup?path+".bak":null);else File.Move(temp,path);}finally{if(File.Exists(temp))File.Delete(temp);}
        }
        internal static string Read(string root,string name,string fallback){try{return File.Exists(Path.Combine(root,name))?File.ReadAllText(Path.Combine(root,name)):fallback;}catch{return fallback;}}
    }
}
