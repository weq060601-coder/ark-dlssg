using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.InteropServices;
[assembly:AssemblyTitle("ARK-DLSSG · 方舟 DLSS 帧生成安装器")]
[assembly:AssemblyProduct("ARK-DLSSG")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

internal sealed class Banner:Panel{
    public Banner(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        g.ScaleTransform(Width/600f,Height/128f);
        using(var brush=new LinearGradientBrush(new Point(0,0),new Point(600,100),Color.FromArgb(17,29,45),Color.FromArgb(48,93,64)))g.FillRectangle(brush,0,0,600,128);
        using(var pen=new Pen(Color.FromArgb(85,152,235,138),1f)){
            for(int j=1;j<23;j++){
                var points=new PointF[120];
                for(int i=0;i<120;i++){
                    double a=2*Math.PI*i/120, r=10*j+Math.Sin(a*3+j*.15)*j*1.45+Math.Cos(a*5)*j*.6;
                    points[i]=new PointF(503+(float)(r*Math.Cos(a)),64+(float)(r*.84*Math.Sin(a)));
                }
                g.DrawClosedCurve(pen,points);
            }
        }
        using(var pen=new Pen(Color.FromArgb(209,255,241),2f)){
            g.DrawEllipse(pen,482,43,42,42);
            g.DrawLine(pen,503,36,503,48);g.DrawLine(pen,503,80,503,92);
            g.DrawLine(pen,475,64,487,64);g.DrawLine(pen,519,64,531,64);
        }
        g.FillPolygon(Brushes.White,new[]{new PointF(511,50),new PointF(505,71),new PointF(501,66),new PointF(494,65)});
        using(var f=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(Color.FromArgb(175,240,170)))g.DrawString("ARK   ASCENDED    /    DLSS-G",f,b,30,20);
        using(var f=new Font("Microsoft YaHei UI",26,FontStyle.Bold,GraphicsUnit.Pixel))g.DrawString("方舟 DLSS 帧生成安装器",f,Brushes.White,27,43);
        using(var f=new Font("Microsoft YaHei UI",13,GraphicsUnit.Pixel))g.DrawString("第三方模组  ·  sdli1995 / dlssg_for_sm86  0.4.2",f,Brushes.White,29,89);
    }
}

internal sealed class Window:Form{
    static Color ink=Color.FromArgb(24,52,64),green=Color.FromArgb(40,102,65),muted=Color.FromArgb(82,106,118);
    ComboBox games;
    Label state,message;
    Button install,remove,pick;
    bool busy;
    Label Caption(string text,int x,int y,int w,int h,Color c,bool bold){
        var l=new Label{Text=text,Left=x,Top=y,Width=w,Height=h,TextAlign=ContentAlignment.MiddleLeft,ForeColor=c,
            AutoEllipsis=true,UseMnemonic=false,Font=new Font("Microsoft YaHei UI",10,bold?FontStyle.Bold:FontStyle.Regular)};
        Controls.Add(l);return l;
    }
    Button Btn(string text,int x,int y,int w,int h,bool main){
        var b=new Button{Text=text,Left=x,Top=y,Width=w,Height=h,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
            Font=new Font("Microsoft YaHei UI",10,FontStyle.Bold),BackColor=main?green:Color.FromArgb(229,239,241),ForeColor=main?Color.White:ink};
        b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
    }
    void Info(string text,bool error=false){message.Text=text;message.ForeColor=error?Color.FromArgb(169,58,29):muted;}
    void RefreshState(){
        bool selected=games.SelectedIndex>=0;
        install.Enabled=selected; remove.Enabled=false;state.ForeColor=green;
        state.Text="等待选择目录";
        if(!selected){Info("未定位到游戏，请选择 ARK Survival Ascended 安装目录。");return;}
        try{
            var root=Setup.GameDir(games.Text);
            string bin=Path.Combine(root,Setup.Bin);
            remove.Enabled=Setup.Owned(bin)!=0;
            bool existing=File.Exists(Path.Combine(bin,"version.dll"));
            state.Text=remove.Enabled?"已安装    ·    可校验或卸载":existing?"发现现有文件    ·    需核对版本":"待安装    ·    0.4.2";
            install.Text=existing?"校验与补齐":"一键安装";
            Info(File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Setup.Archive))?
                "已找到本地原版 ZIP，将离线校验。请先退出游戏。":
                "缺少组件时从 GitHub 下载原作者发行包（约 86 MiB）。保留原有配置，遇到同名冲突会停止。");
        }catch(Exception ex){state.Text="请检查游戏目录";install.Enabled=false;Info(ex.Message,true);}
    }
    async void Apply(bool uninstall){
        if(busy || games.SelectedIndex<0)return;
        string root=games.Text; busy=true;
        install.Enabled=remove.Enabled=games.Enabled=pick.Enabled=false;
        state.Text=uninstall?"正在卸载":"正在处理";
        string result;bool error=false;
        try{
            result=await Task.Run(()=>Setup.Apply(root,uninstall,s=>Invoke((Action)(()=>Info(s)))));
        }catch(Exception e){error=true;result=e is UnauthorizedAccessException?"游戏目录不可写，请检查文件夹写入权限。":e.Message;}
        busy=false;games.Enabled=pick.Enabled=true; RefreshState();Info(result,error);
        if(error){state.ForeColor=Color.FromArgb(169,58,29);state.Text="未完成";}
    }
    public Window(){
        Text="ARK-DLSSG  ·  方舟 DLSS 帧生成安装器    1.0 Beta";StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;ShowIcon=false;
        Font=new Font("Microsoft YaHei UI",10);AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        BackColor=Color.FromArgb(250,252,253);ClientSize=new Size(600,402);
        Controls.Add(new Banner{Bounds=new Rectangle(0,0,600,128)});
        Caption("游戏目录",28,144,160,27,ink,true);
        state=Caption("",208,144,362,27,green,true);state.TextAlign=ContentAlignment.MiddleRight;
        games=new ComboBox{Left=30,Top=181,Width=444,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=690,FlatStyle=FlatStyle.System};
        Controls.Add(games);pick=Btn("浏览…",486,179,84,30,false);
        message=Caption("",28,216,545,54,muted,false);
        install=Btn("一键安装",30,282,352,49,true);remove=Btn("卸载补丁",394,282,176,49,false);
        Caption("仅限 Steam 单机  ·  RTX 20 / 30 系列  ·  不用于反作弊或在线环境",28,347,549,31,muted,false);
        pick.Click+=delegate{
            using(var dia=new FolderBrowserDialog{Description="选择 ARK Survival Ascended 文件夹",ShowNewFolderButton=false}){
                if(dia.ShowDialog()!=DialogResult.OK)return;
                try{var path=Setup.GameDir(dia.SelectedPath);if(!games.Items.Contains(path))games.Items.Add(path);games.SelectedItem=path;RefreshState();}
                catch(Exception ex){Info(ex.Message,true);}
            }
        };
        games.SelectedIndexChanged+=delegate{RefreshState();};
        install.Click+=delegate{Apply(false);};remove.Click+=delegate{Apply(true);};
        FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy)e.Cancel=true;};
        try{foreach(var root in SteamLocator.Find(null))games.Items.Add(root);}catch(Exception){}
        if(games.Items.Count==1)games.SelectedIndex=0;RefreshState();
        if(games.Items.Count>1)Info("发现多个游戏目录，请选择要处理的版本。");
    }
    [STAThread] public static void Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Window());
    }
}

