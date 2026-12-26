using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Threading;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace CCZU {
class Wifi {
    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint v,IntPtr r,out uint version,out IntPtr h);
    [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr h,ref Guid id,int op,IntPtr r,out int size,out IntPtr p,IntPtr type);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);
    [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr h,IntPtr r);
    public const string Student="CCZU-STU", Campus="CCZU";
    public static bool Supported(string name) { return name==Student || name==Campus; }
    public static string Current(out string name) {
        name=null;
        IntPtr h; uint ver;
        if(WlanOpenHandle(2,IntPtr.Zero,out ver,out h)!=0) throw new IOException();
        try {
            foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()) {
                if(nic.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211 || nic.OperationalStatus!=OperationalStatus.Up) continue;
                Guid id=new Guid(nic.Id);
                IntPtr p; int size;
                // wlan_intf_opcode_current_connection, WLAN_CONNECTION_ATTRIBUTES
                int rc=WlanQueryInterface(h,ref id,7,IntPtr.Zero,out size,out p,IntPtr.Zero);
                if(rc==5) throw new UnauthorizedAccessException();
                if(rc!=0) continue;
                try {
                    if(size<556 || Marshal.ReadInt32(p)!=1 || Marshal.ReadInt32(p,520)>32) continue;
                    int length=Marshal.ReadInt32(p,520);
                    if(length!=4 && length!=8) continue;
                    string ssid=Marshal.PtrToStringAnsi(IntPtr.Add(p,524),length);
                    if(!Supported(ssid)) continue;
                    foreach(var a in nic.GetIPProperties().UnicastAddresses)
                        if(a.Address.AddressFamily==AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254.")) { name=ssid; return a.Address.ToString(); }
                } finally { WlanFreeMemory(p); }
            }
            return null;
        } finally { WlanCloseHandle(h,IntPtr.Zero); }
    }
}
enum Result { Reachable, Manual, Away, Online, NoInternet, Setup, Rejected, NoChannel, Unknown, Pending, Permission, Unavailable, Verified }
partial class Portal {
    const string Root="http://172.22.201.11/";
    readonly CookieContainer cookies=new CookieContainer();
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    string ip;
    public bool Sent;
    public string Carrier="";
    public string Network;
    public Func<string> Address;
    public Portal() {
        Address=()=>{
            string current;
            var addr=Wifi.Current(out current);
            if(Network==null) Network=current;
            return Network==current ? addr : null;
        };
    }
    public Func<string[]> Credentials;
    public Func<string,object,Map> Mock=null;
    public Func<bool> Probe=null;
    public Action Pause=()=>Thread.Sleep(2500);
    void Guard() { if(!Wifi.Supported(Network) || ip==null || Address()!=ip) throw new IOException(); }
    byte[] Request(string url,object data) {
        Guard();
        bool campusUrl=url.StartsWith(CampusRoot,StringComparison.Ordinal) || url.StartsWith(CampusApi,StringComparison.Ordinal);
        bool studentUrl=url.StartsWith(Root,StringComparison.Ordinal);
        if((campusUrl && Network!=Wifi.Campus) || (studentUrl && Network!=Wifi.Student) ||
           (!studentUrl && !campusUrl && url!=AppleProbe && url!=BaiduProbe && url!=ExampleProbe)) throw new IOException();
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12; var req=(HttpWebRequest)WebRequest.Create(url);
        req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
        req.Proxy=null; req.AllowAutoRedirect=false; req.KeepAlive=false;
        req.Timeout=6500; req.ReadWriteTimeout=6000;
        var bind=new IPEndPoint(IPAddress.Parse(ip),0);
        req.ServicePoint.BindIPEndPointDelegate=(s,remote,count)=> {
            if(count>0) throw new IOException();
            Guard();
            return bind;
        };
        req.ServicePoint.Expect100Continue=false;
        if(data!=null) {
            req.Method="POST"; req.ContentType="application/json;charset=gbk";
            req.CookieContainer=cookies; req.Referer=Root+"?LanmanUserURL=$USERURL";
            req.Headers["Origin"]=Root.TrimEnd('/');
            req.Headers["Access-Control-Allow-Origin"]="*";
            byte[] buf=Encoding.UTF8.GetBytes(json.Serialize(data));
            req.ContentLength=buf.Length;
            try { Guard(); using(var stream=req.GetRequestStream()) stream.Write(buf,0,buf.Length); }
            finally { Array.Clear(buf,0,buf.Length); }
        } else if(studentUrl) req.CookieContainer=cookies;
        else if(campusUrl) {
            req.CookieContainer=cookies;
            if(url!=CampusRoot) req.Referer=CampusRoot;
        }
        Guard();
        using(var res=(HttpWebResponse)req.GetResponse())
        using(var stream=res.GetResponseStream())
        using(var mem=new MemoryStream()) {
            if(res.StatusCode!=HttpStatusCode.OK) throw new IOException();
            byte[] buf=new byte[4096]; int n;
            while((n=stream.Read(buf,0,buf.Length))>0) {
                mem.Write(buf,0,n); if(mem.Length>(campusUrl?262144:131072)) throw new IOException();
            }
            return mem.ToArray();
        }
    }
    public static string Decode(byte[] b) {
        try { return new UTF8Encoding(false,true).GetString(b); }
        catch(DecoderFallbackException) { return Encoding.GetEncoding(936).GetString(b); }
    }
    Map Api(string path,object data) {
        Guard();
        if(Mock!=null) return Mock(path,data);
        return json.Deserialize<Map>(Decode(Request(Root+"api/v1/"+path,data)));
    }
    static object Get(Map m,string k) { object v; return m!=null && m.TryGetValue(k,out v)?v:null; }
    static bool Ok(Map m) { return Equals(Get(m,"code"),200); }
    string State() {
        var r=Api("pre_login",new {getuseronlinestate="on_or_off",user_ipadress=ip});
        if(!Ok(r)) return "";
        var d=Get(r,"data") as Map;
        if(Get(d,"usripadd")!=null && !Equals(Get(d,"usripadd"),ip)) return "";
        Carrier=Get(d,"outport") as string;
        return Get(d,"useronlinestate") as string;
    }
    const string AppleProbe="https://www.apple.com/library/test/success.html";
    const string BaiduProbe="https://www.baidu.com/", ExampleProbe="https://example.com/";
    bool ExternalPage(string url) {
        try {
            string s=Encoding.ASCII.GetString(Request(url,null));
            return s.Length>128 && s.IndexOf("<html",StringComparison.OrdinalIgnoreCase)>=0;
        } catch { return false; }
    }
    bool Internet() {
        if(Probe!=null) return Probe();
        if(Network==Wifi.Campus) return ExternalPage(BaiduProbe) || ExternalPage(ExampleProbe);
        try {
            return Encoding.ASCII.GetString(Request(AppleProbe,null)).Trim()=="<HTML><HEAD><TITLE>Success</TITLE></HEAD><BODY>Success</BODY></HTML>";
        } catch { return false; }
    }
    Map Login(string[] c,object channel,string page) {
        Guard(); Sent=true;
        return Api("login",new {username=c[0],password=c[1],ifautologin="0",channel=channel,pagesign=page,usripadd=ip});
    }
    public const string Telecom="中国电信", Mobile="中国移动", Unicom="中国联通";
    public static string Normalize(string name) {
        switch((name??"").Trim()) {
            case Telecom: case "电信": return Telecom;
            case Mobile: case "移动": return Mobile;
            case Unicom: case "联通": return Unicom;
            default: return null;
        }
    }
    public static object Channel(object[] list,string choice) {
        if(choice==null || Normalize(choice)!=choice) return null;
        object id=null;
        foreach(var item in list) {
            var m=item as Map;
            string name=(Get(m,"name") as string ?? "").Trim();
            if(Normalize(name)!=choice) continue;
            object v=Get(m,"id");
            if(id!=null || !(v is string || v is int) || !System.Text.RegularExpressions.Regex.IsMatch(v.ToString(),@"^[a-zA-Z0-9_-]{1,64}\z") ||
               v.ToString().Trim('0')=="" || v.ToString()=="_GET") return null;
            id=v;
        }
        return id;
    }
    public Result Run() {
        try {
            Sent=false; Carrier=""; CampusReady=false; CampusState=-1;
            ip=Address(); if(ip==null) return Result.Away;
            if(Network==Wifi.Campus) return RunCampus();
            if(Network!=Wifi.Student) return Result.Away;
            var info=Api("ip",null);
            if(!Ok(info) || !Equals(Get(info,"data"),ip)) return Result.Unknown;
            string state=State();
            if(state=="on") return Internet()?Result.Online:Result.NoInternet;
            if(state!="off") return Result.Unknown;
            if(Internet()) return Result.Unknown;
            var c=Credentials(); if(c==null) return Result.Setup;
            string choice=null;
            try {
                if(c.Length!=3 || c[2]==null || Normalize(c[2])!=c[2]) return Result.Setup;
                choice=c[2];
                var first=Login(c,"_GET","firstauth");
                if(!Ok(first)) return Result.Rejected;
                var d=Get(first,"data") as Map;
                if(d==null) return Result.Unknown;
                var options=Get(d,"channels") as object[];
                if(options!=null && options.Length>0) {
                    object id=Channel(options,choice);
                    if(id==null) return Result.NoChannel;
                    if(!Ok(Login(c,id,"secondauth"))) return Result.Rejected;
                }
            } finally { Array.Clear(c,0,c.Length); }
            Pause();
            if(State()!="on") return Result.Pending;
            if(!Internet()) return Result.NoInternet;
            return Normalize(Carrier)==choice?Result.Verified:Result.Online;
        } catch(UnauthorizedAccessException) { return Result.Permission; }
        catch { return Result.Unavailable; }
    }
    public static int Delay(int failures) { return 30 << Math.Min(6,Math.Max(0,failures-1)); }
}
}

