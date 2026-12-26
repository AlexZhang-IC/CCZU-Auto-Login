using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Net.NetworkInformation;
using System.Web.Script.Serialization;
namespace CCZU {
class Vault {
#if TEST
    public static readonly string Folder=Path.Combine(Path.GetTempPath(),"CCZU-test-"+Guid.NewGuid().ToString("N"));
#else
    public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CCZUAutoLogin");
#endif
    public static string PathFor(string net) {
        if(!Wifi.Supported(net)) throw new ArgumentException();
        return Path.Combine(Folder,net==Wifi.Student?"account.dpapi":"campus-v3.dpapi");
    }
    public static bool Has(string net) { return Wifi.Supported(net) && File.Exists(PathFor(net)); }
    public static void Save(string net,string u,string p,string carrier) {
        if(String.IsNullOrEmpty(u) || String.IsNullOrEmpty(p)) throw new ArgumentException();
        if(net==Wifi.Campus) {
            if(carrier!=null || u.Length>30 || p.Length>30) throw new ArgumentException();
            Write(net,new[]{u,p});
            return;
        }
        if(net!=Wifi.Student || carrier==null || Portal.Normalize(carrier)!=carrier) throw new ArgumentException();
        Write(net,new[]{u,p,carrier});
    }
    internal static void Write(string net,string[] values) {
        string file=PathFor(net);
        Directory.CreateDirectory(Folder);
        var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(values));
        try {
            File.WriteAllBytes(file+".tmp",ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
            if(File.Exists(file)) File.Replace(file+".tmp",file,null);
            else File.Move(file+".tmp",file);
        } finally { Array.Clear(bytes,0,bytes.Length); }
    }
    public static string[] Load(string net) {
        if(!Has(net)) return null;
        var b=ProtectedData.Unprotect(File.ReadAllBytes(PathFor(net)),null,DataProtectionScope.CurrentUser);
        try {
            var data=new JavaScriptSerializer().Deserialize<string[]>(Encoding.UTF8.GetString(b));
            if(net==Wifi.Campus) {
                if(data.Length!=2 || String.IsNullOrEmpty(data[0]) || String.IsNullOrEmpty(data[1])) throw new InvalidDataException();
                return data;
            }
            if(data.Length==2 && net==Wifi.Student) return new[]{data[0],data[1],Portal.Telecom};
            if(data.Length!=3 || String.IsNullOrEmpty(data[0]) || String.IsNullOrEmpty(data[1]) ||
                data[2]==null || Portal.Normalize(data[2])!=data[2]) throw new InvalidDataException();
            return data;
        } finally { Array.Clear(b,0,b.Length); }
    }
}
class Tray:ApplicationContext {
    readonly NotifyIcon icon=new NotifyIcon();
    readonly ToolStripMenuItem status=new ToolStripMenuItem("正在启动");
    readonly ToolStripMenuItem action=new ToolStripMenuItem("立即检测并认证");
    readonly ToolStripMenuItem config=new ToolStripMenuItem("网络、运营商和账号…");
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=5000};
    readonly EventWaitHandle show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\CCZU.Show.1");
    class Retry {
        public bool blocked;
        public int failures, attempts;
        public DateTime cooldown=DateTime.MinValue;
    }
    readonly Retry student=new Retry(), campus=new Retry(), away=new Retry();
    Retry retry=new Retry();
    readonly ConnectionEvents connections=new ConnectionEvents();
    ConnectionNotice notice;
    string active;
    bool busy, editing;
    volatile bool changed, lostConnection;
    DateTime next=DateTime.MinValue;
    string last="启动中";
    static string Label(Result r) {
        switch(r) {
            case Result.Reachable:return "外网可用，门户显示离线";
            case Result.Manual:return "认证页面有变化，请手动登录";
            case Result.Away:return "等待 CCZU 或 CCZU-STU";
            case Result.Setup:return "尚未设置账号";
            case Result.Online:return "已在线，外网正常";
            case Result.Verified:return "认证成功，外网正常";
            case Result.NoInternet:return "已认证，外网探测失败";
            case Result.NoChannel:return "所选运营商不明确，已暂停";
            case Result.Rejected:return "认证被拒，检查账号或门户提示";
            case Result.Unknown:return "IP 或状态异常，未继续";
            case Result.Pending:return "登录后尚未确认在线";
            case Result.Permission:return "无法读取 Wi-Fi，请检查定位权限";
            default:return "访问失败，请检查网络或凭据";
        }
    }
    void Display(string text) {
        status.Text=text; icon.Text="CCZU · "+text.Substring(0,Math.Min(53,text.Length));
    }
    void Detail() {
        MessageBox.Show(last+"\n"+(Vault.Has(active)?"已保存本机凭据":"未设置凭据")+
            "\n"+(retry.blocked?"自动提交已暂停，手动检测可重试":"下次检查 "+next.ToLocalTime().ToString("T")),
            "CCZU Auto Login",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    void CloseNotice() {
        if(notice!=null && !notice.IsDisposed) notice.Close();
        notice=null;
    }
    async void Check(bool manual,string savedNetwork=null) {
        if(busy || editing) return;
        if(!manual && !changed && DateTime.UtcNow<next) return;
        changed=false;
        if(lostConnection) { lostConnection=false; connections.Disconnected(); }
        busy=true; action.Enabled=config.Enabled=false;
        Display("正在检查…");
        var p=new Portal();
        bool paused=false;
        var r=await Task.Run(()=>{
            string net;
            try { Wifi.Current(out net); }
            catch(UnauthorizedAccessException) { return Result.Permission; }
            catch { return Result.Unavailable; }
            if(net==null) return Result.Away;
            p.Network=net;
            var state=net==Wifi.Student?student:campus;
            if(manual) { state.blocked=false; state.attempts=0; state.cooldown=DateTime.MinValue; }
            paused=state.blocked || DateTime.UtcNow<state.cooldown;
            p.Credentials=()=>paused?null:Vault.Load(net);
            return p.Run();
        });
        active=p.Network;
        retry=active==Wifi.Student?student:active==Wifi.Campus?campus:away;
        if(p.Sent) { retry.attempts++; retry.cooldown=DateTime.UtcNow.AddSeconds(Math.Max(60,Portal.Delay(retry.attempts))); }
        if(r==Result.Online || r==Result.Verified || r==Result.NoInternet || r==Result.Reachable) {
            retry.attempts=0; retry.blocked=false; retry.cooldown=DateTime.MinValue;
        }
        if(r==Result.Rejected || r==Result.NoChannel || r==Result.Manual || retry.attempts>=3) retry.blocked=true;
        int delay=300;
        if(r==Result.Away) delay=60;
        if(r==Result.Setup && paused && !retry.blocked) delay=Math.Max(5,(int)Math.Ceiling((retry.cooldown-DateTime.UtcNow).TotalSeconds));
        if(r==Result.Unknown || r==Result.Unavailable || r==Result.Pending || r==Result.NoInternet || r==Result.Permission)
            delay=Portal.Delay(++retry.failures);
        else retry.failures=0;
        next=DateTime.UtcNow.AddSeconds(delay);
        last=(r==Result.Setup && paused?"离线，等待重试":Label(r));
        if(r==Result.Online && Portal.Normalize(p.Carrier)!=null) last=Portal.Normalize(p.Carrier)+"在线，外网正常";
        if(r==Result.Verified && active==Wifi.Student) last=Portal.Normalize(p.Carrier)+last;
        if(r==Result.Reachable && !p.Sent) last="外网可用，已跳过认证";
        if(retry.blocked) last+=" · 自动提交暂停";
        if(active!=null) {
            last=active+" · "+last;
            if(!Vault.Has(active) && r!=Result.Setup) last+=" · 未配置";
        }
        Display(last); busy=false; action.Enabled=config.Enabled=true;
        bool requested=manual || (savedNetwork!=null && savedNetwork==active);
        bool notify=connections.Update(active,r,requested,p.Sent);
        if(notify || !ConnectionEvents.Online(r)) CloseNotice();
        if(notify) {
            notice=new ConnectionNotice(active,r,p.Carrier,p.Sent);
            notice.Show();
        } else if(requested || (retry.blocked && p.Sent)) {
            icon.ShowBalloonTip(4500,"CCZU",last,ToolTipIcon.Warning);
        }
    }
    void Configure() {
        if(editing || busy) { show.Set(); return; }
        editing=true;
        string saved=null;
        using(var f=new Settings(active)) {
            f.ShowDialog();
            saved=f.Saved;
        }
        editing=false;
        if(saved!=null) {
            var state=saved==Wifi.Student?student:campus;
            state.blocked=false; state.attempts=state.failures=0; state.cooldown=DateTime.MinValue;
            changed=true; Check(false,Vault.Has(saved)?saved:null);
        }
    }
    void Change(object sender,EventArgs e) { changed=true; }
    void Availability(object sender,NetworkAvailabilityEventArgs e) {
        if(!e.IsAvailable) lostConnection=true;
        changed=true;
    }
    Tray() {
        var menu=new ContextMenuStrip{Font=new Font("Microsoft YaHei UI",10),ShowImageMargin=false,Padding=new Padding(6),BackColor=Color.White};
        menu.Items.Add(status); status.Click+=(s,e)=>Detail();
        menu.Items.Add(action); action.Click+=(s,e)=>Check(true);
        menu.Items.Add(new ToolStripSeparator()); menu.Items.Add(config); config.Click+=(s,e)=>Configure();
        menu.Items.Add("退出",null,(s,e)=>ExitThread());
        icon.ContextMenuStrip=menu; icon.Icon=Settings.AppIcon;
        icon.DoubleClick+=(s,e)=>{Configure();};
        icon.Visible=true;
        NetworkChange.NetworkAddressChanged+=Change;
        NetworkChange.NetworkAvailabilityChanged+=Availability;
        timer.Interval=150;
        timer.Tick+=(s,e)=>{timer.Interval=5000; if(show.WaitOne(0)) Configure(); else Check(false);};
        timer.Start();
        if(!Vault.Has(Wifi.Student) && !Vault.Has(Wifi.Campus)) icon.ShowBalloonTip(5000,"CCZU","双击托盘图标设置账号密码",ToolTipIcon.Info);
    }
    protected override void ExitThreadCore() {
        NetworkChange.NetworkAvailabilityChanged-=Availability;
        NetworkChange.NetworkAddressChanged-=Change; timer.Stop(); CloseNotice(); icon.Visible=false; icon.Dispose(); show.Dispose(); base.ExitThreadCore();
    }
    [STAThread] static void Main(string[] args) {
        bool first;
        using(var mutex=new Mutex(true,@"Local\CCZU.AutoLogin.1",out first)) {
            if(!first) {
                try { using(var h=EventWaitHandle.OpenExisting(@"Local\CCZU.Show.1")) h.Set(); } catch {}
                return;
            }
            Settings.EnableDpi(); Application.EnableVisualStyles();
            var tray=new Tray();
            if(args.Length>0 && args[0]=="setup") tray.show.Set();
            Application.Run(tray);
        }
    }
}
}

