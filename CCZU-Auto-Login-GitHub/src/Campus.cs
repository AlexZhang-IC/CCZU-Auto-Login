using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace CCZU {
// CCZU uses Dr.COM. No operator, no account prefix, no Windows browser session.
partial class Portal {
    const string CampusRoot="http://172.16.1.52/";
    const string CampusApi="http://172.16.1.52:801/eportal/";
    const string LoginVersion="4.2.1";
    const string ZeroMac="000000000000";
    int sequence=1000;
    readonly Random random=new Random();
    public int CampusState=-1;
    public bool CampusReady, ReadOnly=false;
#if TEST
    internal Func<string,string> CampusMock=null;
#endif
    string CampusText(string url) {
        Guard();
        if(Network!=Wifi.Campus) throw new IOException();
#if TEST
        if(CampusMock!=null) return CampusMock(url);
#endif
        return Decode(Request(url,null));
    }
    static string Value(Map m,string k) {
        var v=Get(m,k);
        return v is string || v is int ? v.ToString() : "";
    }
    // JSONP is treated as data. Never evaluate script or follow a returned URL.
    Map Jsonp(string path,string fields,string version) {
        string callback="dr"+(++sequence);
        string url=path+"?callback="+callback+fields+"&jsVersion="+version+
            "&v="+random.Next(500,10500)+"&lang=zh";
        string raw=CampusText(url).Trim().TrimStart('\ufeff');
        var match=Regex.Match(raw,@"\A"+callback+@"\s*\(\s*(\{.*\})\s*\)\s*;?\s*\z",RegexOptions.Singleline);
        if(!match.Success) throw new InvalidDataException();
        return json.Deserialize<Map>(match.Groups[1].Value);
    }
    static bool Placeholder(string mac) { return mac==ZeroMac || mac=="111111111111"; }
    static bool ValidMac(string mac) { return Regex.IsMatch(mac,@"\A[0-9a-fA-F]{12}\z"); }
    static string Field(string page,string name) {
        var m=Regex.Match(page,@"(?:^|[;\s])"+name+@"\s*=\s*['""]?([0-9a-zA-Z.:-]{1,64})['""]?\s*;");
        return m.Success?m.Groups[1].Value:"";
    }
    int Status(out string mac) {
        var response=Jsonp(CampusRoot+"drcom/chkstatus","","4.X");
        mac=Value(response,"ss4");
        string result=Value(response,"result");
        string addr=Value(response,"v46ip"), other=Value(response,"ss5");
        if((addr!="" && addr!=ip) || (other!="" && other!=ip)) return CampusState=-1;
        if(result=="1") return CampusState=1;
        if(result=="0" && (addr==ip || other==ip)) return CampusState=0;
        return CampusState=-1;
    }
    static bool IsLoginForm(string template) {
        var form=Regex.Match(template,@"<form\b[^>]*\bname=""f1""[^>]*>(.*?)</form>",RegexOptions.Singleline);
        if(!form.Success) return false;
        string html=form.Groups[1].Value;
        if(!html.Contains("name=\"DDDDD\"") || !html.Contains("name=\"upass\"") || !html.Contains("ee(1)")) return false;
        if(Regex.IsMatch(html,@"name=""(?:ISP_select|ISP_radio|checkIOMode|C1)""")) return false;
        foreach(Match m in Regex.Matches(html,@"<input\b[^>]*\bname=""captcha""[^>]*>"))
            if(!Regex.IsMatch(m.Value,@"display\s*:\s*none\b")) return false;
        return true;
    }
    bool PrepareCampus(out string mac) {
        mac="";
        string home=CampusText(CampusRoot);
        string device=Field(home,"v46ip"), second=Field(home,"ss5"), vlan=Field(home,"vlanid");
        if(device=="") device=second;
        if(device!=ip || (second!="" && second!=ip) || Field(home,"v4serip")!="172.16.1.52" ||
           !Regex.IsMatch(vlan,@"^\d{1,5}$") || !home.Contains("a41.js")) return false;
        mac=Field(home,"ss4").Replace(":","").Replace("-","");
        if(!ValidMac(mac)) return false;
        string encoded=Uri.EscapeDataString(Convert.ToBase64String(Encoding.ASCII.GetBytes(ip)));
        var cfg=Jsonp(CampusApi+"portal/page/loadConfig",
            "&program_index=&wlan_vlan_id="+vlan+"&wlan_user_ip="+encoded+
            "&wlan_user_ipv6=&wlan_user_ssid=&wlan_user_areaid=&wlan_ac_ip=&wlan_ap_mac="+ZeroMac+"&gw_id="+ZeroMac,"4.X");
        var data=Get(cfg,"data") as Map;
        if(Value(cfg,"code")!="1" || Value(data,"login_method")!="1" ||
           Value(data,"page_style")!="campus" || Value(data,"account_suffix")!="") return false;
        foreach(string k in new[]{"account_prefix","en_md5","password_cut","check_online_method","enable_alias","enable_r3","ipv6_state"})
            if(Value(data,k)!="0") return false;
        string program=Value(data,"program_index"), page=Value(data,"page_index");
        if(!Regex.IsMatch(program,@"^[a-zA-Z0-9_-]{1,64}\z") || !Regex.IsMatch(page,@"^[a-zA-Z0-9_-]{1,64}\z")) return false;
        var version=Regex.Match(home,@"\bfileVersion\s*=\s*['""]?(\d{8,18})\b");
        if(!version.Success) return false;
        string suffix="?v=_"+version.Groups[1].Value;
        string form=CampusText(CampusApi+"extern/"+program+"/"+page+"/pc.js"+suffix);
        if(!IsLoginForm(form)) return false;
        string script=CampusText(CampusRoot+"a40.js"+suffix);
        return script.Contains("jsVersion='"+LoginVersion+"'") && script.Contains("login.login_portal=")
            && script.Contains("page.portal_api)+'login'");
    }
    Result RunCampus() {
        string mac;
        int state=Status(out mac);
        if(state<0) return Result.Unknown;
        bool online=Internet();
        if(state==1) return online?Result.Online:Result.NoInternet;
        // This campus sometimes reports result=0 while HTTPS already works.
        if(online && !ReadOnly) return Result.Reachable;
        string fromPage;
        CampusReady=PrepareCampus(out fromPage);
        if(!CampusReady) return Result.Manual;
        if(ReadOnly) return online?Result.Reachable:Result.Setup;

        // Recheck after downloading the configuration (automatic login may have completed).
        state=Status(out mac);
        if(state<0) return Result.Unknown;
        if(state==1) return Internet()?Result.Online:Result.NoInternet;
        if(Internet()) return Result.Reachable;
        if(Placeholder(fromPage) && !String.IsNullOrEmpty(mac)) fromPage=mac;
        if(!ValidMac(fromPage)) return Result.Unknown;
        Guard();
        var c=Credentials();
        if(c==null) return Result.Setup;
        try {
            if(c.Length!=2 || String.IsNullOrEmpty(c[0]) || String.IsNullOrEmpty(c[1]) ||
               c[0].Length>30 || c[1].Length>30) return Result.Setup;
            Guard(); Sent=true;
            // GET, as in the portal script. Never log this URL, even on errors.
            var reply=Jsonp(CampusApi+"portal/login",
                "&login_method=1&user_account="+Uri.EscapeDataString(c[0])+"&user_password="+Uri.EscapeDataString(c[1])+
                "&wlan_user_ip="+ip+"&wlan_user_ipv6=&wlan_user_mac="+fromPage+
                "&wlan_ac_ip=&wlan_ac_name=&terminal_type=1&lang=zh-cn",LoginVersion);
            string result=Value(reply,"result");
            if(result!="1" && result!="ok") return Result.Rejected;
        } finally { Array.Clear(c,0,c.Length); }
        Pause();
        int after=Status(out mac);
        bool connected=Internet();
        if(after==1) return connected?Result.Verified:Result.NoInternet;
        return connected?Result.Reachable:Result.Pending;
    }
}
}
