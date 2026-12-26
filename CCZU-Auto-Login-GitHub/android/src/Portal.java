package app.cczuautologin.mobile;

import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.Base64;
import java.util.Random;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.json.JSONArray;
import org.json.JSONObject;

// Ordinary portal traffic only. No JS execution, no discovery, no arbitrary HTTP destinations.
final class Portal {
    static final String STU="CCZU-STU", CAMPUS="CCZU";
    static final String[] ISPS={"中国移动","中国电信","中国联通"};
    static final String S="http://172.22.201.11/api/v1/";
    static final String C="http://172.16.1.52/";
    static final String E="http://172.16.1.52:801/eportal/";
    static final String APPLE="https://www.apple.com/library/test/success.html";
    static final String BAIDU="https://www.baidu.com/", EXAMPLE="https://example.com/";
    static final String MANUAL="门户状态或页面有变化，请使用学校登录页。";
    static final String REJECT="认证未通过，请核对凭据或学校页面的提示。";
    static final String SKIP="外网可用，已跳过认证。";
    static final String PAUSE="两分钟内已有登录尝试，请稍后再试。";
    static final String CHECK="未确认外网连通，请稍后再检查。";
    static final String SETUP="请先保存当前网络的账号。";
    static boolean allowed(String net) { return STU.equals(net) || CAMPUS.equals(net); }
    static boolean allowedUrl(String net,String url) {
        return STU.equals(net)?url.startsWith(S)||APPLE.equals(url):
            CAMPUS.equals(net)&&(url.startsWith(C)||url.startsWith(E)||BAIDU.equals(url)||EXAMPLE.equals(url));
    }
    interface Client {
        String request(String url,String json) throws Exception;
        String[] credentials() throws Exception;
        boolean begin();
        void waitForUpdate() throws Exception;
    }
    final String net, ip;
    final Client client;
    final boolean tablet;
    int seq=1000;
    Portal(String network,String address,Client transport,boolean pad) {
        net=network; ip=address; client=transport; tablet=pad;
    }
    String run() throws Exception {
        if(!allowed(net) || ip==null || !ip.matches("[0-9]{1,3}(\\.[0-9]{1,3}){3}")) return "非校园网或地址未就绪，已跳过。";
        return STU.equals(net)?student():campus();
    }
    private String get(String url) throws Exception { return client.request(url,null); }
    private boolean usable() {
        if(STU.equals(net)) {
            try { return get(APPLE).trim().equals("<HTML><HEAD><TITLE>Success</TITLE></HEAD><BODY>Success</BODY></HTML>"); }
            catch(Exception ignored) { return false; }
        }
        for(String site:new String[]{BAIDU,EXAMPLE}) {
            try {
                String body=get(site);
                if(body.length()>128 && body.toLowerCase(java.util.Locale.ROOT).contains("<html")) return true;
            } catch(Exception ignored) {}
        }
        return false;
    }
    private JSONObject api(String path,JSONObject data) throws Exception {
        return new JSONObject(client.request(S+path,data==null?null:data.toString()));
    }
    private boolean match() throws Exception {
        JSONObject info=api("ip",null);
        return info.optInt("code")==200 && ip.equals(info.optString("data"));
    }
    private String state() throws Exception {
        JSONObject r=api("pre_login",new JSONObject().put("getuseronlinestate","on_or_off").put("user_ipadress",ip));
        JSONObject d=r.optJSONObject("data");
        if(r.optInt("code")!=200 || d==null || !ip.equals(d.optString("usripadd",ip))) return "";
        return d.optString("useronlinestate");
    }
    private JSONObject login(String[] pair,Object channel,String page) throws Exception {
        return api("login",new JSONObject().put("username",pair[0]).put("password",pair[1]).put("ifautologin","0")
            .put("channel",channel).put("pagesign",page).put("usripadd",ip));
    }
    static Object channel(JSONArray choices,String name) throws Exception {
        if(!Arrays.asList(ISPS).contains(name)) return null;
        Object id=null;
        for(int i=0;i<choices.length();i++) {
            JSONObject option=choices.getJSONObject(i);
            String label=option.optString("name").trim();
            if(!name.equals(label) && !name.substring(2).equals(label)) continue;
            Object value=option.opt("id");
            if(id!=null || !(value instanceof String || value instanceof Integer || value instanceof Long)
                || !value.toString().matches("[a-zA-Z0-9_-]{1,64}") || value.toString().matches("0+") || "_GET".equals(value)) return null;
            id=value;
        }
        return id;
    }
    private String student() throws Exception {
        if(!match()) return MANUAL;
        String online=state();
        if(online.equals("on")) return usable()?"已在线，外网正常。":CHECK;
        if(!online.equals("off")) return MANUAL;
        if(usable()) return SKIP;
        if(!match() || !"off".equals(state())) return MANUAL;
        String[] pair=client.credentials();
        if(pair==null) return SETUP;
        try {
            if(!Arrays.asList(ISPS).contains(pair[2])) return MANUAL;
            if(!client.begin()) return PAUSE;
            JSONObject first=login(pair,"_GET","firstauth");
            if(first.optInt("code")!=200) return REJECT;
            JSONObject d=first.optJSONObject("data");
            if(d==null || (d.has("channels") && d.optJSONArray("channels")==null)) return MANUAL;
            JSONArray arr=d.optJSONArray("channels");
            if(arr!=null && arr.length()>0) {
                Object id=channel(arr,pair[2]);
                if(id==null) return "无法唯一匹配所选运营商，请核对校园网选项。";
                if(!match()) return MANUAL;
                if(login(pair,id,"secondauth").optInt("code")!=200) return REJECT;
            }
        } finally {Arrays.fill(pair,null);}
        client.waitForUpdate();
        return "on".equals(state()) && usable()?"认证成功，外网正常。":CHECK;
    }

