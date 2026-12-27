package app.cczuautologin.mobile;

import org.json.JSONArray;
import org.json.JSONObject;

// Pure Java fixtures for the Android protocol code. No device, real credentials, or network.
public class AndroidChecks implements Portal.Client {
    static final String IP="192.0.2.10";
    int choice, submitted, reads;
    boolean on, external, tablet, captcha, reject, limit, conflict;
    static int passed;
    static void check(boolean ok,String name){
        if(!ok) throw new AssertionError(name);
        System.out.println("PASS "+name);
        passed++;
    }
    public boolean begin(){return !limit;}
    public String[] credentials(){
        reads++;
        return new String[]{"test+demo","fixture&? #",choice<0?"":Portal.ISPS[choice]};
    }
    public void waitForUpdate(){}
    public String request(String url,String body) throws Exception {
        if(!Portal.allowedUrl(choice<0?Portal.CAMPUS:Portal.STU,url))throw new AssertionError("network isolation");
        if(url.equals(Portal.APPLE))return external?"<HTML><HEAD><TITLE>Success</TITLE></HEAD><BODY>Success</BODY></HTML>":"";
        if(url.equals(Portal.BAIDU)||url.equals(Portal.EXAMPLE))return external?"<html>"+new String(new char[160])+"</html>":"";
        if(url.equals(Portal.S+"ip"))return "{\"code\":200,\"data\":\""+(conflict?"192.0.2.11":IP)+"\"}";
        if(url.equals(Portal.S+"pre_login"))return "{\"code\":200,\"data\":{\"useronlinestate\":\""+(on?"on":"off")+"\"}}";
        if(url.equals(Portal.S+"login")){
            JSONObject b=new JSONObject(body);
            submitted++;
            if(reject)return "{\"code\":403}";
            if(submitted==1){
                if(!b.getString("channel").equals("_GET")||!"firstauth".equals(b.getString("pagesign")))throw new AssertionError("stage 1");
                return "{\"code\":200,\"data\":{\"channels\":[{\"name\":\"移动\",\"id\":7},{\"name\":\"中国电信\",\"id\":\"test\"},{\"name\":\"联通\",\"id\":42}]}}";
            }
            if(!"secondauth".equals(b.getString("pagesign")) || !b.get("channel").equals(new Object[]{7,"test",42}[choice]))throw new AssertionError("stage 2");
            on=external=true;
            return "{\"code\":200}";
        }
        if(url.equals(Portal.C))return "v46ip='"+IP+"'; ss5=\""+IP+"\"; ss4=\"000000000000\"; vlanid='0'; v4serip='172.16.1.52'; fileVersion=1693743551921; a41.js";
        if(url.startsWith(Portal.E+"extern/demo/page/"+(tablet?"hipad":"mobile")+".js?"))
            return "<form name=\"f1\"><input name=\"DDDDD\"><input name=\"upass\"><input name=\"captcha\" style=\"display:"+(captcha?"block":"none")+"\"><button onclick=\"ee(1)\"></button></form>";
        if(url.startsWith(Portal.C+"a40.js?"))return "jsVersion='4.2.1';login.login_portal=function(){(page.portal_api)+'login'}";
        String cb=url.split("callback=")[1].split("&")[0];
        JSONObject r=new JSONObject();
        if(url.startsWith(Portal.C+"drcom/chkstatus?")){
            r.put("result",on?1:0).put("v46ip",conflict?"192.0.2.11":IP).put("ss4","020000000001");
        } else if(url.startsWith(Portal.E+"portal/page/loadConfig?")){
            JSONObject d=new JSONObject().put("page_style","campus").put("login_method",1).put("program_index","demo").put("page_index","page");
            for(String k:new String[]{"account_prefix","en_md5","password_cut","check_online_method","enable_alias","enable_r3","ipv6_state"})d.put(k,0);
            r.put("code",1).put("data",d);
        } else if(url.startsWith(Portal.E+"portal/login?")){
            submitted++;
            if(!url.contains("user_account=test%2Bdemo&user_password=fixture%26%3F%20%23&") || url.contains("channel")
                || !url.contains("terminal_type="+(tablet?3:2)+"&") || !url.contains("wlan_user_mac=020000000001&"))throw new AssertionError("login parameters");
            on=external=!reject;
            r.put("result",reject?"0":"ok");
        } else throw new AssertionError("unexpected endpoint");
        return cb+"("+r+");";
    }
    String run() throws Exception {return new Portal(choice<0?Portal.CAMPUS:Portal.STU,IP,this,tablet).run();}
    public static void main(String[] args) throws Exception {
        for(int id=-2;id<3;id++){
            AndroidChecks c=new AndroidChecks();
            c.choice=id;c.tablet=id==-2;
            check(c.run().contains("认证成功") && c.submitted==(id<0?1:2),"login case "+id);
            check(c.run().contains("已在线") && c.reads==1,"online skip "+id);
        }
        AndroidChecks c=new AndroidChecks();c.choice=-1;c.external=true;
        check(c.run().equals(Portal.SKIP)&&c.reads==0,"conflicting probes");
        c.external=false;c.captcha=true;
        check(c.run().equals(Portal.MANUAL)&&c.reads==0,"captcha");
        c.captcha=false;c.limit=true;
        check(c.run().equals(Portal.PAUSE)&&c.submitted==0,"cooldown");
        c.limit=false;c.reject=true;
        check(c.run().equals(Portal.REJECT)&&c.submitted==1,"refusal");
        c.choice=0;c.conflict=true;
        check(c.run().equals(Portal.MANUAL)&&c.submitted==1,"IP mismatch");
        check(!Portal.allowed("CCZU-GUEST")&&!Portal.allowedUrl(Portal.STU,Portal.C)&&!Portal.allowedUrl(Portal.CAMPUS,Portal.S),"SSID isolation");
        check(Portal.channel(new JSONArray("[{\"name\":\"联通\",\"id\":0}]"),"中国联通")==null,"zero ID");
        check(Portal.channel(new JSONArray("[{\"name\":\"电信\",\"id\":1},{\"name\":\"中国电信\",\"id\":2}]"),"中国电信")==null,"duplicate carrier");
        System.out.println("Android offline checks: "+passed);
    }
}