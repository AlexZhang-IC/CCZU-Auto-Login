package app.cczuautologin.mobile;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.pm.PackageManager;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.ConnectivityManager;
import android.net.LinkAddress;
import android.net.LinkProperties;
import android.net.Network;
import android.net.NetworkCapabilities;
import android.net.NetworkRequest;
import android.net.wifi.WifiInfo;
import android.net.wifi.WifiManager;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.text.InputFilter;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.view.WindowManager;
import android.widget.*;
import java.net.Inet4Address;
import java.util.Arrays;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public final class Main extends Activity {
    static final int BLUE=0xff125cc9, DARK=0xff112d51, GREY=0xff47607e, WHITE=0xffffffff, PALE=0xffe6effc;
    final Handler ui=new Handler(Looper.getMainLooper());
    final ExecutorService worker=Executors.newSingleThreadExecutor();
    ConnectivityManager cm;
    ConnectivityManager.NetworkCallback callback;
    Vault vault;
    volatile boolean foreground;
    volatile Link link;
    volatile int generation;
    static final class Link {
        final Network wifi; final String net,ip;
        Link(Network w,String n,String a) {wifi=w; net=n; ip=a;}
    }
    String choice=Portal.STU;
    boolean busy,editing;
    TextView status,profile,network,warning;
    Button action,save,remove,permit;
    Button[] tabs=new Button[2], carriers=new Button[3];
    LinearLayout ops,section,root;
    String selected="";
    EditText account,password;
    CheckBox agree;

    int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
    GradientDrawable background(int color,int radius){
        GradientDrawable bg=new GradientDrawable();bg.setColor(color);bg.setCornerRadius(dp(radius));return bg;
    }
    void put(LinearLayout parent,View child,int gap) {
        LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-1,-2);
        params.topMargin=dp(gap); parent.addView(child,params);
    }
    TextView label(LinearLayout parent,String value,int size,int color,boolean bold,int gap) {
        TextView v=new TextView(this);
        v.setText(value); v.setTextSize(size); v.setTextColor(color); v.setLineSpacing(dp(2),1f);
        if(bold)v.setTypeface(Typeface.DEFAULT_BOLD);
        put(parent,v,gap);return v;
    }
    LinearLayout box(LinearLayout parent,int bg,int pad,int gap) {
        LinearLayout v=new LinearLayout(this); v.setOrientation(LinearLayout.VERTICAL);
        v.setBackground(background(bg,18));v.setPadding(dp(pad),dp(pad),dp(pad),dp(pad));
        put(parent,v,gap);return v;
    }
    LinearLayout row(LinearLayout parent,int gap) {
        LinearLayout v=new LinearLayout(this);v.setOrientation(LinearLayout.HORIZONTAL);put(parent,v,gap);return v;
    }
    void paint(Button b,boolean active){
        b.setTextColor(active?WHITE:BLUE);
        b.setBackground(background(active?BLUE:PALE,11));b.setSelected(active);
    }
    Button button(LinearLayout group,String text,boolean active,View.OnClickListener fn) {
        Button b=new Button(this);
        b.setText(text); b.setAllCaps(false); b.setTextSize(14); b.setMinWidth(0);b.setMinimumWidth(0);
        b.setMinHeight(dp(48)); b.setPadding(dp(4),dp(8),dp(4),dp(8));
        b.setGravity(Gravity.CENTER); b.setTypeface(Typeface.DEFAULT_BOLD);
        b.setOnClickListener(fn);paint(b,active);
        if(group.getOrientation()==LinearLayout.HORIZONTAL){
            LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);
            if(group.getChildCount()>0)p.setMarginStart(dp(6)); group.addView(b,p);
        } else put(group,b,12);
        return b;
    }
    EditText field(String hint,boolean secret){
        EditText t=new EditText(this); t.setHint(hint);t.setHintTextColor(GREY);
        t.setTextColor(DARK);t.setTextSize(16);t.setSingleLine(true); t.setSaveEnabled(false);
        t.setInputType(InputType.TYPE_CLASS_TEXT|(secret?InputType.TYPE_TEXT_VARIATION_PASSWORD:InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS));
        t.setBackground(background(0xfff2f6fb,10)); t.setPadding(dp(14),dp(14),dp(14),dp(14));
        t.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);
        t.setImeOptions(android.view.inputmethod.EditorInfo.IME_FLAG_NO_PERSONALIZED_LEARNING);
        t.setOnFocusChangeListener((v,focus)->{if(focus)editing=true;});put(section,t,10);return t;
    }
    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
        cm=getSystemService(ConnectivityManager.class);
        vault=new Vault(getApplicationContext());
        ScrollView scroll=new ScrollView(this);
        scroll.setBackgroundColor(0xfff1f5fc); scroll.setFitsSystemWindows(true);
        root=new LinearLayout(this);root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(16),dp(18),dp(16),dp(32));
        root.setFocusableInTouchMode(true);root.requestFocus();
        scroll.addView(root);
        LinearLayout card=box(root,DARK,20,0);
        label(card,"CCZU   /   AUTO LOGIN",12,0xff9bdef8,true,0);
        network=label(card,"校园网自动认证",24,WHITE,true,6);
        status=label(card,"正在识别当前 Wi-Fi…",15,0xffcee3ff,false,6);
        permit=button(card,"允许读取 Wi-Fi 名称",false,v->permissions());
        action=button(card,"立即检测并认证",true,v->{
            if(!granted()) {permissions(); return;}
            if(link==null) {stopListening();listen();return;}
            runCurrent(link);
        });
        section=box(root,WHITE,16,14);
        label(section,"网络配置",18,DARK,true,0);
        LinearLayout networks=row(section,12);
        tabs[0]=button(networks,Portal.STU,true,v->select(Portal.STU,true));
        tabs[1]=button(networks,Portal.CAMPUS,false,v->select(Portal.CAMPUS,true));
        profile=label(section,"",14,GREY,false,12);
        ops=row(section,10);
        for(int i=0;i<3;i++){
            final int k=i;
            carriers[i]=button(ops,Portal.ISPS[i],false,v->{editing=true;operator(Portal.ISPS[k]);});
        }
        account=field("账号",false);
        password=field("密码",true);
        warning=label(section,"",13,GREY,false,12);
        agree=new CheckBox(this);agree.setText("我已了解 HTTP 明文传输风险");agree.setTextSize(14);agree.setTextColor(DARK);
        agree.setOnClickListener(v->editing=true);put(section,agree,4);
        save=button(section,"加密保存",true,v->saveProfile());
        remove=button(section,"清除此配置",false,v->clearProfile());
        label(root,"非校方应用  ·  只在应用打开时检查。定位权限用于识别 Wi-Fi，不读取 GPS 坐标。",13,GREY,false,14);
        select(Portal.STU,false);
        setContentView(scroll);
    }
    void operator(String name){
        selected=name;
        for(int i=0;i<3;i++)paint(carriers[i],name.equals(Portal.ISPS[i]));
    }
    void select(String net,boolean explicit) {
        if(busy && explicit)return;
        choice=net;boolean stu=Portal.STU.equals(net), stored=vault.has(net);
        paint(tabs[0],stu); paint(tabs[1],!stu);
        ops.setVisibility(stu?View.VISIBLE:View.GONE);
        root.requestFocus(); account.setText("");password.setText("");agree.setChecked(false);operator("");
        int limit=stu?200:30;
        for(EditText t:new EditText[]{account,password})t.setFilters(new InputFilter[]{new InputFilter.LengthFilter(limit)});
        account.setHint(stu?"校园网账号":"一网通办账号");
        profile.setText((stored?"已加密保存 · ":"")+(stu?"首次设置请选择运营商":"统一身份认证，无需运营商"));
        warning.setText(stu?"学校门户 172.22.201.11 使用 HTTP。仅在可信校园网启用。":
            "172.16.1.52:801 使用 HTTP，账号密码会出现在请求地址中，可能被网络设备记录。请先在学校页面完成所需的协议确认。");
        remove.setVisibility(stored?View.VISIBLE:View.GONE);
        save.setText(stored?"更新配置":"加密保存");
        editing=explicit;
    }
    void popup(String msg){Toast.makeText(this,msg,Toast.LENGTH_LONG).show();}
    void saveProfile(){
        if(busy)return;
        final String net=choice,op=selected;
        final String u=account.getText().toString().trim(), p=password.getText().toString();
        if(net.equals(Portal.STU)&&op.isEmpty()){popup("请选择运营商");return;}
        if(u.isEmpty() || p.isEmpty()){popup("请填写账号和密码");return;}
        if(!agree.isChecked()){popup("请先阅读并确认明文传输风险");return;}
        setBusy(true);
        worker.execute(()->{
            try {
                vault.save(net,u,p,op);
                ui.post(()->{
                    if(isDestroyed())return;
                    setBusy(false);select(net,false);popup("已在本机加密保存");
                    if(foreground && link!=null && net.equals(link.net))runCurrent(link);
                });
            } catch(Exception e) {ui.post(()->{setBusy(false); popup("加密保存失败，请检查设备密钥库。");});}
        });
    }
    void clearProfile(){
        final String net=choice;
        new AlertDialog.Builder(this).setTitle("清除 "+net+" 的配置？").setMessage("仅删除本机凭据，不会注销校园网。")
            .setNegativeButton("取消",null).setPositiveButton("清除",(dialog,id)->{
                try {vault.clear(net);select(net,true);popup("配置已清除");}catch(Exception ignored){popup("清除失败，请重试");}
            }).show();
    }
    void setBusy(boolean value){
        busy=value; action.setEnabled(!value); save.setEnabled(!value);remove.setEnabled(!value);
        for(View b:tabs)b.setEnabled(!value);
        for(View b:carriers)b.setEnabled(!value);
        account.setEnabled(!value);password.setEnabled(!value);agree.setEnabled(!value);
        action.setText(value?"处理中…":"立即检测并认证");
    }
    boolean granted(){return checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)==PackageManager.PERMISSION_GRANTED;}
    void permissions(){
        requestPermissions(new String[]{Manifest.permission.ACCESS_COARSE_LOCATION,Manifest.permission.ACCESS_FINE_LOCATION},23);
    }
    @Override public void onRequestPermissionsResult(int id,String[] names,int[] results){
        super.onRequestPermissionsResult(id,names,results);
        if(id==23 && foreground) listen();
    }
    @Override protected void onStart(){super.onStart();foreground=true;listen();}
    @Override protected void onStop(){foreground=false;stopListening();super.onStop();}
    @Override protected void onDestroy(){worker.shutdownNow();super.onDestroy();}
    void stopListening(){
        generation++;link=null;
        if(callback!=null)try {cm.unregisterNetworkCallback(callback);}catch(RuntimeException ignored){}
        callback=null;
    }
    void listen(){
        if(callback!=null)return;
        permit.setVisibility(granted()?View.GONE:View.VISIBLE);
        if(!granted()){status.setText("请允许使用期间的精确位置，以便识别 Wi-Fi 名称。");return;}
        status.setText("等待校园 Wi-Fi，若无法识别请检查定位开关。");
        try {
            callback=Build.VERSION.SDK_INT>=31?new ConnectivityManager.NetworkCallback(ConnectivityManager.NetworkCallback.FLAG_INCLUDE_LOCATION_INFO) {
                public void onCapabilitiesChanged(Network n,NetworkCapabilities c){if(callback==this)refresh(n,c);}
                public void onLinkPropertiesChanged(Network n,LinkProperties p){if(callback==this)refresh(n,null);}
                public void onLost(Network n){if(callback==this)lost(n);}
            }:new ConnectivityManager.NetworkCallback() {
                public void onCapabilitiesChanged(Network n,NetworkCapabilities c){if(callback==this)refresh(n,c);}
                public void onLinkPropertiesChanged(Network n,LinkProperties p){if(callback==this)refresh(n,null);}
                public void onLost(Network n){if(callback==this)lost(n);}
            };
            NetworkRequest req=new NetworkRequest.Builder().addTransportType(NetworkCapabilities.TRANSPORT_WIFI)
                .addCapability(NetworkCapabilities.NET_CAPABILITY_NOT_VPN).build();
            cm.registerNetworkCallback(req,callback,ui);
        } catch(RuntimeException e){stopListening();status.setText("无法读取网络，请检查 Wi-Fi 和定位权限。");}
    }
    void lost(Network n){
        if(link!=null && n.equals(link.wifi)){
            generation++;link=null;network.setText("校园网自动认证");status.setText("已离开校园 Wi-Fi。");
        }
    }
    private String address(Network n){
        LinkProperties p=cm.getLinkProperties(n);
        if(p!=null) for(LinkAddress a:p.getLinkAddresses())
            if(a.getAddress() instanceof Inet4Address && !a.getAddress().isLinkLocalAddress())return a.getAddress().getHostAddress();
        return null;
    }
    private String normalize(String s){
        if(s!=null && s.startsWith("\"") && s.endsWith("\"") && s.length()>=2)return s.substring(1,s.length()-1);
        return s;
    }
    @SuppressWarnings("deprecation")
    void refresh(Network n,NetworkCapabilities caps){
        if(!foreground || !granted())return;
        try {
            WifiInfo info=null;
            if(Build.VERSION.SDK_INT>=31 && caps!=null && caps.getTransportInfo() instanceof WifiInfo)
                info=(WifiInfo)caps.getTransportInfo();
            if(info==null)info=getApplicationContext().getSystemService(WifiManager.class).getConnectionInfo();
            String name=normalize(info==null?null:info.getSSID());
            if(!Portal.allowed(name)){
                lost(n);
                if(link==null)status.setText(name==null||WifiManager.UNKNOWN_SSID.equals(name)?"无法识别网络，请开启定位并允许精确位置。":"当前不是校园网，已跳过。");
                return;
            }
            String ip=address(n);
            if(ip==null){lost(n);status.setText("正在等待 Wi-Fi 分配 IPv4 地址。");return;}
            if(link!=null && n.equals(link.wifi)&&ip.equals(link.ip)&&name.equals(link.net))return;
            generation++;
            Link next=new Link(n,name,ip);link=next;
            network.setText(name);status.setText("已识别校园网");
            if(!editing&&!busy)select(name,false);
            if(!vault.has(name)){status.setText("请先保存 "+name+" 配置。");return;}
            ui.postDelayed(()->{if(link==next&&foreground&&!busy&&!editing)runCurrent(next);},1200);
        } catch(RuntimeException e){lost(n);status.setText("读取 Wi-Fi 失败，请检查系统权限。");}
    }
    private boolean current(Link l,int id){
        if(!foreground || generation!=id || link!=l || !granted())return false;
        NetworkCapabilities caps=cm.getNetworkCapabilities(l.wifi);
        return caps!=null && caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)
            && !caps.hasTransport(NetworkCapabilities.TRANSPORT_VPN) && l.ip.equals(address(l.wifi));
    }
    void runCurrent(Link l){
        if(!foreground || busy || l!=link)return;
        final int id=generation;
        boolean pad=getResources().getConfiguration().smallestScreenWidthDp>=600;
        setBusy(true);status.setText("正在检查 "+l.net+" 和外网…");
        worker.execute(()->{
            String result;
            try {
                WifiClient transport=new WifiClient(l.wifi,l.net,vault,()->current(l,id));
                result=new Portal(l.net,l.ip,transport,pad).run();
            } catch(Exception e){ result="未完成检测，请检查网络或打开学校认证页。"; }
            final String message=result;
            ui.post(()->{
                if(isDestroyed())return;
                setBusy(false);
                if(foreground && id==generation && link==l)status.setText(message);
            });
        });
    }
}