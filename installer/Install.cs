using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

namespace Gauntlet {
    internal static class Install {
        public const string Backups="cg_gauntlet_backups";
        public static Stream Asset(string name) {
            Stream s=typeof(Install).Assembly.GetManifestResourceStream(name);
            if(s==null)throw new InvalidDataException("缺少安装文件，请重新下载完整安装器。");
            return s;
        }
        static InvalidDataException Damaged(){
            return new InvalidDataException("安装包校验失败，请从作者提供的地址重新下载。");
        }
        internal static Dictionary<string,byte[]> Payload() {
            var files=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
            using(var raw=Asset("bank"))
            using(var sha=SHA256.Create()) {
                if(BitConverter.ToString(sha.ComputeHash(raw)).Replace("-","")!=Build.Hash)throw Damaged();
                raw.Position=0;
                using(var zip=new ZipArchive(raw,ZipArchiveMode.Read)){
                    foreach(var item in zip.Entries){
                        string path=item.FullName.Replace('/','\\');
                        if(!Regex.IsMatch(path,@"\A(?:pak01_dir\.vpk|sound\\sound\.cache|sound\\weapons\\cgbrass\\(?:i0\d|i1[0-3]|shove|stow)\.wav)\z")
                            || item.Length<1 || item.Length>1048576)throw Damaged();
                        using(var src=item.Open())
                        using(var dest=new MemoryStream()){
                            src.CopyTo(dest);if(dest.Length!=item.Length)throw Damaged();
                            files.Add(path,dest.ToArray());
                        }
                    }
                }
            }
            if(files.Count!=18)throw Damaged();
            return files;
        }
        static bool Same(string file,byte[] expected) {
            var f=new FileInfo(file);
            return f.Exists && f.Length==expected.Length && expected.SequenceEqual(File.ReadAllBytes(file));
        }
        static void Plain(string path) {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("需要修改的文件或文件夹是链接，已停止以保护原文件。\r\n"+path);
        }
        static bool MatchBank(string dir,Dictionary<string,byte[]> bank) {
            if(!Directory.Exists(dir))return false;
            var q=new Queue<string>();q.Enqueue(dir);
            // Stop before touching a foreign directory, junction, or extra user file.
            while(q.Count>0){
                string cur=q.Dequeue();Plain(cur);
                foreach(var file in Directory.GetFiles(cur)){
                    Plain(file);
                    if(!bank.ContainsKey(file.Substring(dir.Length+1)))throw Foreign();
                }
                foreach(var child in Directory.GetDirectories(cur)){
                    string path=child.Substring(dir.Length+1)+"\\";
                    if(!bank.Keys.Any(x=>x.StartsWith(path,StringComparison.OrdinalIgnoreCase)))throw Foreign();
                    q.Enqueue(child);
                }
            }
            return bank.All(e=>Same(Path.Combine(dir,e.Key),e.Value));
        }
        static IOException Foreign(){
            return new IOException("同名音频库里还有其他文件。为避免覆盖，请先把 cg_gauntlet_audio 移出游戏目录，再重试。");
        }
        static void Ready(string config,byte[] expected) {
            if(Steam.Playing(Path.GetDirectoryName(Path.GetDirectoryName(config))))throw new IOException("请完全退出《求生之路 2》，然后重试。");
            if(!Same(config,expected))throw new IOException("游戏配置刚刚发生了变化。请关闭编辑器，重新打开安装器。");
        }
        static void WriteFresh(string file,byte[] bytes) {
            using(var s=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                s.Write(bytes,0,bytes.Length);s.Flush(true);
            }
            if(!Same(file,bytes))throw new IOException("写入后校验失败，请检查磁盘可用空间。");
        }
        // Returns a local backup path, or null for an already correct installation.
        internal static string Apply(string root,bool remove) {
            var info=new GameInfo(root);root=info.Root;
            string cfg=Path.Combine(root,GameInfo.FileName), lib=Path.Combine(root,GameInfo.Library);
            Plain(Path.Combine(root,"left4dead2"));Plain(cfg);
            Ready(cfg,info.Original);
            if(File.Exists(lib))throw Foreign();
            var files=Payload();byte[] after=info.Edit(files,remove);
            bool existed=Directory.Exists(lib), matches=MatchBank(lib,files);
            bool changeFiles=remove?existed:!matches;
            bool changeConf=!info.Original.SequenceEqual(after);
            if(!changeFiles&&!changeConf)return null;
            if(changeConf&&(File.GetAttributes(cfg)&FileAttributes.ReadOnly)!=0)
                throw new IOException("gameinfo.txt 为只读，未修改文件。请确认游戏目录可写。");
            string parent=Path.Combine(root,Backups);
            Directory.CreateDirectory(parent);Plain(parent);
            string backup=Path.Combine(parent,DateTime.Now.ToString("yyyyMMdd_HHmmss")+
                (remove?"_remove_":"_install_")+Guid.NewGuid().ToString("N").Substring(0,10));
            Directory.CreateDirectory(backup);Plain(backup);
            string before=Path.Combine(backup,"gameinfo.txt");
            string incoming=Path.Combine(backup,"new_gameinfo.tmp");
            string replaced=Path.Combine(backup,"previous.tmp");
            string stage=Path.Combine(backup,"new_audio");
            string old=Path.Combine(backup,GameInfo.Library);
            WriteFresh(before,info.Original);
            if(changeConf)WriteFresh(incoming,after);
            if(changeFiles&&!remove) {
                foreach(var e in files){
                    string p=Path.Combine(stage,e.Key);Directory.CreateDirectory(Path.GetDirectoryName(p));
                    WriteFresh(p,e.Value);
                }
                if(!MatchBank(stage,files)||SoundTable.ReadPack(Path.Combine(stage,GameInfo.Pack))==null)throw Damaged();
            }
            bool saved=false,put=false,edited=false;
            try {
                Ready(cfg,info.Original);
                if(changeFiles){
                    if(existed){Directory.Move(lib,old);saved=true;}
                    if(!remove){Directory.Move(stage,lib);put=true;}
                }
                if(changeConf){
                    Ready(cfg,info.Original);
                    File.Replace(incoming,cfg,replaced);
                    edited=true;
                    if(!Same(replaced,info.Original))throw new IOException("写入前游戏配置发生变化。");
                }
                if(!Same(cfg,after)||(remove?Directory.Exists(lib):!MatchBank(lib,files)))
                    throw new IOException("安装后校验失败。");
            } catch(Exception first) {
                try {
                    if(edited) {
                        if(!Same(cfg,after)||!File.Exists(replaced))throw new IOException();
                        File.Replace(replaced,cfg,Path.Combine(backup,"attempted.tmp"));
                    }
                    if(put)Directory.Move(lib,stage);
                    if(saved)Directory.Move(old,lib);
                } catch {
                    throw new IOException("文件状态已改变，未能自动还原。请保留这份备份并检查游戏目录。\r\n"+backup);
                }
                throw new IOException("操作未完成，已撤回本次写入。\r\n"+first.Message);
            }
            if(edited)try{if(Same(replaced,info.Original))File.Delete(replaced);}catch(IOException){}catch(UnauthorizedAccessException){}
            return backup;
        }
    }
}
