using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CCZU {
// One transition per network. Routine checks keep the tray current without repeat popups.
sealed class ConnectionEvents {
    string onlineNetwork;
    public static bool Online(Result result) {
        return result==Result.Online || result==Result.Verified || result==Result.Reachable;
    }
    public void Disconnected() { onlineNetwork=null; }
    public bool Update(string network,Result result,bool requested,bool submitted) {
        bool online=Wifi.Supported(network) && Online(result);
        bool notify=online && (onlineNetwork!=network || requested || submitted || result==Result.Verified);
        onlineNetwork=online?network:null;
        return notify;
    }
}

sealed class ConnectionNotice:Form {
    internal const int LifetimeMs=3000;
    readonly Timer refresh=new Timer { Interval=30 };
    readonly Stopwatch elapsed=new Stopwatch();
    readonly float scale;
    readonly string title,detail;
    readonly Font heading,body;
    static readonly Color Green=Color.FromArgb(0,134,100);

    // A background reconnection must not steal keyboard focus from another application.
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get {
            var p=base.CreateParams;
            p.ExStyle|=0x08000000|0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            return p;
        }
    }
    int D(int px) { return (int)Math.Round(px*scale); }
    public ConnectionNotice(string network,Result result,string carrier,bool sent) {
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        TopMost=true;
        DoubleBuffered=true;
        BackColor=Color.White;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        var area=Screen.PrimaryScreen.WorkingArea;
        ClientSize=new Size(D(356),D(102));
        Location=new Point(area.Right-Width-D(20),area.Bottom-Height-D(20));
        heading=new Font("Microsoft YaHei UI",18*scale,FontStyle.Bold,GraphicsUnit.Pixel);
        body=new Font("Microsoft YaHei UI",14*scale,FontStyle.Regular,GraphicsUnit.Pixel);
        title=network+" 已连接";
        string isp=network==Wifi.Student?Portal.Normalize(carrier):null;
        detail=(isp==null?"":isp+" · ")+(result==Result.Verified?"认证成功，外网正常":
            result==Result.Reachable?(sent?"外网可用，门户状态待确认":"外网可用，已跳过认证"):"已在线，外网正常");
        Text=AccessibleName=title+" · "+detail;
        AccessibleDescription="连接状态提示，3 秒后自动关闭";
        refresh.Tick+=(s,e)=>{
            if(elapsed.ElapsedMilliseconds>=LifetimeMs) Close();
            else Invalidate(new Rectangle(0,Height-D(5),Width,D(5)));
        };
    }
    protected override void OnShown(EventArgs e) {
        base.OnShown(e);
        elapsed.Restart();
        refresh.Start();
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var fill=new SolidBrush(Color.FromArgb(223,247,239)))
            g.FillEllipse(fill,D(20),D(26),D(46),D(46));
        using(var pen=new Pen(Green,3*scale)) {
            pen.StartCap=pen.EndCap=LineCap.Round;
            pen.LineJoin=LineJoin.Round;
            g.DrawLines(pen,new[]{new Point(D(33),D(49)),new Point(D(40),D(56)),new Point(D(53),D(42))});
        }
        const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
        TextRenderer.DrawText(g,title,heading,new Rectangle(D(82),D(17),D(266),D(32)),Color.FromArgb(20,42,69),flags);
        TextRenderer.DrawText(g,detail,body,new Rectangle(D(82),D(51),D(266),D(28)),Color.FromArgb(73,94,120),flags);
        g.SmoothingMode=SmoothingMode.None;
        ControlPaint.DrawBorder(g,ClientRectangle,Color.FromArgb(209,223,233),ButtonBorderStyle.Solid);
        double remaining=Math.Max(0,1-elapsed.Elapsed.TotalMilliseconds/LifetimeMs);
        using(var fill=new SolidBrush(Green)) g.FillRectangle(fill,0,Height-D(4),(int)(Width*remaining),D(4));
    }
    protected override void Dispose(bool disposing) {
        if(disposing) { refresh.Dispose(); heading.Dispose(); body.Dispose(); }
        base.Dispose(disposing);
    }
}
}