using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace LayoutFlow {
    // Compact sorted (deletion hash, word id) records, no per-signature strings.
    // Hash matches are candidates only; Spelling.Cost verifies actual text.
    internal sealed class TwoEditIndex {
        readonly string[] words;
        readonly byte[] records;
        readonly int count;
        internal int WordCount {get{return words.Length;}}
        internal TwoEditIndex(){
            using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("ru-two-edit.idx.gz"))
            using(var zip=new GZipStream(resource,CompressionMode.Decompress))
            using(var reader=new BinaryReader(zip,Encoding.UTF8)){
                if(Encoding.ASCII.GetString(reader.ReadBytes(8))!="LFTWO001")throw new InvalidDataException("Invalid two-edit index");
                int total=reader.ReadInt32();count=reader.ReadInt32();
                if(total<=0||total>100000||count<=0||count>10000000)throw new InvalidDataException("Invalid two-edit index size");
                words=new string[total];for(int i=0;i<total;i++){int length=reader.ReadUInt16();if(length<2||length>96)throw new InvalidDataException("Invalid indexed word");words[i]=Encoding.UTF8.GetString(reader.ReadBytes(length));}
                records=reader.ReadBytes(checked(count*12));if(records.Length!=count*12)throw new InvalidDataException("Truncated two-edit index");
            }
        }
        static ulong Hash(string word,int skip=-1,int second=-1){
            ulong hash=14695981039346656037UL;unchecked{for(int i=0;i<word.Length;i++)if(i!=skip&&i!=second)hash=(hash^word[i])*1099511628211UL;}return hash;
        }
        void Find(ulong hash,HashSet<int> candidates){
            int low=0,high=count;
            while(low<high){int middle=low+(high-low)/2;if(BitConverter.ToUInt64(records,middle*12)<hash)low=middle+1;else high=middle;}
            for(int i=low;i<count&&BitConverter.ToUInt64(records,i*12)==hash;i++){int id=BitConverter.ToInt32(records,i*12+8);if(id>=0&&id<words.Length)candidates.Add(id);}
        }
        internal List<string> Candidates(string word){
            var result=new List<string>();if(word.Length<6||word.Length>24)return result;
            var hashes=new HashSet<ulong>();hashes.Add(Hash(word));
            for(int i=0;i<word.Length;i++){hashes.Add(Hash(word,i));for(int j=i+1;j<word.Length;j++)hashes.Add(Hash(word,i,j));}
            var ids=new HashSet<int>();foreach(ulong hash in hashes)Find(hash,ids);
            foreach(int id in ids)result.Add(words[id]);return result;
        }
    }
}
