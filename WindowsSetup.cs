using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("CCZU Auto Login 安装程序")]
[assembly: AssemblyProduct("CCZU Auto Login")]
[assembly: AssemblyVersion("0.1.0.1")]
[assembly: AssemblyInformationalVersion("0.1.0-beta.1")]

internal static class Package {
    internal const string AppFile="CCZUAutoLogin.exe";
    internal static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CCZUAutoLogin");
    internal static readonly string App=Path.Combine(Folder,AppFile);
    internal static readonly string Startup=Shortcut(Environment.SpecialFolder.Startup);
    internal static readonly string Menu=Shortcut(Environment.SpecialFolder.Programs);
    static string Shortcut(Environment.SpecialFolder folder) {
        return Path.Combine(Environment.GetFolderPath(folder),"CCZU Auto Login.lnk");
    }
    internal static void Extract(string file) {
        using(Stream input=typeof(Package).Assembly.GetManifestResourceStream(AppFile))
        using(var dest=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
            if(input==null || input.Length<1024) throw new InvalidDataException();
            input.CopyTo(dest);
        }
    }
    static void SetShortcut(string file,bool add) {
        if(!add) { File.Delete(file); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(file);
        link.TargetPath=App;
        link.WorkingDirectory=Folder;
        link.Arguments="";
        link.IconLocation=App+",0";
        link.Description="CCZU Auto Login";
        link.Save();
    }
    static bool Running() {
        foreach(var p in Process.GetProcessesByName("CCZUAutoLogin")) {
            using(p) {
                try { if(String.Equals(p.MainModule.FileName,App,StringComparison.OrdinalIgnoreCase)) return true; }
                catch(InvalidOperationException) {}
            }
        }
        return false;
    }
    internal static void Install(bool startup) {
        Directory.CreateDirectory(Folder);
        string tmp=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".tmp");
        try {
            Extract(tmp);
            if(File.Exists(App)) File.Replace(tmp,App,null);
            else File.Move(tmp,App);
        } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        SetShortcut(Menu,true);
        SetShortcut(Startup,startup);
        Process.Start(new ProcessStartInfo(App,"setup"){WorkingDirectory=Folder,UseShellExecute=false});
    }
    internal static void Remove(bool clear) {
        File.Delete(App);
        SetShortcut(Menu,false);
        SetShortcut(Startup,false);
        if(clear) foreach(string item in new[]{"account.dpapi","campus.dpapi","campus-v3.dpapi"}) {
            File.Delete(Path.Combine(Folder,item));
            File.Delete(Path.Combine(Folder,item+".tmp"));
        }
        if(Directory.Exists(Folder) && Directory.GetFileSystemEntries(Folder).Length==0) Directory.Delete(Folder);
    }
    internal static bool Ready(IWin32Window owner) {
        if(!Running()) return true;
        MessageBox.Show(owner,"请先右击任务栏中的 CCZU 图标，选择“退出”，然后重试。退出程序不会注销校园网。","程序正在运行",MessageBoxButtons.OK,MessageBoxIcon.Information);
        return false;
    }
}

internal class Setup:Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static readonly Color Ink=Color.FromArgb(18,43,76),Blue=Color.FromArgb(16,92,202);
    float scale;
    int D(int n) { return (int)Math.Round(n*scale); }
    Rectangle Box(int left,int top,int w,int h) { return new Rectangle(D(left),D(top),D(w),D(h)); }
    Font Face(int size,bool bold=false) {
        return new Font("Microsoft YaHei UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    Button Btn(string s,int x,int w,bool primary) {
        var b=new Button{Text=s,Bounds=Box(x,270,w,44),FlatStyle=FlatStyle.Flat,Font=Face(15,true),
            BackColor=primary?Blue:Color.White,ForeColor=primary?Color.White:Ink,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=primary?0:1;
        b.FlatAppearance.BorderColor=Color.LightSteelBlue; Controls.Add(b);return b;
    }
    void Line(string s,int y,int h,int size,Color color,bool bold=false) {
        Controls.Add(new Label{Text=s,TextAlign=ContentAlignment.MiddleLeft,Bounds=Box(26,y,452,h),
            Font=Face(size,bold),ForeColor=color,BackColor=Color.Transparent,UseMnemonic=false});
    }
    Setup() {
        AutoScaleMode=AutoScaleMode.None;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-60)/340f,(Screen.PrimaryScreen.WorkingArea.Width-30)/504f));
        Text="CCZU Auto Login"; StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false; BackColor=Color.FromArgb(245,249,254); ClientSize=new Size(D(504),D(340));
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        bool exists=File.Exists(Package.App);
        Line("CCZU  /  AUTO LOGIN      0.1.0  BETA 1",17,28,13,Blue,true);
        Line(exists?"管理校园网自动认证":"安装校园网自动认证",48,46,25,Ink,true);
        Line("支持 CCZU 和 CCZU-STU。安装到当前 Windows 账号，\n从开始菜单或托盘打开。更新时保留已保存的配置。",98,56,15,Ink);
        var start=new CheckBox{Text="登录 Windows 时自动运行",Bounds=Box(26,162,448,36),
            Font=Face(15,true),ForeColor=Ink,Checked=!exists || File.Exists(Package.Startup)};
        Controls.Add(start);
        Line("学校通过 HTTP 明文传输账号和密码，请仅在可信校园网启用。",204,46,14,Color.FromArgb(103,73,25));
        var install=Btn(exists?"更新并打开":"安装并打开",320,158,true);
        var cancel=Btn("取消",217,90,false);
        cancel.DialogResult=DialogResult.Cancel;CancelButton=cancel;
        install.Click+=(s,e)=>Attempt(()=>Package.Install(start.Checked));
        if(exists) {
            var remove=Btn("卸载",26,100,false);
            remove.Click+=(s,e)=>{
                var choice=MessageBox.Show(this,"卸载时也清除本机加密凭据？\n“是”会删除凭据，“否”保留凭据，“取消”停止卸载。\n当前校园网连接不受影响。",
                    "卸载 CCZU Auto Login",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button3);
                if(choice!=DialogResult.Cancel) Attempt(()=>Package.Remove(choice==DialogResult.Yes));
            };
        }
    }
    void Attempt(Action change) {
        try {
            if(!Package.Ready(this))return;
            change(); Close();
        } catch {
            MessageBox.Show(this,"操作未完成。请先退出托盘程序，并检查本机应用目录和开始菜单的写入权限。","CCZU Auto Login",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
    }
    [STAThread] static int Main(string[] args) {
        try {
            if(args.Length==1 && args[0]=="--check-package") {
                string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".exe");
                try { Package.Extract(tmp);return AssemblyName.GetAssemblyName(tmp).Name=="CCZUAutoLogin"?0:1; }
                finally { if(File.Exists(tmp))File.Delete(tmp); }
            }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new Setup());return 0;
        } catch {return 1;}
    }
}