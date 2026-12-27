using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;

namespace Gauntlet {
    internal sealed class GameInfo {
        public const string Library="cg_gauntlet_audio";
        public const string Pack="pak01_dir.vpk";
        public const string FileName=@"left4dead2\gameinfo.txt";
        public readonly byte[] Original;
        public readonly string Root;
        readonly string[] lines;
        readonly List<int> own=new List<int>();
        readonly SortedDictionary<int,string> dirs=new SortedDictionary<int,string>();
        public bool Mounted {get{return own.Count!=0;}}
        static string Unquote(string s) {
            return s.Trim().Trim('"').Replace('\\','/').TrimEnd('/');
        }
        static InvalidDataException BadInfo(){
            return new InvalidDataException("无法确认游戏的 SearchPaths 和 update 加载位置。请检查 gameinfo.txt，未写入改动。");
        }
        public GameInfo(string root) {
            if(!Steam.Valid(root))throw new InvalidDataException("请选择《求生之路 2》游戏目录中的 left4dead2.exe。");
            Root=Path.GetFullPath(root).TrimEnd('\\');
            string file=Path.Combine(Root,FileName);
            if(new FileInfo(file).Length>2097152)throw BadInfo();
            Original=File.ReadAllBytes(file);
            // Map each byte to one character. ASCII edits preserve BOM, legacy encodings and line endings.
            string text=SoundTable.Raw.GetString(Original);
            if(text.Contains('\0'))throw BadInfo();
            lines=Regex.Split(text,@"(?<=\n)");
            bool header=false,inside=false,closed=false,appid=false;
            for(int i=0;i<lines.Length;i++){
                string s=lines[i].Split(new[]{"//"},StringSplitOptions.None)[0].Trim();
                if(i==0)s=s.TrimStart('\u00ef','\u00bb','\u00bf');
                if(s.Length==0)continue;
                if(Regex.IsMatch(s,@"(?i)^""?SteamAppId""?\s+""?550""?$"))appid=true;
                if(Regex.IsMatch(s,@"(?i)^""?SearchPaths""?\s*\{?$")){
                    if(header||inside||closed)throw BadInfo();
                    inside=s.EndsWith("{"); header=!inside;continue;
                }
                if(header){if(s!="{")throw BadInfo();header=false;inside=true;continue;}
                if(!inside)continue;
                if(s=="}"){inside=false;closed=true;continue;}
                if(s.Contains("{")||s.Contains("}"))throw BadInfo();
                Match m=Regex.Match(s,@"(?i)^""?Game(?:\+[a-z_]+)*""?\s+(""[^""]+""|\S+)\s*(.*)$");
                if(!m.Success)continue;
                string name=Unquote(m.Groups[1].Value);
                while(name.StartsWith("./"))name=name.Substring(2);
                if(name.Equals(Library,StringComparison.OrdinalIgnoreCase)){
                    if(m.Groups[2].Length!=0)throw BadInfo();
                    own.Add(i);
                }else dirs[i]=name;
            }
            if(!appid||!closed)throw BadInfo();
        }
        public byte[] Edit(Dictionary<string,byte[]> files,bool remove) {
            string[] next=(string[])lines.Clone();
            foreach(int j in own)next[j]="";
            if(!remove){
                if(!dirs.Values.Any(x=>x.Equals("update",StringComparison.OrdinalIgnoreCase)))throw BadInfo();
                int insert=-1;
                byte[] baseManifest=null;
                bool hasUpdate=false;
                foreach(var pair in dirs) {
                    string sub=pair.Value;
                    bool update=sub.Equals("update",StringComparison.OrdinalIgnoreCase);
                    if(update){insert=pair.Key;hasUpdate=true;}
                    if(sub.StartsWith("|gameinfo_path|",StringComparison.OrdinalIgnoreCase))
                        sub="left4dead2/"+sub.Substring("|gameinfo_path|".Length);
                    if(sub.StartsWith("|all_source_engine_paths|",StringComparison.OrdinalIgnoreCase))
                        sub=sub.Substring("|all_source_engine_paths|".Length);
                    if(Path.IsPathRooted(sub)||sub.Contains(":")||sub.Contains("*")||sub.Contains("|")||sub.Split('/').Contains("..")) {
                        if(!hasUpdate)throw new InvalidDataException("优先加载路径包含外部目录或通配符，无法安全判定声音清单。未写入改动。");
                        continue;
                    }
                    string folder=Path.GetFullPath(Path.Combine(Root,sub));
                    if(!folder.StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase))throw BadInfo();
                    baseManifest=SoundTable.Find(folder);
                    if(baseManifest!=null){
                        if(!hasUpdate)insert=pair.Key;
                        break;
                    }
                }
                if(insert<0)throw BadInfo();
                if(baseManifest==null)throw new InvalidDataException("找不到游戏声音清单。请确认 Steam 已完整安装游戏。");
                files[Pack]=SoundTable.Merge(files[Pack],baseManifest);
                // Retain an already-correct manual or legacy mount exactly as the user had it.
                if(own.Count!=0 && own[0]<insert)next[own[0]]=lines[own[0]];
                else{
                    string pad=Regex.Match(lines[insert],@"^[ \t]*").Value;
                    string eol=lines[insert].EndsWith("\r\n")?"\r\n":"\n";
                    next[insert]=pad+"Game    "+Library+"    // cg-gauntlet-audio"+eol+next[insert];
                }
            }
            return SoundTable.Raw.GetBytes(String.Concat(next));
        }
    }
}
