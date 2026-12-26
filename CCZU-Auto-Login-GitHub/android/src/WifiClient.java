package app.cczuautologin.mobile;

import android.net.Network;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.Proxy;
import java.net.URL;
import java.nio.ByteBuffer;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.Charset;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.zip.GZIPInputStream;

final class WifiClient implements Portal.Client {
    interface Check { boolean current(); }
    private final Network network;
    private final String ssid;
    private final Vault vault;
    private final Check valid;
    WifiClient(Network n,String name,Vault v,Check check) {network=n; ssid=name; vault=v; valid=check;}
    private void guard() throws IOException {
        if(!valid.current() || Thread.currentThread().isInterrupted()) throw new IOException();
    }
    public String[] credentials() throws Exception { guard(); return vault.read(ssid); }
    public boolean begin() { return valid.current() && vault.startAttempt(ssid); }
    public void waitForUpdate() throws Exception { Thread.sleep(2000); guard(); }
    public String request(String url,String json) throws Exception {
        guard();
        if(!Portal.allowedUrl(ssid,url)) throw new IOException();
        HttpURLConnection r=(HttpURLConnection)network.openConnection(new URL(url),Proxy.NO_PROXY);
        try {
            r.setInstanceFollowRedirects(false);
            r.setUseCaches(false);
            r.setConnectTimeout(5500); r.setReadTimeout(5500);
            r.setRequestProperty("Cache-Control","no-store, no-cache");
            r.setRequestProperty("Connection","close");
            r.setRequestProperty("Accept-Encoding","gzip");
            if(url.startsWith(Portal.C) || url.startsWith(Portal.E)) r.setRequestProperty("Referer",Portal.C);
            if(json!=null) {
                if(!url.startsWith(Portal.S)) throw new IOException();
                r.setRequestMethod("POST");
                r.setDoOutput(true);
                r.setRequestProperty("Content-Type","application/json;charset=gbk");
                r.setRequestProperty("Origin","http://172.22.201.11");
                r.setRequestProperty("Referer","http://172.22.201.11/?LanmanUserURL=$USERURL");
                r.setRequestProperty("Access-Control-Allow-Origin","*");
                byte[] data=json.getBytes(StandardCharsets.UTF_8);
                r.setFixedLengthStreamingMode(data.length);
                guard();
                try(OutputStream out=r.getOutputStream()) { guard(); out.write(data); }
                finally { Arrays.fill(data,(byte)0); }
            }
            guard();
            if(r.getResponseCode()!=200) throw new IOException();
            try(InputStream input="gzip".equalsIgnoreCase(r.getContentEncoding())?
                    new GZIPInputStream(r.getInputStream()):r.getInputStream();
                ByteArrayOutputStream bytes=new ByteArrayOutputStream()) {
                byte[] buf=new byte[8192]; int n;
                while((n=input.read(buf))!=-1) {
                    if(bytes.size()+n>524288) throw new IOException();
                    bytes.write(buf,0,n);
                }
                guard();
                byte[] b=bytes.toByteArray();
                try { return StandardCharsets.UTF_8.newDecoder().decode(ByteBuffer.wrap(b)).toString(); }
                catch(CharacterCodingException e) { return new String(b,Charset.forName("GBK")); }
            }
        } finally { r.disconnect(); }
    }
}