using System;
using System.Text;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;
namespace CCZU {
class Check {
    static void Assert(bool ok,string test) { if(!ok) throw new Exception(test); Console.WriteLine("PASS "+test); }
    static Map Reply(object data) { return new Map{{"code",200},{"data",data}}; }
    static void CampusCases() {
        const string ip="192.0.2.10";
        const string origin="http://172.16.1.52/";
        const string portal="http://172.16.1.52:801/eportal/";
        const string form="<form name=\"f1\"><input name=\"DDDDD\"><input name=\"upass\"><input name=\"captcha\" style=\"display: none;\"><button onclick=\"ee(1)\"></button></form>";
        var json=new JavaScriptSerializer();
        string current=ip, state="0", seen=ip, loginCode="ok";
        bool internet=false, allow=true, valid=false, changed=false, captcha=false, broken=false, race=false, signedIn=true;
        int logins=0, reads=0, wrongPortal=0, checks=0;
        var profile=new {page_style="campus",login_method="1",account_prefix="0",account_suffix="",enable_alias="0",
            password_cut="0",en_md5="0",check_online_method="0",enable_r3="0",ipv6_state="0",program_index="fixture",page_index="demo"};
        var p=new Portal {
            Network=Wifi.Campus, Address=()=>current, Probe=()=>internet, Pause=()=>{},
            Credentials=()=>{reads++;return allow?new[]{"synthetic+account","t&+%? #字段"}:null;},
            Mock=(path,obj)=>{wrongPortal++; throw new Exception();}
        };
        p.CampusMock=url=>{
            if(url==origin) return "v46ip='"+ip+"'; ss5=\""+ip+"\" ; ss4=\"000000000000\"; vlanid=\"0\"   ; v4serip='172.16.1.52'; fileVersion=1693743551921; a41.js";
            if(url.StartsWith(portal+"extern/fixture/demo/pc.js?")) return captcha?form.Replace("none","block"):form;
            if(url.StartsWith(origin+"a40.js?")) {
                if(changed) current=null;
                if(race) { state="1"; internet=true; }
                return "jsVersion='4.2.1';login.login_portal=function(){(page.portal_api)+'login'}";
            }
            var cb=System.Text.RegularExpressions.Regex.Match(url,@"\?callback=(dr\d+)&").Groups[1].Value;
            object result;
            if(url.StartsWith(origin+"drcom/chkstatus?")) {
                checks++;
                result=new {result=state,v46ip=seen,ss4="020000000001"};
            } else if(url.StartsWith(portal+"portal/page/loadConfig?")) {
                result=new {code=1,data=profile};
            } else if(url.StartsWith(portal+"portal/login?")) {
                logins++;
                valid=url.Contains("&user_account=synthetic%2Baccount&user_password="+Uri.EscapeDataString("t&+%? #字段")+"&") &&
                      url.Contains("&wlan_user_ip="+ip+"&wlan_user_ipv6=&wlan_user_mac=020000000001&") &&
                      url.Contains("&login_method=1&") && url.Contains("&terminal_type=1&") &&
                      url.Contains("&jsVersion=4.2.1&") && !url.Contains("channel");
                if(loginCode=="ok" && signedIn) {state="1"; internet=true;}
                result=new {result=loginCode};
            } else throw new Exception();
            return (broken?"other":cb)+"("+json.Serialize(result)+");";
        };
        internet=true;
        Assert(p.Run()==Result.Reachable && !p.Sent && reads==0 && checks==1,"real-world CCZU result 0 + HTTPS, skip");
        p.ReadOnly=true;
        Assert(p.Run()==Result.Reachable && p.CampusReady && reads==0,"read-only configuration validation");
        p.ReadOnly=false; state="1";
        Assert(p.Run()==Result.Online && !p.Sent && reads==0,"campus online");
        internet=false;
        Assert(p.Run()==Result.NoInternet && !p.Sent && reads==0,"no reauthentication on online state");
        state="0"; seen="192.0.2.11";
        Assert(p.Run()==Result.Unknown && reads==0,"mismatched campus address");
        seen=ip; broken=true;
        Assert(p.Run()==Result.Unavailable && reads==0,"wrong JSONP callback");
        broken=false; captcha=true;
        Assert(p.Run()==Result.Manual && reads==0,"visible captcha stops login");
        captcha=false; changed=true;
        Assert(p.Run()==Result.Unavailable && reads==0,"Wi-Fi changed before submit");
        current=ip; changed=false; race=true;
        Assert(p.Run()==Result.Online && reads==0,"school auto-connected during checks");
        race=false; state="0"; internet=false; allow=false;
        Assert(p.Run()==Result.Setup && !p.Sent && logins==0,"no account configured");
        allow=true; loginCode="0";
        Assert(p.Run()==Result.Rejected && logins==1,"campus rejected");
        loginCode="ok"; signedIn=false;
        Assert(p.Run()==Result.Pending && logins==2,"no success on reply alone");
        signedIn=true;
        Assert(p.Run()==Result.Verified && valid && logins==3 && p.Sent,"encoded CCZU login and verification");
        Assert(p.Run()==Result.Online && logins==3 && !p.Sent,"campus never submits twice when online");
        Assert(wrongPortal==0,"campus never calls student API");
    }
    static int Main(string[] args) {
        if(args.Length>0) {
            var p=new Portal{ReadOnly=true,Credentials=()=>null};
            var r=p.Run();
            Console.WriteLine("Read-only: "+r+" ssid="+p.Network+" carrier="+Portal.Normalize(p.Carrier)+" sent="+p.Sent);
            if(p.Network==Wifi.Campus) Console.WriteLine("CCZU status="+p.CampusState+" config="+(p.CampusReady?"verified":"not verified"));
            return !p.Sent && (r==Result.Online || r==Result.Reachable || (r==Result.Setup && p.CampusReady))?0:1;
        }
#if TEST
        try {
            Vault.Write(Wifi.Student,new[]{"fictional-user","fixture-1"});
            Assert(Vault.Load(Wifi.Student)[2]==Portal.Telecom && Vault.Load(Wifi.Campus)==null,"legacy student only");
            Vault.Save(Wifi.Campus,"campus-fixture","fixture-cczu",null);
            var cc=Vault.Load(Wifi.Campus);
            Assert(cc.Length==2 && cc[0]=="campus-fixture" && cc[1]=="fixture-cczu","campus without carrier");
            Assert(Vault.Load(Wifi.Student)[0]=="fictional-user","no profile crossover");
            bool invalid=false;
            try { Vault.Save(Wifi.Campus,"fixture","test",Portal.Mobile); } catch(ArgumentException) {invalid=true;}
            Assert(invalid,"campus rejects carrier");
            Vault.Save(Wifi.Student,"fictional-user","fixture-2",Portal.Telecom);
            var pair=Vault.Load(Wifi.Student);
            Assert(pair[0]=="fictional-user" && pair[1]=="fixture-2" && !Encoding.UTF8.GetString(System.IO.File.ReadAllBytes(Vault.PathFor(Wifi.Student))).Contains("fixture"),"DPAPI create replace read");
        } finally {
            System.IO.File.Delete(Vault.PathFor(Wifi.Student));
            System.IO.File.Delete(Vault.PathFor(Wifi.Campus));
            if(System.IO.Directory.Exists(Vault.Folder)) System.IO.Directory.Delete(Vault.Folder);
        }
#endif
        var json=new JavaScriptSerializer();
        const string ip="192.0.2.3";
        int count=0;
        string state="off",choice=Portal.Telecom;
        bool reject=false, internet=false;
        object[] options={new Map{{"id","0"},{"name","关闭网络"}},new Map{{"id","test-id"},{"name","中国电信"}},new Map{{"id",7},{"name","移动"}},new Map{{"id","uni"},{"name","中国联通"}}};
        var a=new Portal{Network=Wifi.Student,Address=()=>null,Credentials=()=>new[]{"fixture","demo-only",choice},Pause=()=>{},Probe=()=>internet};
        a.Mock=(path,body)=>{
            if(path=="ip") return Reply(ip);
            if(path=="pre_login") return Reply(new Map{{"useronlinestate",state},{"outport",choice}});
            count++;
            if(reject) return new Map{{"code",403}};
            var b=json.Deserialize<Map>(json.Serialize(body));
            if((string)b["pagesign"]=="firstauth" && (string)b["channel"]=="_GET") return Reply(new Map{{"channels",options}});
            if((string)b["pagesign"]!="secondauth" || !Equals(b["channel"],choice==Portal.Telecom?(object)"test-id":choice==Portal.Unicom?(object)"uni":7)) throw new Exception();
            state="on"; internet=true; return Reply(new Map());
        };
        Assert(a.Run()==Result.Away && count==0,"other wifi");
        a.Address=()=>"192.0.2.4"; Assert(a.Run()==Result.Unknown && count==0,"wrong ip");
        a.Address=()=>ip; state="invalid"; Assert(a.Run()==Result.Unknown && count==0,"unexpected state");
        state="on"; Assert(a.Run()==Result.NoInternet && count==0,"online without internet");
        state="off"; internet=true; Assert(a.Run()==Result.Unknown && count==0,"conflicting probes");
        internet=false; Assert(a.Run()==Result.Verified && count==2,"two stages and verification");
        Assert(a.Run()==Result.Online && count==2,"online no repeat");
        state="off"; internet=false; reject=true; Assert(a.Run()==Result.Rejected && count==3,"reject");
        Assert(Portal.Channel(new object[]{options[1],options[1]},Portal.Telecom)==null,"ambiguous");
        Assert(Portal.Channel(new object[]{new Map{{"name","电信"},{"id",0}}},Portal.Telecom)==null,"zero blocked");
        reject=false; choice=Portal.Mobile;
        Assert(a.Run()==Result.Verified && count==5,"mobile numeric id");
        Assert(Portal.Channel(new object[]{options[1]},Portal.Mobile)==null,"never fallback to telecom");
        Assert(Portal.Channel(options,"unknown")==null,"unknown selection");
        Assert(Wifi.Supported("CCZU") && Wifi.Supported("CCZU-STU") && !Wifi.Supported("CCZU-guest") && !Wifi.Supported("cczu"),"exact SSID");
        Assert(Portal.Normalize("中国移动")==Portal.Mobile && Portal.Normalize("移动")==Portal.Mobile,"mobile aliases");
        state="off"; internet=false; choice=Portal.Unicom;
        Assert(a.Run()==Result.Verified && count==7,"unicom full flow");
        Assert(Portal.Normalize("联通")==Portal.Unicom,"unicom alias");
        CampusCases();
        var events=new ConnectionEvents();
        Assert(events.Update(Wifi.Campus,Result.Reachable,false,false),"notice on usable external connection");
        Assert(!events.Update(Wifi.Campus,Result.Online,false,false),"no periodic duplicate");
        Assert(events.Update(Wifi.Campus,Result.Online,true,false),"manual result visible");
        Assert(events.Update(Wifi.Student,Result.Online,false,false),"notify campus network switch");
        Assert(!events.Update(Wifi.Student,Result.NoInternet,false,false),"no false success when probe fails");
        Assert(events.Update(Wifi.Student,Result.Verified,false,true),"notify verified login");
        Assert(!events.Update(Wifi.Student,Result.Rejected,false,true),"no success on rejection");
        Assert(!events.Update(null,Result.Away,false,false),"no success outside campus");
        events.Update(Wifi.Campus,Result.Online,false,false);
        events.Disconnected();
        Assert(events.Update(Wifi.Campus,Result.Online,false,false),"notify fast reconnect");
        Assert(ConnectionNotice.LifetimeMs==3000,"three second notice");
        Assert(Portal.Decode(Encoding.GetEncoding(936).GetBytes("中国电信"))=="中国电信","GBK");
        Assert(Portal.Delay(1)==30 && Portal.Delay(3)==120 && Portal.Delay(20)==1920,"backoff");
        return 0;
    }
}
}
