using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;

namespace CCZU {
class Settings:Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    public static void EnableDpi() { SetProcessDPIAware(); }
    static Color Ink=Color.FromArgb(20,42,69), Blue=Color.FromArgb(16,92,202),
        Muted=Color.FromArgb(73,94,120), Line=Color.FromArgb(207,219,234),
        Tint=Color.FromArgb(234,244,255), Paper=Color.FromArgb(247,250,254);
    static void Signal(Graphics g,float x,float y,float scale,Color color) {
        using(var p=new Pen(color,3*scale)) using(var b=new SolidBrush(color)) {
            p.StartCap=p.EndCap=LineCap.Round;
            foreach(int r in new[]{8,15,22}) g.DrawArc(p,x-r*scale,y-r*scale,2*r*scale,2*r*scale,227,86);
            g.FillEllipse(b,x-2*scale,y-2*scale,4*scale,4*scale);
        }
    }
    static Icon CreateIcon() {
        using(var bmp=new Bitmap(64,64)) using(var g=Graphics.FromImage(bmp)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var b=new SolidBrush(Blue)) g.FillEllipse(b,1,1,62,62);
            Signal(g,32,46,1.22f,Color.White);
            IntPtr h=bmp.GetHicon();
            try { return (Icon)Icon.FromHandle(h).Clone(); } finally { DestroyIcon(h); }
        }
    }
    public static readonly Icon AppIcon=CreateIcon();
    public string Saved;
    float scale;
    int D(int px) { return (int)Math.Round(px*scale); }
    Font Typeface(float size,bool bold) {
        return new Font("Microsoft YaHei UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    Label Caption(Control parent,string text,int x,int y,int width,int height,int size,Color color,bool bold=false) {
        var l=new Label{Text=text,Font=Typeface(size,bold),ForeColor=color,BackColor=Color.Transparent,
            TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(D(x),D(y),D(width),D(height)),UseMnemonic=false};
        parent.Controls.Add(l); return l;
    }
    Button Btn(Control parent,string text,int x,int y,int width,int height) {
        var b=new Button{Text=text,Font=Typeface(14,true),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
            Bounds=new Rectangle(D(x),D(y),D(width),D(height)),UseVisualStyleBackColor=false};
        Style(b,false); parent.Controls.Add(b); return b;
    }
    static void Style(Button b,bool on,bool solid=false) {
        b.FlatAppearance.BorderColor=on?Blue:Line;
        b.BackColor=solid?Blue:on?Tint:Color.White; b.ForeColor=solid?Color.White:on?Blue:Ink;
        b.FlatAppearance.MouseOverBackColor=solid?Color.FromArgb(12,74,170):Tint;
        b.FlatAppearance.MouseDownBackColor=solid?Ink:Line;
    }
    TextBox Field(Control parent,string title,int y,bool password) {
        var frame=new Panel{Bounds=new Rectangle(D(28),D(y),D(444),D(46)),BackColor=Color.White};
        parent.Controls.Add(frame);
        var t=new TextBox{Left=D(84),Top=D(11),Width=D(340),Font=Typeface(16,false),BorderStyle=BorderStyle.None,
            ForeColor=Ink,MaxLength=256,UseSystemPasswordChar=password,AccessibleName=title};
        Caption(frame,title,14,0,64,46,14,Muted,true);
        frame.Controls.Add(t);
        frame.Paint+=(s,e)=>ControlPaint.DrawBorder(e.Graphics,frame.ClientRectangle,t.Focused?Blue:Line,ButtonBorderStyle.Solid);
        t.Enter+=(s,e)=>frame.Invalidate(); t.Leave+=(s,e)=>frame.Invalidate();
        frame.Click+=(s,e)=>t.Focus();
        return t;
    }
    Panel student,campus;
    Button stuTab,otherTab,save,forget;
    Button[] carriers=new Button[3];
    TextBox account,password,campusUser,campusPassword;
    CheckBox consent;
    Label hint;
    string selected;
    void Choose(string choice) {
        selected=choice;
        foreach(var b in carriers) {
            bool active=choice==b.Text;
            Style(b,active);
            b.AccessibleDescription=active?"已选择":"未选择";
        }
    }
    internal void Switch(bool stu) {
        Style(stuTab,stu,stu); Style(otherTab,!stu,!stu);
        save.Text=stu?"保存并启用":"保存 CCZU 配置";
        student.Visible=stu; campus.Visible=!stu;
        AcceptButton=save;
        forget.Visible=Vault.Has(stu?Wifi.Student:Wifi.Campus);
        if(!stu) { account.Clear(); password.Clear(); }
        else { campusUser.Clear(); campusPassword.Clear(); consent.Checked=false; }
    }
    void Commit(object sender,EventArgs e) {
        if(campus.Visible) {
            string username=campusUser.Text.Trim();
            if(username=="" || campusPassword.Text=="") { MessageBox.Show(this,"请填写统一身份认证账号和密码。"); return; }
            if(username.Length>30 || campusPassword.Text.Length>30) { MessageBox.Show(this,"门户的账号和密码均限 30 个字符。"); return; }
            if(!consent.Checked) { MessageBox.Show(this,"请先确认已了解 HTTP 明文传输风险。"); return; }
            try {
                Vault.Save(Wifi.Campus,username,campusPassword.Text,null);
                Saved=Wifi.Campus; Close();
            } catch { MessageBox.Show(this,"本地加密保存失败。"); }
            return;
        }
        if(!student.Visible) return;
        if(selected==null) { MessageBox.Show(this,"请选择运营商。"); return; }
        try {
            if(account.Text.Trim()=="" && password.Text=="" && Vault.Has(Wifi.Student)) {
                var old=Vault.Load(Wifi.Student);
                try { Vault.Save(Wifi.Student,old[0],old[1],selected); }
                finally { Array.Clear(old,0,old.Length); }
            } else {
                if(account.Text.Trim()=="" || password.Text=="") { MessageBox.Show(this,"请同时填写账号和密码。"); return; }
                Vault.Save(Wifi.Student,account.Text.Trim(),password.Text,selected);
            }
            Saved=Wifi.Student; Close();
        } catch { MessageBox.Show(this,"无法保存，请重新填写账号和密码后重试。"); }
    }
    protected override void OnPaintBackground(PaintEventArgs e) {
        base.OnPaintBackground(e);
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new LinearGradientBrush(new Rectangle(0,0,Width,D(108)),Ink,Color.FromArgb(17,84,156),8f))
            g.FillRectangle(b,0,0,Width,D(108));
        var state=g.Save();
        g.SetClip(new Rectangle(0,0,Width,D(108)));
        using(var p=new Pen(Color.FromArgb(37,135,218,255),1.3f*scale))
            for(int r=46;r<=144;r+=16) g.DrawEllipse(p,D(438-r),D(54-r),D(2*r),D(2*r));
        Signal(g,D(438),D(70),1.45f*scale,Color.FromArgb(127,234,247));
        g.Restore(state);
    }
    public Settings(string current) {
        Text="CCZU Auto Login"; Icon=AppIcon;
        AutoScaleMode=AutoScaleMode.None;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        scale=Math.Min(scale,Math.Min((Screen.FromControl(this).WorkingArea.Height-65)/554f,
            (Screen.FromControl(this).WorkingArea.Width-32)/500f));
        BackColor=Paper; DoubleBuffered=true; StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        ClientSize=new Size(D(500),D(554));
        Caption(this,"CCZU   /   AUTO LOGIN",28,15,295,25,13,Color.FromArgb(150,222,251),true);
        Caption(this,"校园网自动认证",26,39,320,50,27,Color.White,true);
        stuTab=Btn(this,Wifi.Student,28,130,217,42);
        otherTab=Btn(this,Wifi.Campus,255,130,217,42);
        stuTab.Click+=(s,e)=>Switch(true); otherTab.Click+=(s,e)=>Switch(false);
        student=new Panel{Left=0,Top=D(180),Size=new Size(D(500),D(296))};
        campus=new Panel{Bounds=student.Bounds};
        Controls.AddRange(new Control[]{student,campus});
        Caption(student,"运营商",28,7,174,30,15,Ink,true);
        string[] names={Portal.Mobile,Portal.Telecom,Portal.Unicom};
        for(int i=0;i<3;i++) {
            var b=Btn(student,names[i],28+152*i,44,140,40);
            carriers[i]=b; b.Click+=(s,e)=>Choose(((Button)s).Text);
        }
        hint=Caption(student,"填写校园网账号和密码，首次保存后自动登录。",28,92,444,36,14,Muted);
        account=Field(student,"账号",132,false); password=Field(student,"密码",188,true);
        Caption(student,"凭据仅在本机加密保存。学校门户使用 HTTP，登录时密码明文传输。",28,242,444,44,13,Muted);
        Caption(campus,"统一身份认证",28,6,270,36,18,Ink,true);
        Caption(campus,Vault.Has(Wifi.Campus)?"已加密保存":"尚未配置",378,8,100,32,13,Blue,true);
        Caption(campus,"使用一网通办的账号和密码，无需选择运营商。",28,43,444,28,14,Muted);
        campusUser=Field(campus,"账号",82,false);
        campusPassword=Field(campus,"密码",138,true);
        Caption(campus,"门户  172.16.1.52:801  ·  凭据在本机单独加密保存",28,190,444,31,13,Muted);
        consent=new CheckBox{Text="我了解学校通过 HTTP 明文发送账号和密码，\n请求地址可能被网络设备或服务器记录。",Font=Typeface(13,false),
            ForeColor=Ink,Bounds=new Rectangle(D(30),D(224),D(440),D(58)),Cursor=Cursors.Hand};
        campus.Controls.Add(consent);
        forget=Btn(this,"清除此配置",28,490,116,42);
        forget.ForeColor=Muted;
        forget.Click+=(s,e)=>{
            var net=student.Visible?Wifi.Student:Wifi.Campus;
            if(MessageBox.Show(this,"清除 "+net+" 的本机配置？不会注销。","CCZU",MessageBoxButtons.YesNo)!=DialogResult.Yes) return;
            try { File.Delete(Vault.PathFor(net)); Saved=net; Close(); }
            catch { MessageBox.Show(this,"清除失败。"); }
        };
        var close=Btn(this,"关闭",210,490,88,42);
        close.DialogResult=DialogResult.Cancel; CancelButton=close;
        save=Btn(this,"保存并启用",310,490,162,42); Style(save,true,true); save.Click+=Commit;
        if(Vault.Has(Wifi.Student)) {
            try {
                var old=Vault.Load(Wifi.Student);
                try { Choose(old[2]); } finally { Array.Clear(old,0,old.Length); }
                hint.Text="已保存凭据。仅切换运营商时，账号和密码留空即可。";
            } catch { hint.Text="无法读取原配置，请重新填写。"; }
        }
        if(current==null) try { Wifi.Current(out current); } catch {}
        Switch(current!=Wifi.Campus);
    }
}
}