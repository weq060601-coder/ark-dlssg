using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

internal class Verify {
    static void Check(bool ok,string description){if(!ok)throw new Exception(description);Console.WriteLine("PASS "+description);}
    static void Write(string file,string text){Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,text);}
    [STAThread] public static int Main(string[] args){
        try{
            if(args.Length!=1)throw new ArgumentException("Pass the original ZIP path or --online");
            bool online=args[0]=="--online";
            string lib=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-"+Guid.NewGuid().ToString("N"),"测试 Library");
            string root=Path.Combine(lib,@"steamapps\common\ARK Test");
            string bin=Path.Combine(root,Setup.Bin);
            string ini=Path.Combine(bin,Setup.Names[1]),proxy=Path.Combine(bin,Setup.Names[0]);
            string save=Path.Combine(root,@"ShooterGame\Saved\world.ark"),other=Path.Combine(bin,"dwmapi.dll");
            string supplied=online?Path.Combine(lib,"absent.zip"):Path.GetFullPath(args[0]);
            Write(Path.Combine(lib,@"steamapps\appmanifest_2399830.acf"),"\"appid\" \"2399830\"\r\n\"installdir\" \"ARK Test\"\r\n\"StateFlags\" \"4\"");
            Write(Path.Combine(bin,Setup.Exe),"test");Write(save,"world");Write(other,"independent");
            Check(SteamLocator.Find(lib).Single()==root,"Steam path with spaces and Chinese");
            Action<string> log=x=>{if(x.EndsWith("0%")) Console.WriteLine(x);};
            Func<bool,string> apply=remove=>Setup.Apply(root,remove,log,supplied);
            string bad=Path.Combine(lib,"bad.zip");Write(bad,"invalid");
            bool rejected=false;try{Setup.Apply(root,false,log,bad);}catch(InvalidDataException){rejected=true;}
            Check(rejected && !File.Exists(proxy),"reject corrupt ZIP");
            Write(proxy,"other");rejected=false;try{apply(false);}catch(IOException){rejected=true;}
            Check(rejected && File.ReadAllText(proxy)=="other","preserve conflicting version.dll");
            File.Delete(proxy);apply(false);
            Check(Setup.Owned(bin)==255 && Setup.Names.Select((n,i)=>Setup.Hash(Path.Combine(bin,n))==Setup.Hashes[i]).All(x=>x),"all 8 files match the reference");
            Check(apply(false).Contains("齐全"),"idempotent install");
            string kernel=Path.Combine(bin,Setup.Names[3]);
            using(var held=File.OpenRead(kernel)){
                bool fail=false;try{apply(true);}catch(IOException){fail=true;}
                Check(fail && Setup.Names.All(n=>File.Exists(Path.Combine(bin,n))) && Setup.Owned(bin)==255,"locked file rollback");
            }
            Write(ini,"my custom settings");apply(true);
            Check(!File.Exists(proxy) && File.ReadAllText(ini)=="my custom settings" && Setup.Owned(bin)==0,"preserve changed settings");
            if(!online){
                apply(false);
                Check(Setup.Owned(bin)==253 && File.ReadAllText(ini)=="my custom settings","keep pre-existing INI");
                File.Delete(kernel);apply(false);Check(File.Exists(kernel),"repair");
                apply(true);
                Check(!File.Exists(kernel)&&File.ReadAllText(ini)=="my custom settings","uninstall only owned files");
            }
            Check(File.ReadAllText(other)=="independent" && File.ReadAllText(save)=="world","unrelated files untouched");
            Check(!Directory.GetDirectories(root,".ark-dlssg-*").Any(),"no staging leftovers");
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using(var w=new Window())using(var bmp=new Bitmap(w.Width,w.Height)){
                w.Opacity=0;w.Show();Application.DoEvents();w.DrawToBitmap(bmp,new Rectangle(0,0,w.Width,w.Height));w.Close();
                bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"));
            }
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
