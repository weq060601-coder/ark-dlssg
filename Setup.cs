using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Net;

internal static class Setup {
    internal const string Archive="dlssg-release-0.4.2-x64.zip";
    internal const string ZipHash="492BBD0C8429AF27CF74DABCD51F733C56993D0E2CCF176C503C19EF090B2133";
    internal const string Receipt="ARK-DLSSG-0.4.2.files";
    internal const string Bin=@"ShooterGame\Binaries\Win64";
    internal const string Exe="ArkAscended.exe";
    internal static string Fs(string path){return path;}
    internal static readonly string[] Names={
        "version.dll","dlssg_sm86.ini",@"dlssg_sm86\backend\sm86_backend.dll",
        @"dlssg_sm86\kernels\fg_kernels.dll",@"dlssg_sm86\runtime\nvngx_dlssg.dll",
        @"dlssg_sm86\sr\nvngx_dlss.dll",@"dlssg_sm86\sr\sr_kernels.dll",@"dlssg_sm86\xefg\xefg_kernels.dll"};
    internal static readonly string[] Hashes={
        "8363E97250F1F4345CBF3E75344A5508262C9BBAFEA5AD7A7F0E2ED97742369A",
        "A975C51A82073EBAD490F09287259F3CA1C5E5F2C907A7B88E4BC4174D064A56",
        "93A1B4AC1AE0DD0853C45B59B16C3698035CC8E3A749E34C232EB579E602B8E2",
        "9882A01F30DD65F36EA1FC6223827E6F86679B99EB09E108EACC51556EEA4E18",
        "CADEE1AA6DB3907BABDC3285DA2AEBC4553D92B89C38BA3EAE8ABD8BBA1BEA72",
        "858CCFF96360C3098DB9264CD6F13D04A027E09B6CE7AD5BBC297570E824B4F2",
        "EA06F9E605B06F9E2644139100D38F86B976C8884C7AD05C76652F16021BB6EE",
        "1D9719D347E423B59400F5912FEA87E6C801932810B79E74921B1A30BA7B5318"};
    internal static readonly int[] Sizes={815240,10480,2328200,11875464,7506544,74187376,106570376,17287816};
    internal static string GameDir(string path){
        var root=Path.GetFullPath(path);
        if(!File.Exists(Path.Combine(root,Bin,Exe)))throw new IOException("请选择包含 ShooterGame 的 ARK Survival Ascended 根目录。");
        return root;
    }
    internal static string Hash(Stream f){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
    }
    internal static string Hash(string path){using(var f=File.OpenRead(path))return Hash(f);}
    static void Guard(string root,bool remove){
        if(new[]{"ArkAscended","ArkAscended_BE"}.Any(x=>Process.GetProcessesByName(x).Length!=0))
            throw new IOException("请完全退出方舟后再操作。");
        string acf=Path.GetFullPath(Path.Combine(root,@"..\..\appmanifest_2399830.acf"));
        if(File.Exists(acf)){
            string text=File.ReadAllText(acf);
            if(!Regex.IsMatch(text,@"""appid""\s+""2399830""") || !Regex.IsMatch(text,@"""StateFlags""\s+""(4|6)"""))
                throw new IOException("请等待 Steam 下载或校验结束后再试。");
        }
        if(!remove){
            foreach(var name in new[]{"winmm.dll","dbghelp.dll","dinput8.dll","dxgi.dll","winhttp.dll"})
                if(File.Exists(Path.Combine(root,Bin,name)))throw new IOException("检测到可能冲突的 "+name+"。请先核对原有插件，安装器不会覆盖。");
        }
    }
    static void CheckPaths(string root){
        foreach(string name in Names.Concat(new[]{Receipt})){
            string current=root;
            foreach(var part in Path.Combine(Bin,name).Split('\\')){
                current=Path.Combine(current,part);
                if((File.Exists(current)||Directory.Exists(current)) && (File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("安装路径包含链接，请先核对目录。");
            }
            if(Directory.Exists(current))throw new IOException("存在同名目录 "+name);
        }
    }
    internal static int Owned(string bin){
        var file=Path.Combine(bin,Receipt);
        if(!File.Exists(file))return 0;
        if(new FileInfo(file).Length>64)throw new IOException("安装记录异常，已停止。");
        var s=File.ReadAllText(file);
        if(!Regex.IsMatch(s,@"\AARK-DLSSG-042/[0-9A-F]{2}\z"))throw new IOException("无法识别安装记录。");
        return Convert.ToInt32(s.Substring(s.Length-2),16);
    }
    static int Scan(string bin){
        int missing=0;
        for(int i=0;i<Names.Length;i++){
            string dest=Path.Combine(bin,Names[i]);
            if(!File.Exists(dest)){missing|=1<<i;continue;}
            if(i==1)continue; // Never replace a personal INI.
            if(new FileInfo(dest).Length!=Sizes[i] || Hash(dest)!=Hashes[i])
                throw new IOException("同名文件版本不同，已保留原文件。请检查 "+Names[i]);
        }
        return missing;
    }
    internal static void Download(Stream output,Action<string> report){
        const long limit=89769758;
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        string[] urls={"https://api.github.com/repos/sdli1995/dlssg_for_sm86/releases/assets/746027508",
           "https://github.com/sdli1995/dlssg_for_sm86/releases/download/0.4.2/"+Archive};
        foreach(string url in urls){
            try{
                output.SetLength(0);output.Position=0;
                var request=(HttpWebRequest)WebRequest.Create(url);
                request.UserAgent="ARK-DLSSG-Setup/1.0";request.Accept="application/octet-stream";
                request.Timeout=20000;request.ReadWriteTimeout=35000;
                request.AutomaticDecompression=DecompressionMethods.None;
                using(var response=(HttpWebResponse)request.GetResponse()){
                    if(response.ResponseUri.Scheme!="https" || response.ContentLength>limit)continue;
                    using(var stream=response.GetResponseStream()){
                        byte[] buf=new byte[131072];int k,last=-1;
                        while((k=stream.Read(buf,0,buf.Length))>0){
                            if(output.Position+k>limit)throw new IOException("文件过大");
                            output.Write(buf,0,k);
                            int pct=(int)(output.Position*100/limit);
                            if(pct!=last){last=pct;report("正在下载原作者的 0.4.2 发行包    "+pct+"%");}
                        }
                    }
                }
                if(output.Position==limit)return;
            }catch(WebException){}catch(IOException){}
        }
        throw new IOException("获取失败。请将上游原版 "+Archive+" 放在安装器旁再重试。");
    }
    static void Extract(string stage,int missing,Action<string> report,string offline){
        string path=File.Exists(offline)?offline:Path.Combine(stage,"source.tmp");
        if(path!=offline){
            report("正在连接 GitHub 获取原版文件…");
            using(var tmp=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)) Download(tmp,report);
        }
        report("正在核对上游 ZIP 的 SHA-256…");
        using(var input=File.OpenRead(path)){
            if(input.Length!=89769758 || Hash(input)!=ZipHash)throw new InvalidDataException("原版 ZIP 校验失败。请重新获取 0.4.2 的 x64 发行包。");
            input.Position=0;
            using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
                for(int i=0;i<Names.Length;i++){
                    if((missing & (1<<i))==0)continue;
                    report("正在校验 "+Names[i]);
                    var entry=zip.GetEntry(Names[i].Replace('\\','/'));
                    if(entry==null || entry.Length!=Sizes[i])throw new InvalidDataException("上游文件大小不匹配");
                    string staged=Path.Combine(stage,i+".tmp");
                    using(var src=entry.Open())
                    using(var dest=new FileStream(staged,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        if(i==1){
                            var b=new byte[entry.Length];using(var br=new BinaryReader(src))b=br.ReadBytes(b.Length);
                            var text=Encoding.UTF8.GetString(b).Replace("MaxGeneratedFrames=3","MaxGeneratedFrames=5");
                            b=Encoding.UTF8.GetBytes(text);dest.Write(b,0,b.Length);
                        }else src.CopyTo(dest);
                        dest.Flush(true);
                    }
                    if(Hash(staged)!=Hashes[i])throw new InvalidDataException("组件校验失败 "+Names[i]);
                }
            }
        }
    }
    static void Move(string from,string to,Stack<Action> undo){
        File.Move(from,to);undo.Push(delegate{File.Move(to,from);});
    }
    public static string Apply(string root,bool remove,Action<string> report,string offline=null){
        using(var gate=new Mutex(false,@"Local\ARK-DLSSG-Setup-042")){
            try{if(!gate.WaitOne(0))throw new IOException("已有安装任务正在执行。");}catch(AbandonedMutexException){}
            try{return Change(GameDir(root),remove,report,offline??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Archive));}
            finally{gate.ReleaseMutex();}
        }
    }
    static string Change(string root,bool remove,Action<string> report,string offline){
        Guard(root,remove);CheckPaths(root);
        string bin=Path.Combine(root,Bin),receipt=Path.Combine(bin,Receipt);
        int owned=Owned(bin);bool personal=false;
        if(remove && owned==0)return "没有本安装器添加的组件。原有安装保持不变。";
        if(!remove)report("正在核对现有文件…");
        int missing=remove?0:Scan(bin);
        if(!remove && missing==0)return "组件齐全，已保留现有配置。实际倍率请在游戏中确认。";
        string stage=Path.Combine(root,".ark-dlssg-"+Guid.NewGuid().ToString("N"));
        var undo=new Stack<Action>();bool clean=true;
        Directory.CreateDirectory(stage);
        try{
            if(!remove)Extract(stage,missing,report,offline);
            report(remove?"正在移除本工具安装的文件…":"正在写入已校验的组件…");
            Guard(root,remove);CheckPaths(root);
            if(Owned(bin)!=owned || (!remove && Scan(bin)!=missing))throw new IOException("安装状态已变化，请重试。");
            if(remove){
                for(int i=0;i<Names.Length;i++){
                    var dest=Path.Combine(bin,Names[i]);
                    if((owned & (1<<i))==0 || !File.Exists(dest))continue;
                    if(Hash(dest)!=Hashes[i]){
                        if(i==1){personal=true;continue;}
                        throw new IOException("组件已被修改，停止卸载并保留文件。请检查 "+Names[i]);
                    }
                    Move(dest,Path.Combine(stage,i+".tmp"),undo);
                }
            }
            if(File.Exists(receipt))Move(receipt,Path.Combine(stage,"previous.tmp"),undo);
            if(!remove){
                string mark=Path.Combine(stage,"receipt.tmp");
                File.WriteAllText(mark,"ARK-DLSSG-042/"+(owned|missing).ToString("X2"),Encoding.ASCII);
                Move(mark,receipt,undo);
                for(int i=Names.Length-1;i>=0;i--){
                    if((missing & (1<<i))==0)continue;
                    var dest=Path.Combine(bin,Names[i]);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    Move(Path.Combine(stage,i+".tmp"),dest,undo);
                    if(Hash(dest)!=Hashes[i])throw new IOException("写入后校验失败");
                }
            }
        }catch(Exception e){
            while(undo.Count>0)try{undo.Pop()();}catch{clean=false;}
            if(!clean)throw new IOException("未能完整回退，请保留 "+stage+" 并暂缓启动游戏。",e);
            throw;
        }finally{
            if(clean){
                foreach(var item in new[]{"source.tmp","previous.tmp","receipt.tmp"}.Concat(Enumerable.Range(0,Names.Length).Select(i=>i+".tmp"))){
                    string file=Path.Combine(stage,item);if(File.Exists(file))File.Delete(file);
                }
                Directory.Delete(stage,false);
            }
        }
        return remove ? "已移除本工具添加的组件。"+(personal?"已保留修改过的配置。":"") :
            "安装完成。请在游戏内开启帧生成。"+((missing&2)==0?"原配置已保留。":"实际倍率以游戏提供的选项为准。");
    }
}