    private static String enc(String value) throws Exception {
        return URLEncoder.encode(value,"UTF-8").replace("+","%20");
    }
    private static String extract(String text,String regex) {
        Matcher m=Pattern.compile(regex,Pattern.DOTALL).matcher(text);
        return m.find()?m.group(1):"";
    }
    private static String field(String html,String key) {
        return extract(html,"(?:^|[;\\s])"+key+"\\s*=\\s*['\"]?([0-9a-zA-Z.:-]{1,64})['\"]?\\s*;");
    }
    private JSONObject jsonp(String path,String fields,String version) throws Exception {
        String cb="dr"+(++seq);
        String s=get(path+"?callback="+cb+fields+"&jsVersion="+version+"&v="+(500+new Random().nextInt(10000))+"&lang=zh").trim();
        String data=extract(s,"^"+cb+"\\s*\\(\\s*(\\{.*\\})\\s*\\)\\s*;?\\s*$");
        return new JSONObject(data);
    }
    private JSONObject status() throws Exception {
        JSONObject s=jsonp(C+"drcom/chkstatus","","4.X");
        String a=s.optString("v46ip"), b=s.optString("ss5"), result=s.optString("result");
        if((!a.isEmpty()&&!ip.equals(a)) || (!b.isEmpty()&&!ip.equals(b))) throw new IllegalStateException();
        if("1".equals(result) || ("0".equals(result)&&(a.equals(ip)||b.equals(ip)))) return s;
        throw new IllegalStateException();
    }
    private String campus() throws Exception {
        if(status().optInt("result")==1) return usable()?"已在线，外网正常。":CHECK;
        if(usable()) return SKIP;
        String root=get(C), vlan=field(root,"vlanid"), a=field(root,"v46ip"), b=field(root,"ss5");
        String ver=extract(root,"\\bfileVersion\\s*=\\s*['\"]?(\\d{8,18})\\b");
        if(!(a.isEmpty()?b:a).equals(ip) || (!b.isEmpty()&&!b.equals(ip)) || !vlan.matches("\\d{1,5}") ||
            !"172.16.1.52".equals(field(root,"v4serip")) || !root.contains("a41.js") || ver.isEmpty()) return MANUAL;
        String mac=field(root,"ss4").replace("-","").replace(":","");
        if(!mac.matches("[a-fA-F0-9]{12}")) return MANUAL;
        String addr=enc(Base64.getEncoder().encodeToString(ip.getBytes(StandardCharsets.US_ASCII)));
        JSONObject cfg=jsonp(E+"portal/page/loadConfig","&program_index=&wlan_vlan_id="+vlan+"&wlan_user_ip="+addr+
            "&wlan_user_ipv6=&wlan_user_ssid=&wlan_user_areaid=&wlan_ac_ip=&wlan_ap_mac=000000000000&gw_id=000000000000","4.X");
        JSONObject d=cfg.optJSONObject("data");
        if(cfg.optInt("code")!=1 || d==null || !"campus".equals(d.optString("page_style")) ||
            !"1".equals(d.optString("login_method")) || !d.optString("account_suffix").isEmpty()) return MANUAL;
        for(String key:new String[]{"account_prefix","en_md5","password_cut","check_online_method","enable_alias","enable_r3","ipv6_state"})
            if(!"0".equals(d.optString(key))) return MANUAL;
        String p=d.optString("program_index"), q=d.optString("page_index");
        if(!p.matches("[A-Za-z0-9_-]{1,64}") || !q.matches("[A-Za-z0-9_-]{1,64}")) return MANUAL;
        String suffix="?v=_"+ver;
        String template=get(E+"extern/"+p+"/"+q+"/"+(tablet?"hipad":"mobile")+".js"+suffix);
        String form=extract(template,"<form\\b[^>]*\\bname=\"f1\"[^>]*>(.*?)</form>");
        if(!form.contains("name=\"DDDDD\"") || !form.contains("name=\"upass\"") || !form.contains("ee(1)")
            || Pattern.compile("name=\"(?:ISP_select|ISP_radio|checkIOMode)\"").matcher(form).find()) return MANUAL;
        Matcher inputs=Pattern.compile("<input\\b[^>]+>").matcher(form);
        while(inputs.find()) {
            String el=inputs.group();
            if((el.contains("name=\"captcha\"")&&!el.matches("(?s).*display\\s*:\\s*none\\b.*"))
                || (el.contains("name=\"C1\"")&&!el.contains("checked"))) return MANUAL;
        }
        String script=get(C+"a40.js"+suffix);
        if(!script.contains("jsVersion='4.2.1'") || !script.contains("login.login_portal=") ||
            !script.contains("page.portal_api)+'login'")) return MANUAL;
        if(usable()) return SKIP;
        JSONObject s=status();
        if(s.optInt("result")==1) return usable()?"已在线，外网正常。":CHECK;
        if(mac.matches("0{12}|1{12}") && !s.optString("ss4").isEmpty()) mac=s.optString("ss4");
        if(!mac.matches("[a-fA-F0-9]{12}")) return MANUAL;
        String[] pair=client.credentials();
        if(pair==null) return SETUP;
        try {
            if(!pair[2].isEmpty()) return MANUAL;
            if(!client.begin()) return PAUSE;
            JSONObject r=jsonp(E+"portal/login","&login_method=1&user_account="+enc(pair[0])+"&user_password="+enc(pair[1])+
                "&wlan_user_ip="+ip+"&wlan_user_ipv6=&wlan_user_mac="+mac+"&wlan_ac_ip=&wlan_ac_name=&terminal_type="+
                (tablet?"3":"2")+"&lang=zh-cn","4.2.1");
            if(!"1".equals(r.optString("result")) && !"ok".equals(r.optString("result"))) return REJECT;
        } finally {Arrays.fill(pair,null);}
        client.waitForUpdate();
        boolean online=status().optInt("result")==1;
        return usable()?(online?"认证成功，外网正常。":"外网可用，门户显示离线。"):CHECK;
    }
}