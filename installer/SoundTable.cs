using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Gauntlet {
    // Only the two text entries of our own, in-memory VPK are ever written.
    internal static class SoundTable {
        internal static readonly Encoding Raw=Encoding.GetEncoding(28591);
        const string Name="game_sounds_manifest";
        const int Limit=2097152;
        const string EventFile="scripts/game_sounds_cg96.txt";
        static void Check(bool ok) {
            if(!ok)throw new InvalidDataException("声音清单损坏或格式不兼容，已停止。请检查游戏文件和其他音频模组。");
        }
        static uint Crc(byte[] data) {
            uint crc=0xffffffffu;
            foreach(byte c in data) {
                crc ^= c;
                for(int i=0;i<8;i++)crc=(crc>>1)^((crc&1)==0 ? 0u : 0xedb88320u);
            }
            return ~crc;
        }
        static string Field(byte[] b,ref int i) {
            int end=Array.IndexOf(b,(byte)0,i);Check(end>=i);
            string s=Raw.GetString(b,i,end-i);i=end+1;return s;
        }
        static BinaryReader Reader(string f) {
            return new BinaryReader(new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read));
        }
        static byte[] CopyPart(BinaryReader r,long pos,int size) {
            Check(pos>=0 && pos+size<=r.BaseStream.Length);
            r.BaseStream.Position=pos;byte[] data=r.ReadBytes(size);
            Check(data.Length==size);return data;
        }
        // Support v1/v2 packs, including preloaded bytes and external archives.
        internal static byte[] ReadPack(string path) {
            using(var r=Reader(path)) {
                Check(r.ReadUInt32()==0x55aa1234u);
                uint ver=r.ReadUInt32();int size=r.ReadInt32();
                Check((ver==1||ver==2)&&size>0&&size<=67108864);
                int header=(ver==1)?12:28;
                byte[] tree=CopyPart(r,header,size);
                if(Raw.GetString(tree).IndexOf(Name+"\0",StringComparison.OrdinalIgnoreCase)<0)return null;
                int p=0;
                while(p<size) {
                    string ext=Field(tree,ref p);if(ext.Length==0)break;
                    while(p<size) {
                        string dir=Field(tree,ref p);if(dir.Length==0)break;
                        while(p<size) {
                            string n=Field(tree,ref p);if(n.Length==0)break;
                            Check(p+18<=size&&BitConverter.ToUInt16(tree,p+16)==65535);
                            int pre=BitConverter.ToUInt16(tree,p+4);
                            Check(p+18+pre<=size);
                            if(ext.Equals("txt",StringComparison.OrdinalIgnoreCase)&&
                               dir.Equals("scripts",StringComparison.OrdinalIgnoreCase)&&
                               n.Equals(Name,StringComparison.OrdinalIgnoreCase)) {
                                int index=BitConverter.ToUInt16(tree,p+6);
                                long offset=BitConverter.ToUInt32(tree,p+8);
                                int len=BitConverter.ToInt32(tree,p+12);
                                Check(len>=0&&len<=Limit-pre);
                                byte[] result=new byte[pre+len];
                                Buffer.BlockCopy(tree,p+18,result,0,pre);
                                if(len>0) {
                                    byte[] content;
                                    if(index==32767)content=CopyPart(r,offset+header+size,len);
                                    else {
                                        Check(path.EndsWith("_dir.vpk",StringComparison.OrdinalIgnoreCase));
                                        string chunk=path.Substring(0,path.Length-8)+"_"+index.ToString("D3")+".vpk";
                                        using(var part=Reader(chunk))content=CopyPart(part,offset,len);
                                    }
                                    Buffer.BlockCopy(content,0,result,pre,len);
                                }
                                Check(Crc(result)==BitConverter.ToUInt32(tree,p));return result;
                            }
                            p+=18+pre;
                        }
                    }
                }
                return null;
            }
        }
        internal static byte[] Find(string dir) {
            if(!Directory.Exists(dir))return null;
            // Source mounts numbered pak files before loose files in the same directory.
            foreach(string p in Directory.GetFiles(dir,"pak*.vpk")
                .Where(x=>Regex.IsMatch(Path.GetFileName(x),@"(?i)^pak\d+(?:_dir)?\.vpk$"))
                .OrderByDescending(x=>x,StringComparer.OrdinalIgnoreCase)) {
                byte[] data=ReadPack(p);if(data!=null)return data;
            }
            string file=Path.Combine(dir,@"scripts\game_sounds_manifest.txt");
            if(!File.Exists(file))return null;
            Check(new FileInfo(file).Length<=Limit);
            return File.ReadAllBytes(file);
        }
        internal static byte[] Merge(byte[] template, byte[] original) {
            string table=Raw.GetString(original);
            string active=Regex.Replace(table,@"(?m)//[^\r\n]*",m=>new string(' ',m.Length));
            int close=active.LastIndexOf('}');
            Check(close>0 && active.IndexOf(Name,StringComparison.OrdinalIgnoreCase)>=0
                && active.IndexOf('{')>=0 && active.IndexOf('{')<close
                && active.Substring(close+1).Trim().Length==0
                && Regex.IsMatch(active,@"(?i)(?:preload|precache)_file"));
            string eol=table.Contains("\r\n")?"\r\n":"\n";
            if(!Regex.IsMatch(active,@"(?i)""?scripts[\\/]game_sounds_cg96\.txt""?"))
                table=table.Insert(close,eol+"    \"preload_file\"  \""+EventFile+"\""+eol);
            byte[] bytes=Raw.GetBytes(table);
            Check(BitConverter.ToUInt32(template,0)==0x55aa1234u && BitConverter.ToUInt32(template,4)==1);
            int start=12+BitConverter.ToInt32(template,8);
            int h=Raw.GetString(template,0,start).IndexOf(Name+"\0",StringComparison.Ordinal);
            Check(h>=12);h+=Name.Length+1;
            int at=start+BitConverter.ToInt32(template,h+8);
            Check(at+BitConverter.ToInt32(template,h+12)==template.Length &&
                BitConverter.ToUInt16(template,h+6)==32767 && BitConverter.ToUInt16(template,h+4)==0);
            byte[] pack=new byte[at+bytes.Length];
            Buffer.BlockCopy(template,0,pack,0,at);Buffer.BlockCopy(bytes,0,pack,at,bytes.Length);
            Buffer.BlockCopy(BitConverter.GetBytes(Crc(bytes)),0,pack,h,4);
            Buffer.BlockCopy(BitConverter.GetBytes(bytes.Length),0,pack,h+12,4);
            return pack;
        }
    }
}
