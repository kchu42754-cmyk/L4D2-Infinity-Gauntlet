using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Diagnostics;
using Microsoft.Win32;

namespace Gauntlet {
    internal static class Steam {
        static string RegistryPath(string hive,string key) {
            try { return Registry.GetValue(hive+@"\Software\Valve\Steam",key,"") as string; }
            catch {return null;}
        }
        static HashSet<string> Unique() {return new HashSet<string>(StringComparer.OrdinalIgnoreCase);}
        static void AddPath(HashSet<string> list, string p) {
            if(String.IsNullOrWhiteSpace(p))return;
            p=p.Trim().Replace('/','\\');
            if(!Regex.IsMatch(p,@"^[A-Za-z]:\\"))return;
            try {list.Add(Path.GetFullPath(p).TrimEnd('\\')+"\\");} catch {}
        }
        internal static bool Valid(string p) {
            return !String.IsNullOrWhiteSpace(p) && Regex.IsMatch(p,@"^[A-Za-z]:[\\/]")
                && File.Exists(Path.Combine(p,"left4dead2.exe"))
                && File.Exists(Path.Combine(p,@"left4dead2\gameinfo.txt"))
                && File.Exists(Path.Combine(p,@"left4dead2\pak01_dir.vpk"));
        }
        internal static List<string> Detect() {
            var steam = Unique();
            AddPath(steam,RegistryPath("HKEY_CURRENT_USER","SteamPath"));
            AddPath(steam,RegistryPath("HKEY_LOCAL_MACHINE","InstallPath"));
            try { AddPath(steam,Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\Wow6432Node\Valve\Steam","InstallPath","") as string); } catch {}
            foreach(var env in new[]{"ProgramFiles(x86)","ProgramFiles"}) {
                string p=Environment.GetEnvironmentVariable(env);
                if(!String.IsNullOrEmpty(p)) AddPath(steam,Path.Combine(p,"Steam"));
            }
            return FindGames(steam);
        }
        internal static List<string> FindGames(IEnumerable<string> steam) {
            var libs=Unique();
            foreach(var client in steam) {
                AddPath(libs,client);
                foreach(var key in new[]{@"steamapps\libraryfolders.vdf",@"config\libraryfolders.vdf"}) {
                    try {
                        var f=new FileInfo(Path.Combine(client,key));
                        if(!f.Exists || f.Length>4194304) continue;
                        foreach(Match m in Regex.Matches(File.ReadAllText(f.FullName),
                            @"(?im)^[ \t]*""(?:path|\d+)""[ \t]+""([^""\r\n]+)"""))
                            AddPath(libs,m.Groups[1].Value.Replace(@"\\",@"\"));
                    } catch {}
                }
            }
            var verified=Unique();var fallback=Unique();
            foreach(var lib in libs) {
                string common=Path.Combine(lib,@"steamapps\common");
                string d=Path.Combine(common,"Left 4 Dead 2");
                if(Valid(d)) fallback.Add(d);
                try {
                    var f=new FileInfo(Path.Combine(lib,@"steamapps\appmanifest_550.acf"));
                    if(!f.Exists || f.Length>1048576)continue;
                    string t=File.ReadAllText(f.FullName);
                    if(!Regex.IsMatch(t,@"""appid""\s+""550""",RegexOptions.IgnoreCase))continue;
                    var m=Regex.Match(t,@"""installdir""\s+""([^""\r\n\\/:]+)""",RegexOptions.IgnoreCase);
                    if(m.Success&&m.Groups[1].Value!="."&&m.Groups[1].Value!=".."){
                        d=Path.Combine(common,m.Groups[1].Value);
                        if(Valid(d))verified.Add(d);
                    }
                } catch {}
            }
            return new List<string>(verified.Count>0 ? verified : fallback);
        }
        internal static bool Playing(string root) {
            string here=Path.GetFullPath(root).TrimEnd('\\');
            foreach (string name in new[]{"left4dead2","left4dead2_vulkan"}) {
                var found=Process.GetProcessesByName(name);
                try {
                    foreach(var p in found) {
                        try{
                            string dir=Path.GetDirectoryName(p.MainModule.FileName);
                            if(String.IsNullOrEmpty(dir)||dir.Equals(here,StringComparison.OrdinalIgnoreCase))return true;
                        } catch(InvalidOperationException) {if(!p.HasExited)return true;}
                          catch {return true;}
                    }
                } finally {foreach(var p in found)p.Dispose();}
            }
            return false;
        }
    }
}
